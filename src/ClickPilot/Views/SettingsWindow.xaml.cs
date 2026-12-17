using System.Windows;
using System.Windows.Input;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class SettingsWindow : Window
{
    internal event Action? UpdateRequested;

    internal SettingsWindow(MainViewModel model)
    {
        InitializeComponent();
        DataContext = model;
        VersionText.Text = $"현재 v{ReleaseClient.Current.ToString(3)}";
        MaxHeight = SystemParameters.WorkArea.Height;
    }

    internal void SetUpdateState(bool checking, string label)
    {
        UpdateButton.IsEnabled = !checking;
        UpdateButton.Content = checking ? "확인 중…" : label;
    }

    private void CheckUpdate(object sender, RoutedEventArgs e) => UpdateRequested?.Invoke();
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void DragTitle(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}
