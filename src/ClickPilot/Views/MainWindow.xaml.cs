using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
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
    private PointEditorWindow? pointEditor;
    private readonly CancellationTokenSource lifetime = new();
    private bool checking;
    private bool closing;
    private bool readyToClose;

    internal MainWindow(UserDataStore store, AppSettings settings)
    {
        InitializeComponent();
        model = (MainViewModel)DataContext;
        model.Initialize(settings, store.Catalog);
        save = new AutoSave(store, model, settings);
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
                progress.Start();
            }
            else progress.Stop();
        };
        model.VisibilityRequested += SetVisible;
        model.RecordingRequested += Record;
        model.PreviewRequested += () =>
        {
            if (CoordinatePreview.Dismiss()) return;
            if (pointEditor is { IsVisible: true, IsEnabled: true }) pointEditor.ShowPreview();
            else if (model.CanConfigure) ShowPreview();
        };
        model.EditorRequested += () =>
        {
            model.SetEditing(true);
            try
            {
                pointEditor = new PointEditorWindow(new PointEditor(model, new MouseInput())) { Owner = this };
                pointEditor.ShowDialog();
            }
            finally
            {
                pointEditor = null;
                model.SetEditing(false);
            }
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
            PresetPicker.SelectionChanged += SelectPreset;
            TrackPosition();
            LocationChanged += OnLocationChanged;
            if (settings.CheckUpdates && !store.Blocked) _ = CheckUpdateAsync(false);
            if (store.Blocked)
                MessageBox.Show(this, "설정 또는 프리셋 파일을 읽을 수 없습니다. 해당 파일은 덮어쓰지 않습니다.\n%LOCALAPPDATA%\\ClickPilot 폴더의 원본과 백업을 확인하세요.",
                    "설정 복원 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private SettingsWindow? settingsDialog;
    private string updateLabel = "확인 전";

    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        if (!model.CanConfigure || closing) return;
        model.SetEditing(true);
        try
        {
            settingsDialog = new SettingsWindow(model) { Owner = this };
            settingsDialog.SetUpdateState(checking, updateLabel);
            settingsDialog.UpdateRequested += async () => await CheckUpdateAsync(true);
            settingsDialog.ShowDialog();
        }
        finally
        {
            settingsDialog = null;
            model.SetEditing(false);
        }
    }

    private async Task CheckUpdateAsync(bool manual)
    {
        if (checking || closing) return;
        checking = true;
        settingsDialog?.SetUpdateState(true, updateLabel);
        string label = "확인 전";
        try
        {
            var release = await Task.Run(() => ReleaseClient.LatestAsync(lifetime.Token));
            if (closing || !model.CheckUpdates && !manual) return;
            if (release.Version <= ReleaseClient.Current)
            {
                label = "최신 버전입니다";
                return;
            }
            label = $"새 버전 v{release.Version}";
            if ((settingsDialog == null && !model.CanConfigure) || !IsVisible || WindowState == WindowState.Minimized) return;
            model.SetEditing(true);
            try
            {
                if (new UpdateWindow(release, save) { Owner = (Window?)settingsDialog ?? this }.ShowDialog() == true)
                {
                    settingsDialog?.Close();
                    closing = readyToClose = true;
                    LocationChanged -= OnLocationChanged;
                    save.Stop();
                    keys?.Clear();
                    Close();
                }
            }
            finally { if (!closing && settingsDialog == null) model.SetEditing(false); }
        }
        catch (Exception)
        {
            label = "확인 실패";
            if (!closing && manual && settingsDialog != null)
                MessageBox.Show(settingsDialog, "공식 릴리스 정보를 확인할 수 없습니다. 잠시 후 다시 시도하세요.");
        }
        finally
        {
            checking = false;
            updateLabel = label;
            settingsDialog?.SetUpdateState(false, label);
        }
    }

    private void SelectPreset(object sender, SelectionChangedEventArgs e)
    {
        int index = PresetPicker.SelectedIndex;
        if (index >= 0 && index != model.PresetIndex && model.CanConfigure)
            ChangePreset(index, false);
    }

    private void ManagePreset(object sender, RoutedEventArgs e) =>
        ChangePreset(-1, ((Button)sender).Tag as string == "new");

    private async void ChangePreset(int index, bool create)
    {
        if (!model.CanConfigure || closing) return;
        model.SetEditing(true);
        try
        {
            if (!await save.FlushAsync())
            {
                if (!closing) MessageBox.Show(this, "현재 설정을 저장하지 못해 전환을 중단했습니다.", "프리셋");
                return;
            }
            if (closing) return;
            if (index >= 0) model.ChangePreset("select", index: index);
            else new PresetWindow(model, create, save.FlushAsync) { Owner = this }.ShowDialog();
        }
        finally
        {
            PresetPicker.GetBindingExpression(ComboBox.SelectedIndexProperty)?.UpdateTarget();
            model.SetEditing(false);
        }
    }

    private void PreviewAll(object sender, RoutedEventArgs e) => ShowPreview();

    private async void ShowPreview()
    {
        if (!model.CanConfigure || closing) return;
        model.SetEditing(true);
        try { await CoordinatePreview.ShowAsync(this, model.Points); }
        finally { model.SetEditing(false); }
    }

    private void Record(bool start)
    {
        if (!start) { recorder?.Close(); return; }
        try
        {
            var area = CoordinateRecorder.CursorMonitor();
            recorder = new RecorderWindow(model, area);
            recorder.Closed += (_, _) =>
            {
                recorder = null;
                SetVisible(true);
            };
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
            if ((Hotkey)(int)wParam == Hotkey.Emergency) CoordinatePreview.Dismiss();
            model.Handle((Hotkey)(int)wParam, IsVisible && WindowState != WindowState.Minimized);
        }
        return 0;
    }

    private void SetVisible(bool visible)
    {
        if (closing) return;
        if (!visible)
        {
            Hide();
            return;
        }
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    protected override void OnClosed(EventArgs e)
    {
        lifetime.Cancel();
        lifetime.Dispose();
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
