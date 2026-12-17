using ClickPilot.Models;
using ClickPilot.Services;

namespace ClickPilot.Tests;

public sealed class ClickEngineTests
{
    private sealed class Mouse : IMouseInput
    {
        public readonly List<(int, int)> Sent = [];
        public readonly TaskCompletionSource First = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool Locked, Released, Fail;
        public void LockCursor() => Locked = true;
        public void Release() { Released = true; Locked = false; }
        public void Move(int x, int y) => throw new InvalidOperationException();
        public void Click(int button, int clicks)
        {
            if (Fail) throw new InvalidOperationException();
            Sent.Add((button, clicks));
            First.TrySetResult();
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    public async Task CountsGroups(int button, int method)
    {
        var mouse = new Mouse();
        var engine = new ClickEngine(mouse, new() { MouseButton = button, Method = method, Count = 3, IntervalMilliseconds = 5 }, 0);
        await engine.RunAsync().WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(3, engine.Progress.Groups);
        Assert.Equal(Enumerable.Repeat((button, method + 1), 3), mouse.Sent);
        Assert.True(mouse.Released);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    public async Task StopInterruptsLongWait(int countdown)
    {
        var mouse = new Mouse();
        var engine = new ClickEngine(mouse, new() { RepeatMode = 0, IntervalMilliseconds = 359999999, LockCursor = true }, countdown);
        var task = engine.RunAsync();
        if (countdown == 0) await mouse.First.Task.WaitAsync(TimeSpan.FromSeconds(2));
        else await Task.Delay(30);
        Assert.Throws<InvalidOperationException>(() => { _ = engine.RunAsync(); });
        engine.Stop();
        await task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(countdown == 0 ? 1 : 0, mouse.Sent.Count);
        Assert.True(mouse.Released);
        Assert.False(mouse.Locked);
    }

    [Fact]
    public async Task PausedTimeDoesNotAdvanceOrSendInput()
    {
        var mouse = new Mouse();
        var engine = new ClickEngine(mouse, new() { RepeatMode = 0, IntervalMilliseconds = 20 }, 0);
        var task = engine.RunAsync();
        await mouse.First.Task.WaitAsync(TimeSpan.FromSeconds(2));
        engine.TogglePause();
        var snapshot = engine.Progress;
        await Task.Delay(100);
        Assert.Equal(snapshot, engine.Progress);
        Assert.Equal(snapshot.Groups, mouse.Sent.Count);
        engine.TogglePause();
        await Task.Delay(100);
        engine.Stop();
        await task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(engine.Progress.Groups > snapshot.Groups);
    }

    [Fact]
    public async Task DurationEndsBeforeNextClick()
    {
        var mouse = new Mouse();
        var engine = new ClickEngine(mouse, new() { RepeatMode = 2, DurationSeconds = 1, IntervalMilliseconds = 10000 }, 0);
        await engine.RunAsync().WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Single(mouse.Sent);
        Assert.True(engine.Progress.Elapsed >= TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task InputFailureReleasesCursor()
    {
        var mouse = new Mouse { Fail = true };
        var engine = new ClickEngine(mouse, new() { LockCursor = true }, 0);
        await Assert.ThrowsAsync<InvalidOperationException>(engine.RunAsync);
        Assert.True(mouse.Released);
        Assert.False(mouse.Locked);
    }
}
