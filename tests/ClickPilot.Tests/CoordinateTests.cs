using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Tests;

public sealed class CoordinateTests
{
    private sealed class Mouse : IMouseInput
    {
        public readonly List<(int, int)> Positions = [];
        public readonly List<(int, int)> Clicks = [];
        public bool Locked;
        public void Move(int x, int y)
        {
            Assert.False(Locked);
            Positions.Add((x, y));
        }
        public void Click(int button, int clicks) => Clicks.Add((button, clicks));
        public void LockCursor() => Locked = true;
        public void Release() => Locked = false;
    }

    [Theory]
    [InlineData(520, 85, -1220, 477)]
    [InlineData(780, 128, -1350, 456)]
    [InlineData(1040, 170, -1480, 435)]
    public void CentersActualPixelsOnNegativeMonitor(int width, int height, int x, int y)
    {
        Assert.Equal((x, y), new WorkArea(-1920, 0, 0, 1040).Center(width, height));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TargetsFollowModeAndOverrides(int mode)
    {
        var mouse = new Mouse();
        var preset = new ClickPreset
        {
            Points = [new(-100, 10, 1, 2, 15), new(80, 100)], Count = 3,
            IntervalMilliseconds = 5, PositionMode = mode, LockCursor = true
        };
        var engine = new ClickEngine(mouse, preset, 0);
        await engine.RunAsync().WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(new[] { (-100, 10), mode == 1 ? (-100, 10) : (80, 100), (-100, 10) }, mouse.Positions);
        Assert.Equal(new[] { (1, 3), mode == 1 ? (1, 3) : (0, 1), (1, 3) }, mouse.Clicks);
        Assert.False(mouse.Locked);
        Assert.True(engine.Progress.Elapsed.TotalMilliseconds >= 20);
    }

    [Fact]
    public void EditingPreservesSnapshotAndPreviewNeverClicks()
    {
        var mouse = new Mouse();
        var model = new MainViewModel();
        var editor = new PointEditor(model, mouse) { X = "-22", Y = "5", Delay = "35" };
        editor.Edit.Execute("preview");
        Assert.Equal((-22, 5), Assert.Single(mouse.Positions));
        Assert.Empty(mouse.Clicks);
        editor.Edit.Execute("add");
        var snapshot = model.Capture(new());
        Assert.Equal(2, snapshot.PositionMode);
        editor.X = "9";
        editor.Edit.Execute("add");
        editor.Edit.Execute("up");
        Assert.Equal(9, model.Points[0].X);
        editor.X = "10";
        editor.Edit.Execute("replace");
        Assert.Equal(10, model.Points[0].X);
        editor.Delay = "0";
        editor.Edit.Execute("replace");
        Assert.NotNull(editor.Error);
        Assert.Equal(35, model.Points[0].DelayMs);
        editor.Edit.Execute("delete");
        editor.Edit.Execute("clear");
        Assert.Empty(model.Points);
        Assert.Equal(-22, Assert.Single(snapshot.Points).X);
    }

    [Fact]
    public void InvalidTargetsRejected()
    {
        Assert.False(new ClickPreset { Points = [new(0, 0, 3)] }.IsValid());
        Assert.False(new ClickPreset { Points = [new(0, 0, null, -1)] }.IsValid());
        Assert.False(new ClickPreset { Points = [new(0, 0, DelayMs: 0)] }.IsValid());
        Assert.False(new ClickPreset { Points = [null!] }.IsValid());
    }
}
