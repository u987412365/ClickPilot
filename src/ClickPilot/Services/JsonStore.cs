using System.IO;
using System.Text.Json;
using ClickPilot.Models;

namespace ClickPilot.Services;

internal sealed class JsonStore<T>(string directory, string name, Func<T, bool> validate, int supportedVersion = 1) where T : class, new()
{
    private readonly string path = Path.Combine(directory, name + ".json");
    private readonly string backup = Path.Combine(directory, name + ".backup.json");
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict
    };

    private T? saved;
    public bool Blocked { get; private set; }
    public bool Recovered { get; private set; }

    public T Load()
    {
        try
        {
            if (Read(path) is T current) return saved = current;
            if (Read(backup) is T previous)
            {
                Recovered = true;
                return previous;
            }
            Blocked = File.Exists(path) || File.Exists(backup);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Blocked = true;
        }
        return new();
    }

    private T? Read(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            foreach (var property in root.EnumerateObject())
                if (property.Name.Equals("version", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var version) && version > supportedVersion)
                    throw new NotSupportedException();

            var value = root.Deserialize<T>(Options);
            return value != null && validate(value) ? value : null;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return null;
        }
    }

    public bool Save(T value)
    {
        if (Blocked || !validate(value)) return false;
        if (Equals(saved, value)) return true;

        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, Options);
                stream.Flush(true);
            }
            if (File.Exists(path))
            {
                // 복구 직후에는 손상된 원본으로 정상 백업을 덮지 않는다.
                File.Replace(temp, path, saved == null ? null : backup);
            }
            else File.Move(temp, path);
            saved = value;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
