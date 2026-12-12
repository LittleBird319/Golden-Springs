using System.Text.Json;
using System.Text.Json.Serialization;
using GoldenSprings.Characters;

namespace GoldenSprings.Saving;

/// <summary>Reads and writes save files in Documents\Golden Springs\Saves, one file per character.</summary>
public static class SaveStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Golden Springs", "Saves");

    public record Entry(string Path, SaveGame Save);

    /// <summary>Saves the character. Returns null on success, or a plain-words reason on failure.</summary>
    public static string? Save(Character character)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var save = new SaveGame
            {
                GameVersion = Updater.Describe(Updater.CurrentVersion),
                SavedAt = DateTime.Now,
                Character = character,
            };
            var path = Path.Combine(Folder, FileNameFor(character.Name) + Extension);
            var temp = path + ".tmp";
            File.WriteAllBytes(temp, SaveSeal.Seal(JsonSerializer.Serialize(save, Options)));
            File.Move(temp, path, overwrite: true); // a crash mid-save never damages the old save
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private const string Extension = ".gsv";
    private const string OldBackup = ".before-seal";

    /// <summary>How many save files the last List() refused because they were changed or damaged.</summary>
    public static int Refused { get; private set; }

    /// <summary>
    /// Locks the plain-text saves made before 0.21.0. It runs until it has worked once. Remove it in a later version,
    /// so a hand-written plain file can never be brought in.
    /// </summary>
    public static void SealOldSaves(Settings settings)
    {
        if (settings.SavesSealed) return;
        bool allDone = true;
        try
        {
            if (Directory.Exists(Folder))
                foreach (var path in Directory.GetFiles(Folder, "*.json"))
                {
                    try
                    {
                        var text = File.ReadAllText(path);
                        if (JsonSerializer.Deserialize<SaveGame>(text, Options) == null) continue;
                        var sealedPath = Path.ChangeExtension(path, Extension);
                        if (!File.Exists(sealedPath)) File.WriteAllBytes(sealedPath, SaveSeal.Seal(text));
                        File.Move(path, path + OldBackup, overwrite: true);
                    }
                    catch (JsonException) { /* not one of ours */ }
                    catch (Exception) { allDone = false; }
                }
        }
        catch (Exception) { allDone = false; }
        if (!allDone) return;
        settings.SavesSealed = true;
        settings.Save();
    }

    /// <summary>True if a character who loads is already saved under this name.</summary>
    public static bool Exists(string name) => List().Any(e =>
        string.Equals(Path.GetFileNameWithoutExtension(e.Path), FileNameFor(name), StringComparison.OrdinalIgnoreCase));

    /// <summary>All saves that pass their check, most recent first.</summary>
    public static List<Entry> List()
    {
        var result = new List<Entry>();
        Refused = 0;
        if (!Directory.Exists(Folder)) return result;
        foreach (var path in Directory.GetFiles(Folder, "*" + Extension))
        {
            try
            {
                var save = JsonSerializer.Deserialize<SaveGame>(SaveSeal.Open(File.ReadAllBytes(path)), Options);
                if (save != null) result.Add(new Entry(path, save));
            }
            catch (Exception) { Refused++; }
        }
        return result.OrderByDescending(e => e.Save.SavedAt).ToList();
    }

    /// <summary>Deletes a character's save file. Returns null on success, or a plain-words reason on failure.</summary>
    public static string? Delete(string path)
    {
        try
        {
            File.Delete(path);
            File.Delete(Path.ChangeExtension(path, ".json") + OldBackup); // deleted for good means the old copy too
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static string FileNameFor(string name)
    {
        var clean = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();
        return clean.Length == 0 ? "Character" : clean;
    }
}
