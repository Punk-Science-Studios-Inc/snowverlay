using System.Text.Json;

namespace Snowverlay.Core;

public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public const int MaxLength = 4096;

    public string Path { get; } = path;

    public SnowSettings Load()
    {
        if (!File.Exists(Path))
            return new SnowSettings();
        if (new FileInfo(Path).Length > MaxLength)
            throw new InvalidDataException("The settings file exceeds 4 KiB.");
        return Parse(File.ReadAllText(Path));
    }

    public static SnowSettings Parse(string text)
    {
        if (text.Length > MaxLength)
            throw new InvalidDataException("The settings file exceeds 4 KiB.");
        var settings = JsonSerializer.Deserialize<SnowSettings>(text, JsonOptions)
            ?? throw new InvalidDataException("The settings file is empty.");
        settings.Validate();
        return settings;
    }

    public void Save(SnowSettings settings)
    {
        settings.Validate();
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
        var temporary = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions) + "\n");
            File.Move(temporary, Path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
