using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ClickPilot.Interop;
using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class MainWindow : Window
{
    private readonly AutoSave save;
    private readonly MainViewModel model;
    private readonly DispatcherTimer progress = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private HwndSource? source;
    private Hotkeys? keys;
    private RecorderWindow? recorder;
    private bool closing;
    private bool readyToClose;

    internal MainWindow(UserDataStore store, AppSettings settings, ClickPreset preset)
    {
        InitializeComponent();
        model = (MainViewModel)DataContext;
        model.Restore(settings, preset);
        save = new AutoSave(store, model, preset);
        if (settings.MainWindow is { } bounds)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = bounds.Left;
            Top = bounds.Top;
            SourceInitialized += (_, _) => WindowPlacement.KeepVisible(this);
        }
        progress.Tick += (_, _) => model.UpdateProgress();
        model.ActivityChanged += active =>
        {
            if (active)
            {
                SettingsButton.IsChecked = false;
                progress.Start();
            }
            else progress.Stop();
        };
        model.VisibilityRequested += SetVisible;
        model.RecordingRequested += Record;
        model.EditorRequested += () =>
        {
            model.SetEditing(true);
            try { new PointEditorWindow(new PointEditor(model, new MouseInput())) { Owner = this }.ShowDialog(); }
            finally { model.SetEditing(false); }
        };
        Loaded += OnLoaded;

        void OnLoaded(object sender, RoutedEventArgs args)
        {
            Loaded -= OnLoaded;
            source = (HwndSource)PresentationSource.FromVisual(this);
            source.AddHook(OnMessage);
            keys = new Hotkeys(new HotkeyRegistry(source.Handle));
            model.Attach(keys, new MouseInput());
            save.Start();
            TrackPosition();
            LocationChanged += OnLocationChanged;
            if (store.Blocked)
                MessageBox.Show(this, "설정 또는 프리셋 파일을 읽을 수 없습니다. 해당 파일은 덮어쓰지 않습니다.\n%LOCALAPPDATA%\\ClickPilot 폴더의 원본과 백업을 확인하세요.",
                    "설정 복원 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Record(bool start)
    {
        if (!start) { recorder?.Close(); return; }
        try
        {
            var area = CoordinateRecorder.CursorMonitor();
            SettingsButton.IsChecked = false;
            recorder = new RecorderWindow(model, area);
            recorder.Closed += (_, _) => recorder = null;
            recorder.Begin();
        }
        catch (InvalidOperationException ex)
        {
            recorder?.Close();
            SetVisible(true);
            MessageBox.Show(this, ex.Message, "좌표 기록 오류");
        }
    }

    private nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (message == WM_HOTKEY && !closing)
        {
            handled = true;
            model.Handle((Hotkey)(int)wParam, IsVisible && WindowState != WindowState.Minimized);
        }
        return 0;
    }

    private void SetVisible(bool visible)
    {
        if (closing) return;
        if (!visible)
        {
            SettingsButton.IsChecked = false;
            Hide();
            return;
        }
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    protected override void OnClosed(EventArgs e)
    {
        progress.Stop();
        _ = model.StopAsync();
        if (source is { IsDisposed: false }) source.RemoveHook(OnMessage);
        keys?.Clear();
        base.OnClosed(e);
    }

    private void OnLocationChanged(object? sender, EventArgs args) => TrackPosition();

    private void TrackPosition()
    {
        if (WindowState == WindowState.Normal && double.IsFinite(Left) && double.IsFinite(Top))
            save.Move(new WindowBounds(Left, Top, Width, Height));
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (readyToClose || e.Cancel) return;
        e.Cancel = true;
        if (closing) return;
        closing = true;
        recorder?.Close();
        IsEnabled = false;
        var stopped = model.StopAsync();
        await Task.Yield();
        await stopped;
        if (!await save.FlushAsync() && MessageBox.Show(this,
            "일부 변경 사항을 저장하지 못했습니다. 저장하지 않고 종료하시겠습니까?",
            "저장 실패", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            closing = false;
            IsEnabled = true;
            return;
        }
        LocationChanged -= OnLocationChanged;
        save.Stop();
        source?.RemoveHook(OnMessage);
        source = null;
        keys?.Clear();
        readyToClose = true;
        Close();
    }

    private void DragTitle(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
}
