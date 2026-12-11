namespace GoldenSprings.World;

/// <summary>A place in Golden Springs that Becky can learn about. Distances are walking time from the creek, until walking exists.</summary>
public sealed record Place(string Id, string Name, string Description, int WalkSeconds)
{
    public const string Creek = "creek";
    public const string BoardingHouse = "boarding-house";
    public const string Assayer = "assayer";
    public const string GeneralStore = "general-store";
    public const string Sawmill = "sawmill";
    public const string GoldenGoose = "golden-goose";

    public static readonly Place[] All =
    {
        new(Creek, "Creek", "Golden Springs creek, where you pan for gold. You are here.", 0),
        new(BoardingHouse, "Boarding house", "Widow Bell's boarding house, where you can eat a plain meal.", 120),
        new(Assayer, "Assayer's office", "Where Ezra Penny weighs your gold and pays you for it.", 150),
        new(GeneralStore, "General store", "Where Hattie Mercer sells tools, food and supplies.", 180),
        new(Sawmill, "Sawmill", "Tom Ashby's sawmill, where you sell the logs you cut and learn more about timber.", 240),
        new(GoldenGoose, "Golden Goose", "Henrietta Pike's eating house, where you can buy a meal and hear the town gossip.", 200),
    };

    public static Place Get(string id) => All.First(p => p.Id == id);

    public string SpokenDistance => WalkSeconds == 0
        ? "right here"
        : WalkSeconds < 60 ? "less than a minute away" : $"about {Math.Max(1, (WalkSeconds + 30) / 60)} minutes away";
}
