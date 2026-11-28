using GoldenSprings.Characters;

namespace GoldenSprings.Saving;

/// <summary>Everything stored in one save file. More fields are added as the game grows.</summary>
public sealed class SaveGame
{
    /// <summary>Bumped when the file layout changes, so older saves can be converted.</summary>
    public int FormatVersion { get; set; } = 1;
    public string GameVersion { get; set; } = "";
    public DateTime SavedAt { get; set; }
    public Character Character { get; set; } = new();
}
