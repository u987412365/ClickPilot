using System.Windows;
using System.Windows.Interop;
using ClickPilot.Interop;

namespace ClickPilot.Views;

public partial class RecordingBadge : Window
{
    private nint handle;

    internal RecordingBadge()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(this).Handle;
            CoordinateRecorder.MakeTransparent(handle);
        };
    }

    internal void Follow(int x, int y) => CoordinateRecorder.Follow(handle, x, y);
}
