namespace GoldenSprings.Characters;

public enum Gender { Female, Male }

public sealed class Stats
{
    public const int Count = 4;
    public static readonly string[] Names = { "Strength", "Endurance", "Wits", "Charm" };

    public HiddenInts Values { get; set; } = new(Count);

    public Stats Clone()
    {
        var copy = new Stats();
        for (int i = 0; i < Count; i++) copy.Values[i] = Values[i];
        return copy;
    }

    public int Total => Values.Sum();
}

/// <summary>Things put down somewhere: item ids, and portions of bread and bacon.</summary>
public class Pile
{
    public List<string> Items { get; set; } = new();
    public int Provisions { get; set; }
}

/// <summary>A chest in her cabin, with the name and paint colour she gave it.</summary>
public sealed class Chest : Pile
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
}

/// <summary>What she remembers about someone she has hired.</summary>
public sealed class WorkerRecord
{
    public int Loyalty { get; set; }
    public int DaysWorked { get; set; }
    public int TalkedDay { get; set; }
    public int FedDay { get; set; }
    public bool MaxLoyaltyHeard { get; set; }
    /// <summary>Times she has proved he skimmed, and whether she let him go for it.</summary>
    public int Caught { get; set; }
    public bool Fired { get; set; }
}

public sealed class Character
{
    public string Name { get; set; } = "Becky Rush";
    public Gender Gender { get; set; } = Gender.Female;
    public int Age { get; set; } = 18;
    public Stats Stats { get; set; } = new();

    /// <summary>The reason the player chose for leaving home (an id from OpeningContent).</summary>
    public string LeftHomeBecause { get; set; } = "";

    private Hidden _moneyCents;

    /// <summary>Money in cents, so there are never rounding surprises.</summary>
    public int MoneyCents { get => _moneyCents.Value; set => _moneyCents.Value = value; }

    /// <summary>True when the character arrived in Golden Springs with a child.</summary>
    public bool HasChild { get; set; }

    /// <summary>Set once the baby she was expecting has arrived.</summary>
    public bool BabyBorn { get; set; }
    public bool BabyIsGirl { get; set; }

    /// <summary>Looking after the baby (World/Baby.cs). Times are game minutes since day 1.</summary>
    public int BabyFedAt { get; set; }
    public int BabyChangedAt { get; set; }
    public int BabyBathDay { get; set; }
    public int DirtyDiapers { get; set; }
    public int SoapWashes { get; set; }
    public bool HasCradle { get; set; }

    // The mule (World/Mule.cs)
    public bool HasStable { get; set; }
    public bool HasMule { get; set; }
    public string MuleName { get; set; } = "";
    public int MuleFedDay { get; set; }
    public int MuleOats { get; set; }
    public int CoffeeCups { get; set; }
    public bool CoffeeMade { get; set; }

    // Courting and marriage (World/Sweetheart.cs)
    public string Sweetheart { get; set; } = "";
    public string PassedBy { get; set; } = "";
    public bool CourtingOff { get; set; }
    public bool Courting { get; set; }
    public int NextMeetDay { get; set; }
    public int SweetMetDay { get; set; }
    public int SweetTalkedDay { get; set; }
    public int SweetTalks { get; set; }
    public int ProposeAfterDay { get; set; }

    /// <summary>The last day she can ask her friend to walk out together, before the friendship fades. Zero when nothing is open.</summary>
    public int WalkOutDeadline { get; set; }
    public int WeddingDay { get; set; }
    public int MarriedDay { get; set; }
    public bool WantsFamily { get; set; }
    public bool FamilyAsked { get; set; }
    public int ExpectingSince { get; set; }
    public int TonicDay { get; set; }

    // Feeding the dog from her own table (World/Jumpers.cs)
    public bool HasScraps { get; set; }
    public int DogFedDay { get; set; }

    // Sewing (World/Sewing.cs)
    public int SewingPoints { get; set; }

    public int GardenPoints { get; set; }

    /// <summary>Hundredths of a basket her gardening boost has earned toward the next extra one.</summary>
    public int GardenExtra { get; set; }
    public int PiecesSewn { get; set; }
    public int ThreadYards { get; set; }
    public int Needles { get; set; }

    /// <summary>Yards of cloth bought for sewing pieces, and pieces of flannel bought for a baby's gown. Both are used up.</summary>
    public int ClothYards { get; set; }

    /// <summary>The last morning report, so Shift+R can read it again whenever she likes.</summary>
    public string MorningReportText { get; set; } = "";
    public int Flannel { get; set; }
    public string BabyName { get; set; } = "";
    public bool BabyNameAsked { get; set; }
    public bool HasBabyClothes { get; set; }

    // Garden (World/Garden.cs)
    public bool GardenDug { get; set; }
    public int SeedPapers { get; set; }
    public int PlantedDay { get; set; }
    public int TimesWatered { get; set; }
    public int WateredDay { get; set; }
    public int BerryDay { get; set; }
    public int BerryPickedDay { get; set; }
    public int Produce { get; set; }
    public bool HadGarden { get; set; }

    // The old claim (World/OldClaim.cs)
    public int ClaimPans { get; set; }
    public bool HasOldClaim { get; set; }
    public string SharePartner { get; set; } = "";
    public bool HasLongTom { get; set; }
    public int ShareGold { get; set; }

    // Claim jumpers, strongbox and dog (World/Jumpers.cs)
    public int ThiefDay { get; set; }
    public int ThiefTook { get; set; }
    public int JumperDay { get; set; }
    public int LastJumperDay { get; set; }
    public int JumpersBeaten { get; set; }
    public bool HasStrongbox { get; set; }
    public int BoxCents { get; set; }
    public int BoxGold { get; set; }
    public bool HasPen { get; set; }
    public int DogDay { get; set; }
    public string DogName { get; set; } = "";
    /// <summary>Set once she has had everything, so using up the soap doesn't undo that goal.</summary>
    public bool HadBabySupplies { get; set; }

    public List<string> Skills { get; set; } = new();

    public List<string> Items { get; set; } = new();

    /// <summary>Which day of her adventure it is, starting at 1.</summary>
    public int Day { get; set; } = 1;

    /// <summary>The compass direction she faces: north, east, south or west.</summary>
    public string Facing { get; set; } = "north";

    /// <summary>Where she stands on Main Street (see World/Street.cs).</summary>
    public int StreetX { get; set; } = 12;
    public int StreetY { get; set; }

    /// <summary>0 morning, 1 midday, 2 afternoon. The clock moves it on.</summary>
    public int DayPart { get; set; }

    /// <summary>Seconds of walking and working since this part of the day began (see Rules.PassASecond).</summary>
    public int DayClock { get; set; }

    private Hidden _hunger;

    /// <summary>0 (comfortable) to 100 (starving).</summary>
    public int Hunger { get => _hunger.Value; set => _hunger.Value = value; }

    private Hidden _thirst;

    /// <summary>0 (comfortable) to 100 (parched).</summary>
    public int Thirst { get => _thirst.Value; set => _thirst.Value = value; }

    private Hidden _goldGrains;

    /// <summary>Gold dust she carries, in troy grains (480 grains to an ounce).</summary>
    public int GoldGrains { get => _goldGrains.Value; set => _goldGrains.Value = value; }

    /// <summary>Ids of the places she has learned about (see World/Places.cs). She starts out knowing only the creek.</summary>
    public List<string> KnownPlaces { get; set; } = new() { "creek" };

    /// <summary>Set once her places have been sorted out, so characters made before places existed know the whole town.</summary>
    public bool PlacesMigrated { get; set; }

    /// <summary>How many times she has talked to Dusty after he has run out of places to tell her about.</summary>
    public int DustyTalks { get; set; }

    public bool Knows(string placeId) => KnownPlaces.Contains(placeId);

    private Hidden _earnedCents;

    /// <summary>Everything she has been paid for gold, in cents. Goals are measured against it.</summary>
    public int EarnedCents { get => _earnedCents.Value; set => _earnedCents.Value = value; }

    /// <summary>How far along her goals she is (see World/Goals.cs).</summary>
    public int GoalStage { get; set; }

    /// <summary>Ids of the one-time lines townspeople have already told her.</summary>
    public List<string> Heard { get; set; } = new();

    /// <summary>How many times she has talked to someone with nothing new to say. Picks the small talk.</summary>
    public int TalkCount { get; set; }

    private Hidden _provisions;

    /// <summary>Bread and bacon she carries, which she can eat anywhere in town.</summary>
    public int Provisions { get => _provisions.Value; set => _provisions.Value = value; }

    private Hidden _leftInCreek;

    /// <summary>Grains of gold she found but could not fit in her poke. They stay at the creek until she gathers them.</summary>
    public int LeftInCreek { get => _leftInCreek.Value; set => _leftInCreek.Value = value; }

    private Hidden _leftInRock;

    /// <summary>Grains of gold she struck but could not fit in her poke. They stay at the rock face until she gathers them.</summary>
    public int LeftInRock { get => _leftInRock.Value; set => _leftInRock.Value = value; }

    private Hidden _pokeNuggets;

    private Hidden _pokeFlakes;

    private Hidden _pokeDust;

    /// <summary>What her pokes hold, by kind. A nugget is 12 grains or more, a flake 3 to 11, and anything smaller is fine dust (counted in grains).</summary>
    public int PokeNuggets { get => _pokeNuggets.Value; set => _pokeNuggets.Value = value; }
    public int PokeFlakes { get => _pokeFlakes.Value; set => _pokeFlakes.Value = value; }
    public int PokeDust { get => _pokeDust.Value; set => _pokeDust.Value = value; }

    /// <summary>Pans in a row that found nothing. A long dry spell is cut short (see Rules.DryLimit).</summary>
    public int DryPans { get; set; }

    /// <summary>The tool in her hands: "pan", "shovel", "axe" or "pick". Choosing work at a place takes up the right tool.</summary>
    public string Equipped { get; set; } = "pan";

    /// <summary>Axe blows still needed to fell the tree she started, or 0 when she has no tree under way. Kept across visits to the woodlot.</summary>
    public int TreeHitsLeft { get; set; }

    private Hidden _leftLogs;

    /// <summary>Logs she cut but could not carry. They lie at the woodlot until she comes back, if nobody has taken them.</summary>
    public int LeftLogs { get => _leftLogs.Value; set => _leftLogs.Value = value; }

    private Hidden _pokeCapacityGrains = Start(100);

    /// <summary>How many grains of gold dust her poke (a small leather pouch) holds.</summary>
    public int PokeCapacityGrains { get => _pokeCapacityGrains.Value; set => _pokeCapacityGrains.Value = value; }

    private Hidden _panningNuggets;

    /// <summary>Nuggets found while panning, over her whole life. Every ten raises the panning boost.</summary>
    public int PanningNuggets { get => _panningNuggets.Value; set => _panningNuggets.Value = value; }

    /// <summary>Set once she has slept rough by the creek, so Hen Pike can hear about it.</summary>
    public bool SleptRough { get; set; }

    private Hidden _logs;

    /// <summary>Logs she is carrying, cut at the woodlot and sold to Tom Ashby.</summary>
    public int Logs { get => _logs.Value; set => _logs.Value = value; }

    private Hidden _woodcuttingPoints;

    /// <summary>Experience with an axe. Every few points is a level.</summary>
    public int WoodcuttingPoints { get => _woodcuttingPoints.Value; set => _woodcuttingPoints.Value = value; }

    private Hidden _miningPoints, _goldStrikes, _treesFelled, _cabinLogs;

    /// <summary>Experience with a pick. Every few points is a level.</summary>
    public int MiningPoints { get => _miningPoints.Value; set => _miningPoints.Value = value; }

    /// <summary>Swings that struck gold, over her whole life. Every ten raises the mining boost.</summary>
    public int GoldStrikes { get => _goldStrikes.Value; set => _goldStrikes.Value = value; }

    /// <summary>Trees she has felled. Every ten raises the woodcutting boost.</summary>
    public int TreesFelled { get => _treesFelled.Value; set => _treesFelled.Value = value; }

    /// <summary>Logs stacked at her building site.</summary>
    public int CabinLogs { get => _cabinLogs.Value; set => _cabinLogs.Value = value; }

    public bool HasCabin { get; set; }

    /// <summary>"", "stick" or "stone" (see World/Hearth.cs).</summary>
    public string Chimney { get; set; } = "";
    public int StoneStacked { get; set; }
    /// <summary>The day her hearth fire was last lit and left burning.</summary>
    public int FireDay { get; set; }
    public bool ChimneyAblaze { get; set; }
    public bool WaterByHearth { get; set; }

    /// <summary>What was skimmed from the last cleanup (see World/Skimming.cs).</summary>
    public int Skimmed { get; set; }
    public int SkimDay { get; set; }
    public bool SkimProof { get; set; }
    public bool SkimCounted { get; set; }

    /// <summary>People she has hired, by id (see World/Workers.cs).</summary>
    public Dictionary<string, WorkerRecord> Workers { get; set; } = new();

    /// <summary>Who she has paid for the day, and which day that was.</summary>
    public string HiredWorker { get; set; } = "";
    public int HiredDay { get; set; }

    /// <summary>Gold caught behind the riffles of her rocker box, waiting for cleanup.</summary>
    public int RockerGrains { get; set; }
    public int SessionRockerLeft { get; set; }

    /// <summary>Set after a rich cleanup with a partner, so she can give them a little extra once.</summary>
    public bool CanShare { get; set; }

    /// <summary>The chests in her cabin (see World/Storage.cs).</summary>
    public List<Chest> Chests { get; set; } = new();

    /// <summary>Things she set down and can pick up again, by place id.</summary>
    public Dictionary<string, Pile> LeftAt { get; set; } = new();

    /// <summary>The bed she built in her cabin.</summary>
    public bool HasBunk { get; set; }

    /// <summary>Set once her saved position has been moved to the longer Main Street.</summary>
    public bool StreetMoved { get; set; }

    /// <summary>Set once old panning points have been converted to the current point scale.</summary>
    public bool PointsMigrated { get; set; }

    private Hidden _panningPoints;

    /// <summary>Experience with a pan. Every four points is a level.</summary>
    public int PanningPoints { get => _panningPoints.Value; set => _panningPoints.Value = value; }

    /// <summary>Pans she still has strength for in this part of the day, when she climbed out of the creek early. 0 means a fresh session.</summary>
    public int SessionPansLeft { get; set; }

    /// <summary>Axe and pick swings she still has when she left early. 0 means a fresh session.</summary>
    public int SessionChopsLeft { get; set; }
    public int SessionMineSwingsLeft { get; set; }

    private Hidden _fatigue;

    /// <summary>0 (fresh) to 100 (worn out). Effort builds it; rest, food, drink and sleep take it down.</summary>
    public int Fatigue { get => _fatigue.Value; set => _fatigue.Value = value; }

    /// <summary>Effort toward the next point of each stat (same order as the stats). Rises with the work she does; spent overnight.</summary>
    public int[] StatEffort { get; set; } = new int[Stats.Count];

    /// <summary>Effort for each stat since she last woke. Decides which "getting stronger" lines the morning report speaks.</summary>
    public int[] DayEffort { get; set; } = new int[Stats.Count];

    /// <summary>True while night has fallen and she has not woken yet, so a save made then resumes the sleep.</summary>
    public bool SleepPending { get; set; }

    /// <summary>Where she is sleeping tonight: "" (not chosen yet), "bed" or "rough". Cleared when she wakes.</summary>
    public string SleepPlace { get; set; } = "";

    /// <summary>False until the opening sequence has been played, so a save made earlier resumes it.</summary>
    public bool OpeningDone { get; set; }

    /// <summary>Whether she has handed Dusty back the pan he lent her.</summary>
    public bool PanReturned { get; set; }

    /// <summary>The day the traveler brought word of the gold rush, or 0 (see World/News.cs).</summary>
    public int TravelerDay { get; set; }
    public bool HenToldGold { get; set; }
    /// <summary>The day Hattie put her prices up, or 0.</summary>
    public int PriceRiseDay { get; set; }

    private static Hidden Start(int value) => new() { Value = value };
}
