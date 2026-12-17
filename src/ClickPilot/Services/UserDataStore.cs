using System.IO;
using ClickPilot.Models;

namespace ClickPilot.Services;

internal sealed class UserDataStore(string directory)
{
    private readonly JsonStore<AppSettings> settings = new(directory, "settings", x => x.IsValid());
    private readonly JsonStore<PresetFile> presets = new(directory, "presets", x => x.IsValid(), PresetFile.CurrentVersion);
    public PresetFile Catalog { get; private set; } = new();

    public static UserDataStore Open() => new(Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ??
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClickPilot"));

    public bool Blocked => settings.Blocked || presets.Blocked;
    public bool Recovered => settings.Recovered || presets.Recovered;

    public (AppSettings Settings, ClickPreset Preset) Load()
    {
        var options = settings.Load();
        Catalog = presets.Load() with { Version = PresetFile.CurrentVersion };
        var active = Catalog.Presets.FirstOrDefault(p => p.Id == options.LastPresetId) ?? Catalog.Presets[0];
        return (options with { LastPresetId = active.Id }, active);
    }

    public bool Save(AppSettings options, ClickPreset preset) =>
        SaveAll(options, Catalog.Replace(preset));

    public bool SaveAll(AppSettings options, PresetFile file)
    {
        bool ok = presets.Save(file);
        if (ok) Catalog = file;
        // 한쪽 파일의 복구 실패가 다른 쪽 설정 저장을 막지 않도록 한다.
        return settings.Save(options) && ok;
    }
}
