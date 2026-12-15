namespace GoldenSprings.World;

/// <summary>
/// Main Street as a grid, one step to a yard. x runs from the creek (0) east to the sawmill; y runs from the south side
/// (-2) to the north side (2). Doors sit just off the street: she stands at the edge, faces one, and presses Enter.
/// </summary>
public static class Street
{
    public const int West = 0, East = 56, South = -2, North = 2;

    /// <summary>Something to walk up to: stand on (X, Y), face Facing, press Enter.</summary>
    public sealed record Spot(string PlaceId, string Name, int X, int Y, string Facing, string Water = "");

    /// <summary>How far the creek bank runs: south to the gravel bar, north to the bend, and on to her claim.</summary>
    public const int BankSouth = -10, BankNorth = 10, ClaimNorth = 18, ClaimY = 16;

    public static readonly Spot[] Spots =
    {
        new(Place.Creek, "the creek shallows", West, 0, "west", "Shallows"),
        new(Place.Creek, "the bend", West, 8, "west", "Bend"),
        new(Place.Creek, "the gravel bar", West, -8, "west", "Rocky gravel bar"),
        new(Place.Creek, "your claim", West, ClaimY, "west", "Your claim"),
        new(Place.RockFace, "the rock face", 4, North, "north"),
        new(Place.BoardingHouse, "the boarding house", 20, North, "north"),
        new(Place.Assayer, "the assayer's office", 26, South, "south"),
        new(Place.GeneralStore, "the general store", 32, North, "north"),
        new(Place.GoldenGoose, "the Golden Goose", 38, South, "south"),
        new(Place.Cabin, "your cabin site", 46, North, "north"),
        new(Place.Woodlot, "the woodlot", 52, South, "south"),
        new(Place.Sawmill, "the sawmill", East, 0, "east"),
    };

    /// <summary>Places heard from the street: their sound, and how many steps away it can still be heard.</summary>
    private static readonly (string PlaceId, string Sound, int Range)[] Heard =
    {
        (Place.Creek, "creek", 16),
        (Place.RockFace, "rockface", 10),
        (Place.GoldenGoose, "goose", 7),
        (Place.Cabin, "cabin", 8),
        (Place.Woodlot, "woodlot", 10),
        (Place.Sawmill, "sawmill", 10),
    };

    /// <summary>
    /// What she hears from here: the loudest place other than the creek, with 1 when she is there down to 0 when out
    /// of earshot, and the creek on its own, so the creek never cuts out when another place is nearer.
    /// </summary>
    public static (string? Sound, float Nearness, float Creek) Audible(int x, int y)
    {
        float creek = Math.Max(0f, 1f - (x - West) / (float)Heard.First(h => h.PlaceId == Place.Creek).Range);
        var best = Heard.Where(h => h.PlaceId != Place.Creek)// The creek is just as loud all along its bank.
            .Select(h => (h.Sound, Nearness: 1f - (h.PlaceId == Place.Creek ? x - West : StepsTo(x, y, At(h.PlaceId))) / (float)h.Range))
            .OrderByDescending(h => h.Nearness).First();
        return best.Nearness > 0 ? (best.Sound, best.Nearness, creek) : (null, 0f, creek);
    }

    /// <summary>Where she stands, as a short number: steps east of the creek, and which side of the street if not the middle.</summary>
    public static string Coordinate(int x, int y)
    {
        if (y > North || y < South) return $"creek bank, {Math.Abs(y)} {(y > 0 ? "north" : "south")}";
        return y == 0 ? $"{x}" : $"{x}, {Math.Abs(y)} {(y > 0 ? "north" : "south")}";
    }

    public static Spot At(string placeId) => Spots.First(s => s.PlaceId == placeId);

    /// <summary>Steps from where she stands to a place: along the street, then across to the door.</summary>
    public static int StepsTo(int x, int y, Spot s) => Math.Abs(s.X - x) + (s.Facing is "north" or "south" || s.Water.Length > 0 ? Math.Abs(s.Y - y) : 0);

    public static string NameFor(Characters.Character c, Spot s) => s.PlaceId == Place.Cabin && c.HasCabin ? "your cabin" : s.Name;

    public static readonly string[] Directions = { "north", "east", "south", "west" };

    public static string Turn(string facing, int quarter) =>
        Directions[(Array.IndexOf(Directions, facing) + quarter + 4) % 4];

    public static (int X, int Y) Delta(string facing) => facing switch
    {
        "north" => (0, 1),
        "east" => (1, 0),
        "south" => (0, -1),
        _ => (-1, 0),
    };

    public static bool Inside(int x, int y, Characters.Character? c = null) =>
        x >= West && x <= East && y >= South && y <= North
        || x == West && y >= BankSouth && y <= (HasClaim(c) ? ClaimNorth : BankNorth);

    private static bool HasClaim(Characters.Character? c) => c != null && Gear.Has(c, Gear.Claim);

    /// <summary>The places she can find: her claim is only there once she has one.</summary>
    public static IEnumerable<Spot> Seen(Characters.Character? c) => Spots.Where(s => s.Water != "Your claim" || HasClaim(c));

    /// <summary>The door (or creek) she is standing at and facing, if any. The ends of the street are as wide as the street.</summary>
    public static Spot? Here(int x, int y, string facing, Characters.Character? c = null) => Seen(c).FirstOrDefault(s =>
        s.Facing == facing && s.X == x && (facing is "east" or "west" ? Math.Abs(s.Y - y) <= North : s.Y == y));

    /// <summary>What lines up with her: a door to the left or right as she walks the street, or ahead or behind across it.</summary>
    public static string Lined(int x, int y, string facing, Characters.Character? c = null)
    {
        var parts = new List<string>();
        foreach (var s in Seen(c).Where(s => s.X == x && (s.Facing is "north" or "south" || (s.Water.Length > 0 && s.Y == y))))
        {
            var side = s.Facing == facing ? "ahead" : s.Facing == Turn(facing, 2) ? "behind you"
                : s.Facing == Turn(facing, -1) ? "on your left" : "on your right";
            int steps = Math.Abs(s.Y - y);
            var called = c == null ? s.Name : NameFor(c, s);
            var name = char.ToUpperInvariant(called[0]) + called[1..];
            parts.Add(steps == 0 ? $"{name} is right {(side == "ahead" ? "in front of you" : side)}." : $"{name} {side}, {Say.Count(steps, "step")}.");
        }
        return string.Join(" ", parts);
    }

    /// <summary>The Space key: the nearest thing to the west and to the east.</summary>
    public static string Around(int x, int y, Characters.Character? c = null)
    {
        var parts = new List<string>();
        var here = Spots.FirstOrDefault(s => s.X == x && s.Facing is "north" or "south");
        if (x == West)
        {
            // Along the bank: what lies north and south of her.
            var bank = Seen(c).Where(s => s.Water.Length > 0).ToList();
            var at = bank.FirstOrDefault(s => Math.Abs(s.Y - y) <= North);
            if (at != null) parts.Add($"The water at {(c == null ? at.Name : NameFor(c, at))} is to the west.");
            var up = bank.Where(s => s.Y > y && s != at).OrderBy(s => s.Y).FirstOrDefault();
            var down = bank.Where(s => s.Y < y && s != at).OrderByDescending(s => s.Y).FirstOrDefault();
            if (up != null) parts.Add($"North: {up.Name}, {Say.Count(up.Y - y, "step")}.");
            if (down != null) parts.Add($"South: {down.Name}, {Say.Count(y - down.Y, "step")}.");
        }
        if (here != null) parts.Add(Lined(x, y, here.Facing, c).Replace("ahead", "to the " + here.Facing).Replace("in front of you", "to the " + here.Facing));
        var west = Spots.Where(s => s.X < x).OrderByDescending(s => s.X).FirstOrDefault();
        // Up or down the bank, town is not a straight walk east.
        var east = Spots.Where(s => s.X > x && y >= South && y <= North).OrderBy(s => s.X).FirstOrDefault();
        if (west != null) parts.Add($"West: {(c == null ? west.Name : NameFor(c, west))}, {Say.Count(x - west.X, "step")}.");
        if (east != null) parts.Add($"East: {(c == null ? east.Name : NameFor(c, east))}, {Say.Count(east.X - x, "step")}.");
        return string.Join(" ", parts);
    }
}
