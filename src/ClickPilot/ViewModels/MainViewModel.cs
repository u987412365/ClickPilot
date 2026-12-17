using System.ComponentModel;
using System.Windows.Input;
using ClickPilot.Models;

namespace ClickPilot.ViewModels;

public sealed partial class MainViewModel : INotifyPropertyChanged
{
    public string[] Buttons { get; } = ["왼쪽 버튼", "오른쪽 버튼", "가운데 버튼"];
    public string[] Methods { get; } = ["단일 클릭", "더블 클릭", "트리플 클릭"];
    public string[] Modes { get; } = ["무한", "횟수", "시간"];
    public string[] Positions { get; } = ["현재 커서", "고정 좌표", "다중 좌표"];
    public int MouseButtonIndex { get; set => Change(ref field, value); }
    public int PositionIndex { get; set { if (Change(ref field, value)) Refresh(); } }
    public bool HideOnStart { get; set => Change(ref field, value); } = true;
    public bool ShowOnStop { get; set => Change(ref field, value); } = true;
    public bool Pinned
    {
        get;
        set => Change(ref field, value);
    }

    public NumberField Hours { get; } = new("시간", "시간", 0, 0, 99);
    public NumberField Minutes { get; } = new("분", "분", 0, 0, 59);
    public NumberField Seconds { get; } = new("초", "초", 1, 0, 59);
    public NumberField Milliseconds { get; } = new("밀리초", "ms", 500, 0, 999);
    public NumberField Count { get; } = new("반복 횟수", "회", 30, 1, 999999);
    public NumberField Duration { get; } = new("반복 시간", "초", 60, 1, 999999);
    public int MethodIndex
    {
        get;
        set { if (Change(ref field, value)) Refresh(); }
    }
    public int ModeIndex
    {
        get;
        set { if (Change(ref field, value)) Refresh(); }
    } = 1;
    public NumberField? RepeatField => ModeIndex switch { 1 => Count, 2 => Duration, _ => null };

    private ClickInterval? Interval =>
        Hours.Value is int h && Minutes.Value is int m && Seconds.Value is int s && Milliseconds.Value is int ms
            ? new(h, m, s, ms) : null;
    public string Rate => Interval is { TotalMilliseconds: > 0 } interval
        ? FormatRate(ExpectedRate(interval.TotalMilliseconds, false)) + " CPS" : "— CPS";
    private static string FormatRate(double rate) => rate < 0.01 ? "< 0.01" : rate.ToString("F2");
    public string RateHint => Interval is { TotalMilliseconds: > 0 } interval
        ? $"초당 {FormatRate(ExpectedRate(interval.TotalMilliseconds, true))}회 반복 · 예상 평균"
        : "유효한 간격을 입력하세요.";
    private bool DuplicateKeys => new[] { ToggleKey, RecordKey, PauseKey, WindowKey }.Distinct().Count() != 4;
    internal bool HasInvalidInput => ValidationError is not null || DuplicateKeys;
    private string? ValidationError => Interval switch
    {
        null => "간격 입력 범위를 확인하세요",
        { TotalMilliseconds: 0 } => "간격은 1ms 이상이어야 합니다",
        _ when RepeatField?.Invalid == true => $"{RepeatField.Name}에 1~999999 사이의 정수를 입력하세요",
        _ when Countdown.Invalid => "시작 대기는 0~60초입니다",
        _ => null
    };

    public ICommand QuickInterval { get; }

    public MainViewModel()
    {
        foreach (var input in new[] { Hours, Minutes, Seconds, Milliseconds, Count, Duration, Countdown })
            input.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(NumberField.Text)) { Refresh(); Edited?.Invoke(); } };

        RecordCommand = new RelayCommand(_ => ToggleRecording());
        EditCommand = new RelayCommand(_ => { if (CanConfigure) EditorRequested?.Invoke(); });
        ToggleClick = new RelayCommand(_ => Toggle());
        QuickInterval = new RelayCommand(parameter =>
        {
            if (!int.TryParse(parameter as string, out int ms)) return;
            Hours.Text = Minutes.Text = "0";
            Seconds.Text = (ms / 1000).ToString();
            Milliseconds.Text = (ms % 1000).ToString();
        });
    }

    public string SaveStatus
    {
        get;
        internal set { field = value; PropertyChanged?.Invoke(this, new(nameof(SaveStatus))); }
    } = "설정 불러오는 중";

    internal event Action? Edited;

    private bool Change<T>(ref T fieldValue, T value,
        [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(fieldValue, value)) return false;
        fieldValue = value;
        PropertyChanged?.Invoke(this, new(name));
        Edited?.Invoke();
        return true;
    }

    internal void Restore(AppSettings settings, ClickPreset preset)
    {
        CheckUpdates = settings.CheckUpdates;
        Countdown.Text = settings.CountdownSeconds.ToString();

        RecordKey = settings.RecordKey;
        ToggleKey = settings.ToggleKey;
        PauseKey = settings.PauseKey;
        WindowKey = settings.WindowKey;

        Pinned = settings.Pinned;
        HideOnStart = settings.HideOnStart;
        ShowOnStop = settings.ShowOnStop;
        RestorePreset(preset);
    }

    private void RestorePreset(ClickPreset preset)
    {
        Points = preset.Points;
        Notify(nameof(Points), nameof(PointCount));
        LockCursor = preset.LockCursor;
        MouseButtonIndex = preset.MouseButton;
        MethodIndex = preset.Method;
        ModeIndex = preset.RepeatMode;
        PositionIndex = preset.PositionMode;
        var interval = TimeSpan.FromMilliseconds(preset.IntervalMilliseconds);
        Hours.Text = ((int)interval.TotalHours).ToString();
        Minutes.Text = interval.Minutes.ToString();
        Seconds.Text = interval.Seconds.ToString();
        Milliseconds.Text = interval.Milliseconds.ToString();
        Count.Text = preset.Count.ToString();
        Duration.Text = preset.DurationSeconds.ToString();
        Refresh();
    }

    internal AppSettings CaptureSettings(AppSettings previous) => previous with
    {
        LastPresetId = Active.Id,
        CheckUpdates = CheckUpdates,
        CountdownSeconds = Countdown.Value ?? previous.CountdownSeconds,
        RecordKey = DuplicateKeys ? previous.RecordKey : RecordKey,
        ToggleKey = DuplicateKeys ? previous.ToggleKey : ToggleKey,
        PauseKey = DuplicateKeys ? previous.PauseKey : PauseKey,
        WindowKey = DuplicateKeys ? previous.WindowKey : WindowKey,
        Pinned = Pinned,
        HideOnStart = HideOnStart,
        ShowOnStop = ShowOnStop
    };

    internal ClickPreset Capture(ClickPreset previous) => previous with
    {
        Points = Points,
        LockCursor = LockCursor,
        MouseButton = MouseButtonIndex,
        Method = MethodIndex,
        RepeatMode = ModeIndex,
        PositionMode = PositionIndex,
        IntervalMilliseconds = Interval is { TotalMilliseconds: > 0 } valid
            ? valid.TotalMilliseconds : previous.IntervalMilliseconds,
        Count = Count.Value ?? previous.Count,
        DurationSeconds = Duration.Value ?? previous.DurationSeconds
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Refresh()
    {
        PropertyChanged?.Invoke(this, new(nameof(RepeatField)));
        ResetProgress();
        PropertyChanged?.Invoke(this, new(nameof(Rate)));
        PropertyChanged?.Invoke(this, new(nameof(RateHint)));
    }
}
