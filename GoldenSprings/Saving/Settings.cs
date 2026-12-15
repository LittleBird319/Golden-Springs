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

public enum ScoopFeedback
{
    SoundAndSpeech,
    SoundOnly,
    SpeechOnly,
}

/// <summary>Player settings, kept in the user's AppData folder so they survive updates.</summary>
public sealed class Settings
{
    /// <summary>Set once the plain-text saves from before 0.21.0 have been locked.</summary>
    public bool SavesSealed { get; set; }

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

    /// <summary>Look for a new version when the game starts, and say so if there is one. Off by default; the player still chooses when to install.</summary>
    public bool AutoCheckUpdates { get; set; } = false;

    /// <summary>After eating or drinking, say everything the H key says. On by default.</summary>
    public bool ConditionAfterFood { get; set; } = true;

    /// <summary>Speak about eating and drinking, for people and animals. Off leaves just the sounds. On by default.</summary>
    public bool FoodWords { get; set; } = true;

    /// <summary>After selling gold, gather any gold left at the creek straight away. Off by default.</summary>
    public bool AutoGatherGold { get; set; } = false;

    /// <summary>Give her partner a dime after a rich cleanup without asking.</summary>
    public bool AutoShare { get; set; } = false;

    /// <summary>Whether a partner may skim gold at cleanup. On by default.</summary>
    public bool Skimming { get; set; } = true;

    /// <summary>How hard the weather is (see World/Weather.cs).</summary>
    public World.Weather.Level Weather { get; set; } = World.Weather.Level.TrueToLife;

    /// <summary>Place each find (nugget, flake, sand) to the left, centre or right. On by default.</summary>
    public bool SoundPanning { get; set; } = true;

    /// <summary>Speak how-to hints (how to pan, what keys do). They also fade out by themselves as she gains experience.</summary>
    public bool HintsOn { get; set; } = true;

    /// <summary>Play the recorded voices of Dusty and Tom. When off, their words are spoken by the screen reader or the Windows voice instead.</summary>
    public bool CharacterVoices { get; set; } = true;

    /// <summary>Minutes between small ambient messages about the town (a heron, a mule). 0 is off, which is the default. 5, 10, 15 and 20 are the choices.</summary>
    public int AmbientMinutes { get; set; } = 0;

    /// <summary>False: speech waits until a sound has finished. True: speech and sound play at the same time.</summary>
    public bool SpeechWithSounds { get; set; } = false;

    /// <summary>False: the sounds of one event play one after another. True: they play layered, all at once.</summary>
    public bool LayerSounds { get; set; } = false;

    /// <summary>Read the morning report every morning. When off, the game tells you to press Shift+R to hear it. On by default.</summary>
    public bool MorningReport { get; set; } = true;

    /// <summary>Says where she stands along the street as she walks, and in the map. Off unless she wants it.</summary>
    public bool Coordinates { get; set; }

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
