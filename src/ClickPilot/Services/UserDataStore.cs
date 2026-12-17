using System.IO;
using ClickPilot.Models;

namespace ClickPilot.Services;

internal sealed class UserDataStore(string directory)
{
    private readonly JsonStore<AppSettings> settings = new(directory, "settings", x => x.IsValid());
    private readonly JsonStore<PresetFile> presets = new(directory, "presets", x => x.IsValid());
    private PresetFile file = new();

    public static UserDataStore Open() => new(Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ??
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClickPilot"));

    public bool Blocked => settings.Blocked || presets.Blocked;
    public bool Recovered => settings.Recovered || presets.Recovered;

    public (AppSettings Settings, ClickPreset Preset) Load()
    {
        var options = settings.Load();
        file = presets.Load();
        return (options, file.Presets[0]);
    }

    public bool Save(AppSettings options, ClickPreset preset)
    {
        if (file.Presets[0] != preset) file = file with { Presets = [preset] };
        // 각 파일을 독립적으로 저장해 한쪽의 복구 실패가 다른 쪽을 막지 않게 한다.
        return settings.Save(options) & presets.Save(file);
    }
}
