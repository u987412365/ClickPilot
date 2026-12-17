using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Tests;

public sealed class PresetTests
{
    [Fact]
    public void MissingCoordinatesShowConfiguredRecordingKey()
    {
        var vm = new MainViewModel { PositionIndex = 2, RecordKey = 8 };
        Assert.Contains("F8", vm.Status);
        vm.ReplacePoints([new(10, 20)]);
        Assert.DoesNotContain("F8", vm.Status);
    }

    [Fact]
    public void PointColumnsDistinguishDefaultsFromOverrides()
    {
        var point = new ClickPoint(-40, 15);
        Assert.Equal(("기본", "기본", "기본 간격"), (point.ButtonLabel, point.MethodLabel, point.DelayLabel));
        point = point with { Button = 2, Method = 1, DelayMs = 1500 };
        Assert.Equal(("가운데", "더블", "1500"), (point.ButtonLabel, point.MethodLabel, point.DelayLabel));
    }

    [Fact]
    public void CopyKeepsIndependentCoordinatesAndInterval()
    {
        var vm = new MainViewModel();
        vm.ReplacePoints([new(-100, 220, 1, 1, 700)]);
        vm.Seconds.Text = "9";
        vm.ChangePreset("copy", "두 번째");
        var snapshot = vm.CaptureCatalog();
        Assert.NotSame(snapshot.Presets[0].Points, vm.Points);
        Assert.Equal(snapshot.Presets[0].Points, vm.Points);
        vm.ReplacePoints([new(1, 2)]);
        vm.Seconds.Text = "2";
        vm.ChangePreset("select", index: 0);
        Assert.Equal(-100, Assert.Single(vm.Points).X);
        Assert.Equal(9, vm.Seconds.Value);
        vm.ChangePreset("new", "비어 있음");
        Assert.Empty(vm.Points);
        Assert.Equal(1, vm.Seconds.Value);
    }

    [Fact]
    public void RenameMoveSortAndDeleteKeepIdentity()
    {
        var vm = new MainViewModel();
        vm.ChangePreset("rename", "B");
        vm.ChangePreset("new", "A");
        string id = vm.Active.Id;
        vm.ChangePreset("up");
        Assert.Equal(0, vm.PresetIndex);
        vm.ChangePreset("down");
        Assert.Equal(1, vm.PresetIndex);
        vm.ChangePreset("sort");
        Assert.Equal(new[] { "A", "B" }, vm.PresetNames);
        Assert.Equal(id, vm.Active.Id);
        Assert.Throws<InvalidOperationException>(() => vm.ChangePreset("rename", " b "));
        Assert.Throws<InvalidOperationException>(() => vm.ChangePreset("new", " "));
        vm.ChangePreset("delete");
        Assert.Equal("B", vm.Active.Name);
        Assert.Throws<InvalidOperationException>(() => vm.ChangePreset("delete"));
    }

    [Fact]
    public void RestoresActivePresetAndUpdatePreferenceFromLegacyData()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "presets.json"), """{"version":1,"presets":[{"count":52}]}""");
            var store = new UserDataStore(dir.FullName);
            var (settings, _) = store.Load();
            var vm = new MainViewModel();
            vm.Initialize(settings, store.Catalog);
            Assert.True(vm.CheckUpdates);
            vm.CheckUpdates = false;
            vm.ChangePreset("new", "게임");
            vm.Count.Text = "88";
            Assert.True(store.SaveAll(vm.CaptureSettings(settings), vm.CaptureCatalog()));
            Assert.Contains("\"version\": 2", File.ReadAllText(Path.Combine(dir.FullName, "presets.json")));
            var reopened = new UserDataStore(dir.FullName);
            var (options, selected) = reopened.Load();
            Assert.False(options.CheckUpdates);
            Assert.Equal("게임", selected.Name);
            Assert.Equal(88, selected.Count);
            Assert.Equal(52, reopened.Catalog.Presets[0].Count);
            Assert.True(reopened.Catalog.IsValid());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void InvalidCatalogAndRecordingChangesAreRefused()
    {
        Assert.False(new PresetFile { Presets = [] }.IsValid());
        Assert.False(new PresetFile { Presets = [new(), new() { Name = "다른 이름" }] }.IsValid());
        var vm = new MainViewModel();
        vm.SetRecording(true);
        Assert.Throws<InvalidOperationException>(() => vm.ChangePreset("new", "A"));
    }
}
