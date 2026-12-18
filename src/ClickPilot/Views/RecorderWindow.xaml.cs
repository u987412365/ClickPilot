using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ClickPilot.Interop;
using ClickPilot.Models;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class RecorderWindow : Window
{
    private readonly MainViewModel model;
    private readonly CoordinateRecorder recorder;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(20) };
    private readonly int initialCount;
    private readonly WorkArea area;
    private RecordingCursor? cursor;

    internal RecorderWindow(MainViewModel model, WorkArea area)
    {
        InitializeComponent();
        DataContext = this.model = model;
        initialCount = model.Points.Length;
        UndoButton.IsEnabled = false;
        recorder = new CoordinateRecorder(point => Dispatcher.InvokeAsync(() => Append(point), DispatcherPriority.Send));
        this.area = area;
        timer.Tick += Tick;
    }

    internal void Begin()
    {
        Cursor = RecordingCursor.WindowArrow;
        ForceCursor = true;
        Show();
        CoordinateRecorder.Center(new WindowInteropHelper(this).Handle, area);
        UpdatePosition();
        recorder.Start();
        cursor = RecordingCursor.Start();
        model.SetRecording(true);
        timer.Start();
    }

    private void Append(ClickPoint point)
    {
        if (!timer.IsEnabled) return;
        model.ReplacePoints([.. model.Points, point]);
        UndoButton.IsEnabled = true;
    }

    private void UpdatePosition()
    {
        var (x, y) = CoordinateRecorder.Cursor();
        cursor?.Check();
        Position.Text = $"X   {x}       Y   {y}";
    }

    private void Tick(object? sender, EventArgs e)
    {
        try
        {
            UpdatePosition();
        }
        catch (InvalidOperationException ex)
        {
            Close();
            MessageBox.Show(ex.Message, "좌표 기록 오류");
        }
    }

    private void Undo(object sender, RoutedEventArgs e)
    {
        if (model.Points.Length > initialCount) model.ReplacePoints(model.Points[..^1]);
        UndoButton.IsEnabled = model.Points.Length > initialCount;
    }

    private void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void End(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();
        cursor?.Dispose();
        timer.Tick -= Tick;
        try { recorder.Dispose(); }
        catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, "좌표 기록 오류"); }
        model.SetRecording(false);
        base.OnClosed(e);
    }
}
