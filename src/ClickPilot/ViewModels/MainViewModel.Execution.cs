using System.Windows.Input;
using ClickPilot.Services;

namespace ClickPilot.ViewModels;

public sealed partial class MainViewModel
{
    private Hotkeys? keys;
    private IMouseInput? mouse;
    private ClickEngine? engine;
    private Task running = Task.CompletedTask;
    private ClickProgress progress;
    private string? result, failure;
    private bool emergency;

    public NumberField Countdown { get; } = new("시작 대기", "초", 3, 0, 60);
    public bool LockCursor { get; set => Change(ref field, value); }
    public int[] FunctionKeys { get; } = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];
    public int ToggleKey { get; set { if (Change(ref field, value)) ConfigureKeys(); } } = 3;
    public int PauseKey { get; set { if (Change(ref field, value)) ConfigureKeys(); } } = 5;
    public int PreviewKey { get; set { if (Change(ref field, value)) ConfigureKeys(); } } = 7;
    public int WindowKey { get; set { if (Change(ref field, value)) ConfigureKeys(); } } = 6;
    public ICommand ToggleClick { get; }
    public bool Idle => engine is null;
    public string ActionText => Idle ? "자동 클릭 시작" : "자동 클릭 중지";
    public string EmergencyText => keys?.Has(Hotkey.Emergency) == true ? "긴급 정지" : "긴급 정지 사용 불가";
    public string KeyHint => $"F{ToggleKey} 시작·중지   F{RecordKey} 기록   F{PauseKey} 일시정지·재개   F{WindowKey} 창 표시·숨기기   F{PreviewKey} 전체 미리보기";
    public string? KeyWarning => keys?.Warning;
    private string? BlockReason => ValidationError ?? (PositionIndex != 0 && Points.Length == 0 ? $"F{RecordKey} 또는 목록 편집으로 좌표를 추가하세요" : null)
        ?? (keys is { CanStart: false } ? KeyWarning ?? "정지 키를 확인하세요" : null);
    public bool CanToggle => !Idle || (CanConfigure && keys?.CanStart == true && BlockReason is null);
    public bool HasError => failure != null || BlockReason != null || KeyWarning != null;
    public string Status => Recording ? "좌표 기록 중" : failure ?? BlockReason ?? (!Idle
        ? progress.Paused ? "일시정지" : progress.Countdown > TimeSpan.Zero
            ? $"{Math.Ceiling(progress.Countdown.TotalSeconds)}초 후 시작" : "클릭 중"
        : KeyWarning ?? result ?? "대기 중");

    public double Percent => ModeIndex switch
    {
        1 when Count.Value is int n => Math.Min(100, 100d * progress.Groups / n),
        2 when Duration.Value is int seconds => Math.Min(100, 100 * progress.Elapsed.TotalSeconds / seconds),
        _ => 0
    };

    public string Progress
    {
        get
        {
            string count = ModeIndex == 1 && Count.Value is int n ? $"{progress.Groups} / {n}회" : $"{progress.Groups}회";
            if (Idle && result == null && failure == null) return count;
            string elapsed = FormatTime(progress.Elapsed.TotalSeconds);
            if (ModeIndex == 0 || failure != null) return $"{count} · {elapsed}";
            if (Idle) return $"{count} · {(int)Percent}% · {elapsed}";
            double remaining = ModeIndex == 2 ? (Duration.Value ?? 0) - progress.Elapsed.TotalSeconds
                : ExpectedSeconds(Math.Max(0, (Count.Value ?? 0) - 1)) - progress.Elapsed.TotalSeconds;
            return $"{count} · {(int)Percent}% · {elapsed} / 약 {FormatTime(Math.Ceiling(remaining))}";
        }
    }

    private static string FormatTime(double seconds)
    {
        long total = (long)Math.Max(0, seconds);
        return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
    }

    internal event Action? PreviewRequested;
    internal event Action<bool>? VisibilityRequested;
    internal event Action<bool>? ActivityChanged;
    internal void Attach(Hotkeys hotkeys, IMouseInput input)
    {
        keys = hotkeys;
        mouse = input;
        ConfigureKeys();
    }

    private void ConfigureKeys()
    {
        keys?.Configure(ToggleKey, PauseKey, WindowKey, RecordKey, PreviewKey);
        Notify(nameof(EmergencyText), nameof(KeyHint), nameof(KeyWarning));
        ResetProgress();
    }

    internal void Handle(Hotkey key, bool visible)
    {
        if (keys?.Has(key) != true) return;
        if (key == Hotkey.Preview)
        {
            if (Idle && !Recording) PreviewRequested?.Invoke();
            return;
        }
        if (Editing && key != Hotkey.Emergency) return;
        switch (key)
        {
            case Hotkey.Record: ToggleRecording(); break;
            case Hotkey.Toggle: Toggle(); break;
            case Hotkey.Pause:
                engine?.TogglePause();
                UpdateProgress();
                break;
            case Hotkey.Window: VisibilityRequested?.Invoke(!visible); break;
            case Hotkey.Emergency:
                if (Recording) ToggleRecording();
                emergency = true;
                engine?.Stop();
                VisibilityRequested?.Invoke(true);
                break;
        }
    }

    private void Toggle()
    {
        if (engine != null)
        {
            engine.Stop();
            return;
        }
        if (!CanToggle || mouse == null) return;
        // 저장용 이전 값에 의존하지 않고 현재 활성 입력을 검증한 뒤 사본을 만든다.
        var preset = Capture(new());
        if (!preset.IsValid()) return;
        emergency = false;
        failure = result = null;
        engine = new ClickEngine(mouse, preset, Countdown.Value!.Value);
        running = ExecuteAsync(engine);
    }

    private async Task ExecuteAsync(ClickEngine run)
    {
        try
        {
            if (Pinned) VisibilityRequested?.Invoke(true);
            else if (HideOnStart && keys!.Has(Hotkey.Window)) VisibilityRequested?.Invoke(false);
            ActivityChanged?.Invoke(true);
            UpdateProgress();
            await run.RunAsync();
            result = emergency ? "긴급 정지" : "종료";
        }
        catch (Exception ex)
        {
            failure = ex is InvalidOperationException ? ex.Message : "자동 클릭 오류";
        }
        finally
        {
            progress = run.Progress;
            engine = null;
            ActivityChanged?.Invoke(false);
            UpdateProgress();
            if (ShowOnStop || emergency || failure != null) VisibilityRequested?.Invoke(true);
        }
    }

    internal Task StopAsync()
    {
        engine?.Stop();
        return running;
    }

    private void ResetProgress()
    {
        if (Idle)
        {
            progress = default;
            failure = result = null;
        }
        UpdateProgress();
    }

    internal void UpdateProgress()
    {
        if (engine != null) progress = engine.Progress;
        Notify(nameof(Progress), nameof(Percent), nameof(Status), nameof(HasError),
            nameof(Idle), nameof(CanRecord), nameof(CanConfigure), nameof(ActionText), nameof(CanToggle));
    }

    private void Notify(params string[] names)
    {
        foreach (string name in names) PropertyChanged?.Invoke(this, new(name));
    }
}
