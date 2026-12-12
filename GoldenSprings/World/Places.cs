namespace GoldenSprings.World;

/// <summary>A place in Golden Springs that Becky can learn about. Where each one stands is in Street.cs.</summary>
public sealed record Place(string Id, string Name, string Description, int WalkSeconds)
{
    public const string Creek = "creek";
    public const string BoardingHouse = "boarding-house";
    public const string Assayer = "assayer";
    public const string GeneralStore = "general-store";
    public const string Sawmill = "sawmill";
    public const string GoldenGoose = "golden-goose";
    public const string RockFace = "rock-face";
    public const string Woodlot = "woodlot";
    public const string Cabin = "cabin";

    public static readonly Place[] All =
    {
        new(Creek, "Creek", "Golden Springs creek, where you pan for gold. You are here.", 0),
        new(BoardingHouse, "Boarding house", "Widow Bell's boarding house, where you can eat a plain meal.", 120),
        new(Assayer, "Assayer's office", "Where Ezra Penny weighs your gold and pays you for it.", 150),
        new(GeneralStore, "General store", "Where Hattie Mercer sells tools, food and supplies.", 180),
        new(Sawmill, "Sawmill", "Tom Ashby's sawmill, where you sell the logs you cut and learn more about timber.", 240),
        new(GoldenGoose, "Golden Goose", "Henrietta Pike's eating house, where you can buy a meal and hear the town gossip.", 200),
        new(RockFace, "Rock face", "The rock above the creek, where you work with a pick.", 30),
        new(Woodlot, "Woodlot", "Where you chop trees.", 220),
        new(Cabin, "Cabin site", "Your own ground, where your cabin stands or will stand.", 210),
    };

    public static Place Get(string id) => All.First(p => p.Id == id);
}
