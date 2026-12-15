using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>What Hattie Mercer sells at the general store. Prices are explained in docs/PRICES-1848.md.</summary>
public static class Gear
{
    public sealed record Item(string Id, string Name, int Cents, string Description, double WeightLb);

    public const string TinPan = "tin-pan";
    public const string Shovel = "shovel";
    public const string Boots = "boots";
    public const string Poke = "roomy-poke";
    public const string Claim = "claim";
    public const string Satchel = "buckskin-satchel";

    /// <summary>The panning level at which Hattie sets the satchel out, and what it holds on top of her pokes.</summary>
    public const int SatchelLevel = 6, SatchelGrains = 500;
    public const string Pick = "miners-pick";
    public const string Axe = "felling-axe";

    public const string CabinNails = "cabin-nails";
    public const string RockerBox = "rocker-box";
    public const string BedNails = "bed-nails";
    public const string ChestNails = "chest-nails";

    public const string DiaperCloth = "diaper-cloth";
    public const string DiaperPins = "diaper-pins";
    public const string WashTub = "wash-tub";
    public const string Soap = "soap";
    public const string SewingKit = "sewing-kit";
    public const string Cloth = "sewing-cloth";
    public const string Flannel = "flannel";
    public const string Thread = "thread";
    public const string Needles = "needles";
    public const string Hoe = "garden-hoe";
    public const string Seeds = "garden-seeds";
    public const string StableNails = "stable-nails";
    public const string Saddlebags = "saddlebags";
    public const string Oats = "oats";
    public const string CoffeePot = "coffee-pot";
    public const string CoffeeBeans = "coffee-beans";

    /// <summary>Only offered to a woman who is expecting or has a baby.</summary>
    public static readonly string[] ForBaby = { DiaperCloth, DiaperPins, WashTub, Soap };

    public const double ProvisionWeightLb = 1;
    public const int ProvisionCents = 8;
    public const int ProvisionRelief = 30;
    public const int MaxProvisions = 4;
    public const int ClaimCents = 1500;

    public static readonly Item[] ForSale =
    {
        new(TinPan, "Tin gold pan", 20, "A pan of your own. It improves your chance of finding gold in every pan.", 1.5),
        new(Shovel, "Short digging shovel", 150, "Used together with your pan: press Shift+E on the street to take it in hand. You dig the gravel and wash it, so every find is two grains bigger, but each pan tires you more.", 5),
        new(Boots, "Stout dry boots", 250, "Keep your feet dry and your legs steady, so you can make one more pan each session.", 3),
        new(Poke, "Roomier poke", 50, "A second pouch sewn onto your belt. You carry both pokes, and it holds two hundred grains, so together they hold three hundred.", 0.1),
        new(Satchel, "Buckskin satchel", 200, "A stout bag on a shoulder strap. It holds five hundred grains of gold, on top of what your pokes hold.", 1),
        new(Axe, "Felling axe", 200, "A sharp, well-balanced axe for chopping wood. Press Shift+E on the street to take it in hand. Dusty can show you how to swing it, and Tom Ashby at the sawmill buys the logs.", 5),
        new(Pick, "Miner's pick", 400, "A heavy iron pick for working the rock face above the creek. Press Shift+E on the street to take it in hand. You need panning level 5 and Strength 8 to swing it well.", 5),
        new(RockerBox, "Rocker box", 300, "A wooden box on rockers that washes far more gravel than a pan. It stays at the creek. You can work it alone, or faster with a hired partner.", 0),
        new(CabinNails, "Sack of cabin nails", 300, "Enough nails to raise one cabin. Carry them to your cabin site.", 8),
        new(BedNails, "Paper of bed nails", 20, "Enough nails to build one bed in your cabin.", 1),
        new(DiaperCloth, "Cloth for a dozen diapers", 120, "Plain cotton, to cut and hem into squares for the baby.", 2),
        new(DiaperPins, "Paper of straight pins", 10, "For fastening diapers.", 0.1),
        new(WashTub, "Wooden wash tub", 75, "For washing diapers and bathing the baby.", 6),
        new(Soap, "Cake of soap", 6, "Good for five washes or baths.", 0.5),
        new(SewingKit, "Needle, thread and thimble", 15, "For mending and sewing, at your cabin or boarding house.", 0.2),
        new(Cloth, "Bolt of cloth for sewing", 40, "Ten yards of plain cotton and linen for the shirts, kerchiefs and goods you sew for pay. Each piece uses some.", 2),
        new(Flannel, "Flannel for a baby's gown", 30, "Soft cotton flannel, enough for one little gown. You sew it at your cabin or the boarding house.", 0.5),
        new(Thread, "Spool of cotton thread", 6, "Two hundred yards.", 0.1),
        new(Needles, "Paper of needles", 6, "Five needles.", 0.1),
        new(Hoe, "Garden hoe", 50, "For digging a garden beside your cabin.", 3),
        new(Seeds, "Paper of garden seeds", 10, "Enough for one planting.", 0.1),
        new(StableNails, "Sack of stable nails", 40, "Enough nails to put up a stable beside your cabin.", 3),
        new(Saddlebags, "Leather saddlebags", 150, "A pair for your mule to wear. They hold a thousand grains of gold, on top of what you carry.", 0),
        new(Oats, "Sack of oats", 10, "A week of feed for your mule.", 0),
        new(CoffeePot, "Tin coffee pot", 75, "For boiling coffee over your own fire.", 1.5),
        new(CoffeeBeans, "Sack of green coffee beans", 40, "Ten cups' worth. You roast them in a skillet, crush them and boil them.", 0),
        new(ChestNails, "Paper of chest nails", 20, "Enough nails to build one chest for your cabin.", 1),
    };

    public static bool Has(Character c, string id) => c.Items.Contains(id);
}
