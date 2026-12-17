using System.Diagnostics;
using ClickPilot.Models;

namespace ClickPilot.Services;

internal interface IMouseInput
{
    void Move(int x, int y);
    void Click(int button, int clicks);
    void LockCursor();
    void Release();
}

internal readonly record struct ClickProgress(long Groups, TimeSpan Elapsed, TimeSpan Countdown, bool Paused);

// 한 실행에 하나씩 생성한다. 입력 묶음과 상태 변경은 같은 잠금으로 직렬화한다.
internal sealed class ClickEngine(IMouseInput mouse, ClickPreset preset, int countdownSeconds)
{
    private readonly object gate = new();
    private readonly Stopwatch clock = new();
    private readonly TimeSpan countdown = TimeSpan.FromSeconds(countdownSeconds);
    private readonly SemaphoreSlim changed = new(0, 1);
    private readonly CancellationTokenSource stop = new();
    private bool started, finished, paused, locked;
    private long groups;

    public ClickProgress Progress
    {
        get
        {
            lock (gate)
            {
                var elapsed = clock.Elapsed - countdown;
                return new(groups, elapsed > TimeSpan.Zero ? elapsed : TimeSpan.Zero,
                    elapsed < TimeSpan.Zero ? -elapsed : TimeSpan.Zero, paused);
            }
        }
    }

    public void TogglePause()
    {
        lock (gate)
        {
            if (!started || finished || stop.IsCancellationRequested) return;
            paused = !paused;
            if (paused) clock.Stop();
            else clock.Start();
            if (changed.CurrentCount == 0) changed.Release();
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            if (!finished) stop.Cancel();
        }
    }

    public Task RunAsync()
    {
        lock (gate)
        {
            if (started || !preset.IsValid() || (preset.PositionMode != 0 && preset.Points.Length == 0) || countdownSeconds is < 0 or > 60)
                throw new InvalidOperationException("클릭 설정 또는 실행 상태를 확인하세요.");
            started = true;
            clock.Start();
            return Task.Run(LoopAsync);
        }
    }

    private async Task LoopAsync()
    {
        var deadline = preset.RepeatMode == 2 ? countdown + TimeSpan.FromSeconds(preset.DurationSeconds) : TimeSpan.MaxValue;
        var next = countdown;
        try
        {
            while (true)
            {
                int wait;
                lock (gate)
                {
                    if (stop.IsCancellationRequested) break;
                    if (paused)
                    {
                        if (locked) mouse.Release();
                        locked = false;
                        wait = Timeout.Infinite;
                    }
                    else
                    {
                        var now = clock.Elapsed;
                        if (now >= deadline) break;
                        if (now >= next)
                        {
                            var point = preset.Target(groups);
                            if (point != null)
                            {
                                if (locked) mouse.Release();
                                locked = false;
                                mouse.Move(point.X, point.Y);
                            }
                            if (preset.LockCursor && !locked)
                            {
                                mouse.LockCursor();
                                locked = true;
                            }
                            mouse.Click(point?.Button ?? preset.MouseButton, (point?.Method ?? preset.Method) + 1);
                            groups++;
                            if (preset.RepeatMode == 1 && groups >= preset.Count) break;
                            next = now + TimeSpan.FromMilliseconds(point?.DelayMs ?? preset.IntervalMilliseconds);
                        }
                        var due = next < deadline ? next : deadline;
                        wait = Math.Max(1, (int)Math.Ceiling((due - clock.Elapsed).TotalMilliseconds));
                    }
                }
                await changed.WaitAsync(wait, stop.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally
        {
            lock (gate)
            {
                clock.Stop();
                finished = true;
                paused = false;
            }
            changed.Dispose();
            stop.Dispose();
            mouse.Release();
        }
    }
}
