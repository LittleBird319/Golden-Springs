using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoldenSprings.Saving;

public enum SpeechOutput
{
    /// <summary>Use a running screen reader, or the Windows voice if there isn't one.</summary>
    Automatic,
    ScreenReader,
    WindowsVoice,
}

/// <summary>Player settings, kept in the user's AppData folder so they survive updates.</summary>
public sealed class Settings
{
    /// <summary>Speak each letter as the player types a name.</summary>
    public bool KeyboardEcho { get; set; } = true;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public SpeechOutput SpeechOutput { get; set; } = SpeechOutput.Automatic;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Golden Springs", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (Exception) { /* a damaged settings file just means defaults */ }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception) { /* settings are a convenience; never stop the game over them */ }
    }
}
