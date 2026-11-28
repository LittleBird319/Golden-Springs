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
            var path = Path.Combine(Folder, FileNameFor(character.Name) + ".json");
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(save, Options));
            File.Move(temp, path, overwrite: true); // a crash mid-save never damages the old save
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// <summary>All readable saves, most recent first. Damaged files are skipped.</summary>
    public static List<Entry> List()
    {
        var result = new List<Entry>();
        if (!Directory.Exists(Folder)) return result;
        foreach (var path in Directory.GetFiles(Folder, "*.json"))
        {
            try
            {
                var save = JsonSerializer.Deserialize<SaveGame>(File.ReadAllText(path), Options);
                if (save != null) result.Add(new Entry(path, save));
            }
            catch (Exception) { /* skip files that aren't ours or are damaged */ }
        }
        return result.OrderByDescending(e => e.Save.SavedAt).ToList();
    }

    /// <summary>Deletes a character's save file. Returns null on success, or a plain-words reason on failure.</summary>
    public static string? Delete(string path)
    {
        try
        {
            File.Delete(path);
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
