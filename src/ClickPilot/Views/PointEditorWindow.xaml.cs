using System.Windows;
using ClickPilot.ViewModels;

namespace ClickPilot.Views;

public partial class PointEditorWindow : Window
{
    internal PointEditorWindow(PointEditor editor)
    {
        InitializeComponent();
        DataContext = editor;
    }

    private void Drag(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void PreviewAll(object sender, RoutedEventArgs e) => ShowPreview();

    internal async void ShowPreview() =>
        await CoordinatePreview.ShowAsync(this, ((PointEditor)DataContext).Points);

    private void Clear(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, "등록된 좌표를 모두 삭제할까요?", Title, MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            ((PointEditor)DataContext).Edit.Execute("clear");
    }
}
