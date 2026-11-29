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

public enum UpdateChecking
{
    /// <summary>Only when the player chooses Check for updates.</summary>
    Off,
    /// <summary>Look when the game starts, say a new version is out, and ask whether to install it.</summary>
    TellAndAsk,
    /// <summary>Look when the game starts and install a new version at once.</summary>
    Automatic,
}

public enum ScoopFeedback
{
    SoundAndSpeech,
    SoundOnly,
    SpeechOnly,
}

/// <summary>Player settings, kept in the user's AppData folder so they survive updates.</summary>
public sealed class Settings
{
    /// <summary>Speak each letter as the player types a name.</summary>
    public bool KeyboardEcho { get; set; } = true;

    /// <summary>Volume of sound effects, 0 to 100.</summary>
    public int EffectsVolume { get; set; } = 80;

    /// <summary>Volume of background music, 0 to 100. Lower than effects so it never competes with speech.</summary>
    public int MusicVolume { get; set; } = 40;

    /// <summary>Volume of looping background sounds such as the creek, 0 to 100.</summary>
    public int AmbienceVolume { get; set; } = 50;

    /// <summary>Sound effects on or off (F5).</summary>
    public bool SoundsOn { get; set; } = true;

    /// <summary>Looping background sounds on or off (F6).</summary>
    public bool AmbienceOn { get; set; } = true;

    /// <summary>Music on or off (F7).</summary>
    public bool MusicOn { get; set; } = true;

    /// <summary>Whether the game looks for a new version when it starts, and what it does about one. Off by default.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public UpdateChecking UpdateChecking { get; set; } = UpdateChecking.Off;

    /// <summary>After selling gold, gather any gold left at the creek straight away. Off by default.</summary>
    public bool AutoGatherGold { get; set; } = false;

    /// <summary>Place each find (nugget, flake, sand) to the left, centre or right. On by default.</summary>
    public bool SoundPanning { get; set; } = true;

    /// <summary>Speak how-to hints (how to pan, what keys do). They also fade out by themselves as she gains experience.</summary>
    public bool HintsOn { get; set; } = true;

    /// <summary>What the T test scoop gives: a sound, speech, or both.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ScoopFeedback ScoopFeedback { get; set; } = ScoopFeedback.SoundAndSpeech;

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
