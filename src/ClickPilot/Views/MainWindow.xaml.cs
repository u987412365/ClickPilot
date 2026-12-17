using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ClickPilot.Interop;
using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class MainWindow : Window
{
    private readonly AutoSave save;
    private bool closing;
    private bool readyToClose;

    internal MainWindow(UserDataStore store, AppSettings settings, ClickPreset preset)
    {
        InitializeComponent();
        var model = (MainViewModel)DataContext;
        model.Restore(settings, preset);
        save = new AutoSave(store, model, preset);
        if (settings.MainWindow is { } bounds)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = bounds.Left;
            Top = bounds.Top;
            SourceInitialized += (_, _) => WindowPlacement.KeepVisible(this);
        }
        Loaded += (_, _) =>
        {
            save.Start();
            TrackPosition();
            LocationChanged += OnLocationChanged;
            if (store.Blocked)
                MessageBox.Show(this, "설정 또는 프리셋 파일을 읽을 수 없습니다. 해당 파일은 덮어쓰지 않습니다.\n%LOCALAPPDATA%\\ClickPilot 폴더의 원본과 백업을 확인하세요.",
                    "설정 복원 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
        };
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
        IsEnabled = false;
        await Task.Yield();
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
