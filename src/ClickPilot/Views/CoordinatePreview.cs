using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using ClickPilot.Interop;
using ClickPilot.Models;

namespace ClickPilot.Views;

internal static class CoordinatePreview
{
    private static TaskCompletionSource? active;

    public static bool Dismiss()
    {
        if (active == null) return false;
        active.TrySetResult();
        return true;
    }

    public static async Task ShowAsync(Window owner, ClickPoint[] points)
    {
        if (active != null) return;
        bool background = !owner.IsVisible || owner.WindowState == WindowState.Minimized;
        if (points.Length == 0)
        {
            if (background) return;
            MessageBox.Show(owner, "좌표를 기록하거나 목록 편집에서 추가하세요.", "전체 미리보기");
            return;
        }

        var windows = new List<Window>();
        var done = active = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var main = owner.Owner ?? owner;
        string? warning = null;
        try
        {
            var screens = points.Select(p => CoordinateRecorder.ScreenAt(p.X, p.Y)).OfType<WorkArea>().Distinct().ToArray();
            if (screens.Length == 0) throw new InvalidOperationException("모든 좌표가 현재 화면 밖에 있습니다.");
            int visible = 0;
            foreach (var screen in screens)
            {
                var canvas = new Canvas { Width = screen.Right - screen.Left, Height = screen.Bottom - screen.Top };
                var window = new Window
                {
                    Title = "전체 좌표 미리보기", Owner = background ? null : owner, WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Topmost = true,
                    ShowInTaskbar = false, Opacity = 0, Width = 100, Height = 100,
                    Background = new SolidColorBrush(Color.FromArgb(45, 5, 10, 21)),
                    Content = new Viewbox { Stretch = Stretch.Fill, Child = canvas }
                };
                windows.Add(window);
                window.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) done.TrySetResult(); };
                window.MouseUp += (_, _) => done.TrySetResult();
                window.Closed += (_, _) => done.TrySetResult();
                window.Show();
                CoordinateRecorder.CoverScreen(new WindowInteropHelper(window).Handle, screen);
                int diameter = (int)Math.Round(32 * VisualTreeHelper.GetDpi(window).DpiScaleX);
                var markers = PreviewLayout.Arrange(points, screen, diameter).ToArray();
                visible += markers.Length;
                Draw(canvas, markers, diameter);
            }
            owner.IsEnabled = false;
            main.Opacity = owner.Opacity = 0;
            foreach (var window in windows) window.Opacity = 1;
            windows[^1].Activate();
            await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(7)));
            if (visible < points.Length)
                warning = $"화면 밖이거나 표시 공간이 부족한 좌표가 {points.Length - visible}개 있습니다.";
        }
        catch (InvalidOperationException ex) { warning = ex.Message; }
        finally
        {
            foreach (var window in windows) if (window.IsVisible) window.Close();
            main.Opacity = owner.Opacity = 1;
            owner.IsEnabled = true;
            active = null;
            if (!background && owner.IsVisible) owner.Activate();
        }
        if (warning != null && !background && owner.IsVisible) MessageBox.Show(owner, warning, "전체 미리보기");
    }

    private static void Draw(Canvas canvas, PreviewMarker[] markers, int diameter)
    {
        double radius = diameter / 2d;
        var blue = new SolidColorBrush(Color.FromRgb(27, 99, 229));
        foreach (var m in markers)
        {
            if (m.X == m.LabelX && m.Y == m.LabelY) continue;
            canvas.Children.Add(new Line { X1 = m.X, Y1 = m.Y, X2 = m.LabelX, Y2 = m.LabelY,
                Stroke = Brushes.White, StrokeThickness = diameter / 14d });
            var dot = new Ellipse { Width = radius / 2, Height = radius / 2, Fill = blue, Stroke = Brushes.White };
            Canvas.SetLeft(dot, m.X - radius / 4);
            Canvas.SetTop(dot, m.Y - radius / 4);
            canvas.Children.Add(dot);
        }
        foreach (var m in markers)
        {
            var badge = new Border
            {
                Width = diameter, Height = diameter, CornerRadius = new CornerRadius(radius),
                Background = blue, BorderBrush = Brushes.White, BorderThickness = new Thickness(diameter / 16d),
                Padding = new Thickness(diameter / 7d),
                Child = new Viewbox { StretchDirection = StretchDirection.DownOnly, Child = new TextBlock
                {
                    Text = m.Number.ToString(), FontSize = radius, FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center
                } }
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(((Viewbox)badge.Child).Child, $"Marker{m.Number}");
            Canvas.SetLeft(badge, m.LabelX - radius);
            Canvas.SetTop(badge, m.LabelY - radius);
            canvas.Children.Add(badge);
        }
    }
}
