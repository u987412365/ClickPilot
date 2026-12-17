using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Tests;

public class PreviewTests
{
    [Theory]
    [InlineData(32)]
    [InlineData(40)]
    [InlineData(48)]
    [InlineData(64)]
    public void NegativeMonitorKeepsGlobalOrderAndSeparatesOverlaps(int diameter)
    {
        ClickPoint[] points = [new(-1, 0), new(0, 100), new(-1, 0), new(-1919, 1079), new(-2, 1)];
        var rows = PreviewLayout.Arrange(points, new(-1920, 0, 0, 1080), diameter).ToArray();
        Assert.Equal(new[] { 1, 3, 4, 5 }, rows.Select(m => m.Number));
        Assert.Equal((1919, 0), (rows[0].X, rows[0].Y));
        foreach (var row in rows)
        {
            Assert.InRange(row.LabelX, diameter / 2, 1920 - diameter / 2);
            Assert.InRange(row.LabelY, diameter / 2, 1080 - diameter / 2);
            Assert.DoesNotContain(rows, m => m.Number != row.Number &&
                Math.Abs(row.LabelX - m.LabelX) < diameter && Math.Abs(row.LabelY - m.LabelY) < diameter);
        }
    }

    [Fact]
    public void LegacyClickMethodsDoNotAffectRateOrPersistInNewCopies()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var file = Path.Combine(dir.FullName, "presets.json");
            File.WriteAllText(file, """
                {"version":2,"presets":[{"method":2,"mouseButton":1,"intervalMilliseconds":500,"positionMode":2,
                "points":[{"x":10,"y":11,"method":1,"delayMs":500,"button":2}]}]}
                """);
            var store = new UserDataStore(dir.FullName);
            var (settings, preset) = store.Load();
            Assert.Equal(1, preset.MouseButton);
            Assert.Equal(new ClickPoint(10, 11, 2, 500), Assert.Single(preset.Points));
            var vm = new MainViewModel();
            vm.Initialize(settings, store.Catalog);
            Assert.Equal($"{2d:F2} CPS", vm.Rate);
            vm.ChangePreset("copy", "복사");
            Assert.True(store.SaveAll(settings, vm.CaptureCatalog()));
            Assert.DoesNotContain("method", File.ReadAllText(file));
        }
        finally { dir.Delete(true); }
    }
}
