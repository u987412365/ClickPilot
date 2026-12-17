using System.Windows.Input;
using ClickPilot.Models;

namespace ClickPilot.ViewModels;

public sealed partial class MainViewModel
{
    public ClickPoint[] Points { get; private set; } = [];
    public int RecordKey { get; set { if (Change(ref field, value)) ConfigureKeys(); } } = 4;
    public bool Recording { get; private set; }
    public bool Editing { get; private set; }
    public bool CanConfigure => Idle && !Recording && !Editing;
    public bool CanRecord => Idle && !Editing;
    public string RecordLabel => Recording ? "기록 종료" : "좌표 기록";
    public string PointCount => $"등록된 좌표   {Points.Length}개";
    public ICommand RecordCommand { get; }
    public ICommand EditCommand { get; }
    internal event Action<bool>? RecordingRequested;
    internal event Action? EditorRequested;

    private void ToggleRecording()
    {
        if (!CanRecord) return;
        RecordingRequested?.Invoke(!Recording);
    }

    internal void SetRecording(bool active)
    {
        Recording = active;
        Notify(nameof(Recording), nameof(CanConfigure), nameof(RecordLabel));
        ResetProgress();
    }

    internal void SetEditing(bool active)
    {
        Editing = active;
        Notify(nameof(Editing), nameof(CanConfigure), nameof(CanRecord));
        UpdateProgress();
    }

    internal void ReplacePoints(ClickPoint[] points)
    {
        if (!Idle || points.Any(p => !p.IsValid())) throw new InvalidOperationException("좌표 입력을 확인하세요.");
        Points = points;
        if (points.Length != 0 && PositionIndex == 0) PositionIndex = 2;
        Notify(nameof(Points), nameof(PointCount));
        Refresh();
        Edited?.Invoke();
    }

    private IEnumerable<ClickPoint> ActivePoints => PositionIndex switch
    {
        1 => Points.Take(1),
        2 => Points,
        _ => []
    };

    private double ExpectedRate(int interval, bool groups)
    {
        if (PositionIndex == 0 || Points.Length == 0)
            return 1000d * (groups ? 1 : MethodIndex + 1) / interval;
        return 1000d * ActivePoints.Sum(p => groups ? 1d : (p.Method ?? MethodIndex) + 1d)
            / ActivePoints.Sum(p => (double)(p.DelayMs ?? interval));
    }

    private double ExpectedSeconds(int gaps)
    {
        int ms = Interval?.TotalMilliseconds ?? 0;
        if (PositionIndex == 0 || Points.Length == 0) return gaps * (double)ms / 1000;
        int length = PositionIndex == 1 ? 1 : Points.Length;
        return (ActivePoints.Sum(p => (double)(p.DelayMs ?? ms)) * (gaps / length)
            + Points.Take(gaps % length).Sum(p => (double)(p.DelayMs ?? ms))) / 1000;
    }
}
