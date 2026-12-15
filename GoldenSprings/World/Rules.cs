using GoldenSprings.Characters;
using GoldenSprings.Opening;

namespace GoldenSprings.World;

/// <summary>The numbers that make the early game tick. Prices and their sources are written up in docs/PRICES-1848.md.</summary>
public static class Rules
{
    public const int MealCents = 12;
    public const int MealRelief = 50;
    /// <summary>Hen's meal at the Golden Goose costs more than the boarding house table and eases more hunger.</summary>
    public const int GooseMealCents = 15;
    public const int GooseMealRelief = 65;
    public const int HungerPerDayPart = 25;
    public const int ThirstPerDayPart = 30;
    public const int HungerPerNight = 20;
    public const int RestStep = 20;
    public const int MealFatigueRelief = 20;
    public const int ProvisionFatigueRelief = 10;
    public const int DrinkFatigueRelief = 5;
    public const int MaxStat = 20;
    public const int BedCents = 50;
    public const int BunkEffortPercent = 125;
    /// <summary>Overnight stat effort kept, in percent of the day's effort: a bed gives one and a half times as much, a night soaked by a flood gives half.</summary>
    public const int BedEffortPercent = 150, FloodEffortPercent = 50;
    public const int FloodChancePercent = 10;
    public const int ProgressEffort = 5;
    public static readonly string[] DayParts = { "morning", "midday", "afternoon" };

    public sealed record Spot(string Name, string Description, int MinGrains, int MaxGrains, int ChanceBonusPercent);

    public static readonly Spot[] Spots =
    {
        new("Shallows", "Easy, sandy water near the bank. Small flecks that turn up often, and now and then a pocket that pays well.", 2, 7, 10),
        new("Bend", "Where the creek slows and drops its heavier flecks. It is steady, and some days the bend is very good.", 3, 12, 5),
        new("Rocky gravel bar", "Cold, deep, heavy work, but the richest pans, day in and day out.", 6, 20, 0),
    };

    /// <summary>The spots she can pan. Her own claim joins the list once she has staked one.</summary>
    public static Spot[] SpotsFor(Character c) => Gear.Has(c, Gear.Claim)
        ? Spots.Append(new Spot("Your claim", "Your own staked ground, recorded in Ezra Penny's book. Nobody else pans here.", 5, 16, 5)).ToArray()
        : Spots;

    /// <summary>After this many empty pans in a row, the next pan always holds gold, so a rich spot never leaves her dry for days.</summary>
    public const int DryLimit = 4;

    /// <summary>The most gold that can lie waiting at the creek. Anything more than this washes away downstream.</summary>
    public const int MaxLeftInCreek = 300;

    public static string GatherText(Character c) =>
        $"Gather the gold you left in the creek, {SpokenGold(c.LeftInCreek)}";

    /// <summary>Moves the gold left at the creek into her poke, as much as fits. Returns what to say.</summary>
    public static string Gather(Character c)
    {
        int take = Math.Min(c.LeftInCreek, PokeRoom(c));
        if (take <= 0) return "Your poke is full. Sell some gold first.";
        int before = c.GoldGrains;
        AddGreedy(c, take);
        c.LeftInCreek -= take;
        var bags = BagNews(c, before);
        return bags.TrimStart() + (bags.Length > 0 ? " " : "") + (c.LeftInCreek > 0
            ? $"You gather {SpokenGold(take)} from where you left it. Your poke is full again, and {SpokenGold(c.LeftInCreek)} still {(c.LeftInCreek == 1 ? "waits" : "wait")} in the creek. {PokeText(c)}"
            : $"You gather {SpokenGold(take)} from where you left it. {PokeText(c)}");
    }

    public static string GatherRockText(Character c) =>
        $"Gather the gold you left at the rock face, {SpokenGold(c.LeftInRock)}";

    /// <summary>The same as Gather, for gold left at the rock face.</summary>
    public static string GatherRock(Character c)
    {
        int take = Math.Min(c.LeftInRock, PokeRoom(c));
        if (take <= 0) return "Your poke is full. Sell some gold first.";
        int before = c.GoldGrains;
        AddGreedy(c, take);
        c.LeftInRock -= take;
        var bags = BagNews(c, before);
        return bags.TrimStart() + (bags.Length > 0 ? " " : "") + (c.LeftInRock > 0
            ? $"You gather {SpokenGold(take)} from where you left it. Your poke is full again, and {SpokenGold(c.LeftInRock)} still {(c.LeftInRock == 1 ? "waits" : "wait")} at the rock face. {PokeText(c)}"
            : $"You gather {SpokenGold(take)} from where you left it. {PokeText(c)}");
    }

    /// <summary>
    /// How much she can carry, in pounds. Army guidance is about 30 percent of body weight for a long day on foot, which is
    /// about 40 pounds for an average woman, so an average Strength of 5 gives 40 and each point adds 2.
    /// </summary>
    public static double CarryLimitLb(Character c) => 30 + 2 * c.Stats.Values[0] + (Mule.Working(c) ? Mule.CarryLb : 0);

    /// <summary>A grain is 1/7000 of a pound, so gold dust weighs next to nothing.</summary>
    public static double GoldWeightLb(int grains) => grains / 7000.0;

    /// <summary>Everything she carries, with weights. Boots and clothes are worn, so they do not count.</summary>
    public static List<(string Name, double Lb, string? Id)> CarriedItems(Character c)
    {
        var list = new List<(string, double, string?)>(); // the id is only given for things she can put down
        list.Add((Gear.Has(c, Gear.Poke) ? "small leather poke, holds 100 grains" : "small leather poke", 0.1, null));
        foreach (var item in Gear.ForSale)
        {
            if (!Gear.Has(c, item.Id) || item.Id == Gear.Boots || item.Id == Gear.Claim || item.Id == Gear.RockerBox) continue;
            // The pokes and the satchel stay on her: they are what the gold is in.
            var name = item.Id == Gear.Poke ? "roomier poke, holds 200 grains, carried with the small one"
                : item.Id == Gear.Satchel ? $"buckskin satchel, holds {Gear.SatchelGrains} grains"
                : item.Id == Gear.Saddlebags ? $"saddlebags on {Mule.Name(c)}, hold {Mule.SaddlebagGrains} grains" : item.Name;
            list.Add((name, item.WeightLb, item.Id is Gear.Poke or Gear.Satchel or Gear.Saddlebags ? null : item.Id));
        }
        if (c.Logs > 0) list.Add((c.Logs == 1 ? "1 log" : $"{c.Logs} logs", c.Logs * LogWeightLb, null));
        if (c.Provisions > 0) list.Add((c.Provisions == 1 ? "1 bread and bacon" : $"{c.Provisions} bread and bacon", c.Provisions * Gear.ProvisionWeightLb, Storage.Food));
        if (c.GoldGrains > 0) list.Add(($"gold, {PokeContents(c)}, {SpokenGold(c.GoldGrains)} in all", GoldWeightLb(c.GoldGrains), null));
        return list;
    }

    public static double CarriedLb(Character c) => CarriedItems(c).Sum(i => i.Lb);

    public static string SpokenPounds(double lb)
    {
        if (lb <= 0) return "weighs nothing";
        if (lb < 0.1) return "less than a tenth of a pound";
        double r = Math.Round(lb, 1);
        return r == 1 ? "1 pound" : $"{r:0.#} pounds";
    }

    /// <summary>The short line for the I key.</summary>
    public static string CarryingLine(Character c)
    {
        var items = CarriedItems(c);
        var limit = CarryLimitLb(c);
        var weight = Math.Round(CarriedLb(c), 1);
        string load = $"{weight:0.#} of {limit:0.#} pounds";
        return items.Count == 0 ? $"You are carrying nothing, 0 of {limit:0.#} pounds."
            : $"You are carrying {load}: {string.Join(", ", items.Select(i => i.Name.ToLowerInvariant()))}.";
    }

    public static string WearingText(Character c) =>
        "Wearing: " + (Gear.Has(c, Gear.Boots) ? "stout dry boots and " : "") + "plain work clothes. Worn things do not count toward what you carry.";

    public const int MiningLevel = 5;
    public const int MiningStrength = 8;
    public static bool MiningUnlocked(Character c) => PanningLevel(c) >= MiningLevel;
    public static bool CanMine(Character c) => MiningUnlocked(c) && c.Stats.Values[0] >= MiningStrength && Gear.Has(c, Gear.Pick);

    /// <summary>Why she can't mine yet, or "" if she can.</summary>
    public static string MiningBlocker(Character c)
    {
        if (!MiningUnlocked(c)) return $"The rock face is beyond you for now. Reach panning level {MiningLevel} first.";
        if (!Gear.Has(c, Gear.Pick) && Storage.Owns(c, Gear.Pick)) return "Your miner's pick is where you put it. Bring it here.";
        if (!Gear.Has(c, Gear.Pick)) return "You need a miner's pick. Hattie Mercer's general store sells one.";
        if (c.Stats.Values[0] < MiningStrength) return $"You are not strong enough to swing a pick yet. You need Strength {MiningStrength}, and you have {c.Stats.Values[0]}.";
        return "";
    }

    // ---- Woodcutting

    public const string WoodcuttingSkill = "woodcutting";
    public const double LogWeightLb = 8;
    public const int LogCents = 20;
    public const int PointsPerWoodLevel = 25;

    public static int WoodcuttingLevel(Character c) => 1 + c.WoodcuttingPoints / PointsPerWoodLevel;
    public const int PointsPerMineLevel = 25;
    public static int MiningSkillLevel(Character c) => 1 + c.MiningPoints / PointsPerMineLevel;
    public const int LogsPerTree = 2;
    /// <summary>Woodcutting and mining gain 5 percent with each level after the first, so level 6 reaches 25 percent.</summary>
    private static int LevelBoost(int level) => 5 * Math.Min(MaxBoostSteps, level - 1);
    public static int WoodBoost(Character c) => LevelBoost(WoodcuttingLevel(c));
    public static int MineBoost(Character c) => LevelBoost(MiningSkillLevel(c));
    public static bool AutoChopUnlocked(Character c) => WoodBoost(c) >= 25;
    public static bool AutoMineUnlocked(Character c) => MineBoost(c) >= 25;

    /// <summary>What reaching a new level says about the boost, or "" once it is already at its limit.</summary>
    public static string SkillBoostNews(int level, string auto)
    {
        if (level < 2 || level > MaxBoostSteps + 1) return "";
        int percent = LevelBoost(level);
        return percent >= 25
            ? $" Your boost has reached 25 percent, and you have unlocked {auto}. Press A to do all your remaining swings at once."
            : $" Your boost is now {percent} percent.";
    }

    /// <summary>How many axe blows a tree takes before it falls. Better woodcutters need fewer.</summary>
    public static int HitsPerTree(Character c) => Math.Max(3, 6 - (WoodcuttingLevel(c) - 1) / 2);

    public static int ChopSwingsPerSession(Character c) => 8 + Effective(c).Endurance / 2 + (Gear.Has(c, Gear.Boots) ? 1 : 0);

    public static int ChopChance(Character c) => Math.Clamp((40 + 3 * Effective(c).Strength + 3 * (WoodcuttingLevel(c) - 1)) * (100 + WoodBoost(c)) / 100, 25, 95);

    public static string[] Directions = { "north", "east", "south", "west" };

    public static int SwingsPerSession(Character c) => Math.Max(3, PansPerSession(c) - 1);

    /// <summary>A swing is harder work than a pan: twice the tiredness.</summary>
    public static void TireSwing(Character c)
    {
        Work(c, 1, 2);
        c.Fatigue = Math.Min(100, c.Fatigue + 2 * FatiguePerPan(c) + Weather.ExtraFatigue(c));
        AddEffort(c, 0, 3);
        AddEffort(c, 1, 2);
    }

    public static int SwingChance(Character c) => Math.Clamp((25 + 2 * Effective(c).Wits + (c.Stats.Values[0] - MiningStrength) + 3 * (MiningSkillLevel(c) - 1)) * (100 + MineBoost(c)) / 100, 15, 85);
    public static int SwingGrains(Character c, Random rng) => (12 + rng.Next(0, 19) + Effective(c).Strength + MiningSkillLevel(c) - 1) * (100 + MineBoost(c)) / 100;

    public const int SandPoints = 1;
    public const int FlakePoints = 2;
    public const int NuggetPoints = 5;
    public const int NuggetGrains = 12;
    public const int NuggetsPerBoost = 10;
    public const int MaxBoostSteps = 5;

    /// <summary>Practice boost: every ten nuggets adds 5 percent, up to 25 percent. It helps points, find chance and grains.</summary>
    public static int BoostSteps(Character c) => Math.Min(MaxBoostSteps, c.PanningNuggets / NuggetsPerBoost);
    public static int BoostPercent(Character c) => 5 * BoostSteps(c);
    public static bool AutoPanUnlocked(Character c) => BoostSteps(c) >= MaxBoostSteps;

    /// <summary>Points for a pan, with the boost. A fraction of a point is won by chance, so the boost always averages out.</summary>
    public static int Award(Character c, int basePoints, Random rng)
    {
        double exact = basePoints * (100 + BoostPercent(c)) / 100.0;
        int whole = (int)exact;
        return whole + (rng.NextDouble() < exact - whole ? 1 : 0);
    }

    /// <summary>What the boost says after a nugget, or an empty string if the count did not reach a new step.</summary>
    public static string BoostNews(Character c)
    {
        if (c.PanningNuggets == 0 || c.PanningNuggets % NuggetsPerBoost != 0 || c.PanningNuggets / NuggetsPerBoost > MaxBoostSteps) return "";
        int steps = c.PanningNuggets / NuggetsPerBoost;
        return steps >= MaxBoostSteps
            ? $" That is {Say.Count(c.PanningNuggets, "nugget")}. Your panning boost has reached its limit of {5 * steps} percent, and you have unlocked a new automatic feature: auto pan. While panning, press A and you will pan all your remaining pans at once."
            : $" That is {Say.Count(c.PanningNuggets, "nugget")}. Your panning boost is now {5 * steps} percent.";
    }

    /// <summary>Points needed to reach a level: 100 for level 2, then 200, 300, 400 more, and so on.</summary>
    public static int PointsForLevel(int level) => 50 * (level - 1) * level;

    public static int PanningLevel(Character c)
    {
        int level = 1;
        while (c.PanningPoints >= PointsForLevel(level + 1)) level++;
        return level;
    }

    /// <summary>The L key: level, points, and how far to the next level.</summary>
    public static string LevelText(Character c)
    {
        int level = PanningLevel(c);
        int next = PointsForLevel(level + 1);
        return $"Panning, level {level}, {BoostSaid(BoostPercent(c), "auto pan")}. You have {Say.Count(c.PanningPoints, "point")}, and need {Say.Count(next - c.PanningPoints, "more point")} to reach level {level + 1}. " +
               "A sand pan earns 1 point, a flake 2, and a nugget 5. " + BoostLine(c) + OtherLevels(c);
    }

    /// <summary>A skill's boost, and whether its auto feature is open. Said once, with that skill's level.</summary>
    private static string BoostSaid(int percent, string auto) =>
        $"boost {percent} percent" + (percent >= 25 ? $", {auto} unlocked, press A while you work" : "");

    private static string OtherLevels(Character c)
    {
        var text = "";
        if (c.Skills.Contains(WoodcuttingSkill))
            text += $" Woodcutting, level {WoodcuttingLevel(c)}, {BoostSaid(WoodBoost(c), "auto chop")}. {Say.Count(PointsPerWoodLevel - c.WoodcuttingPoints % PointsPerWoodLevel, "more point")} to the next level. " +
                    $"You have felled {Say.Count(c.TreesFelled, "tree")}.";
        if (MiningUnlocked(c))
            text += $" Mining, level {MiningSkillLevel(c)}, {BoostSaid(MineBoost(c), "auto mine")}. {Say.Count(PointsPerMineLevel - c.MiningPoints % PointsPerMineLevel, "more point")} to the next level. " +
                    $"You have struck gold {Say.Count(c.GoldStrikes, "time")}.";
        if (Sewing.HasKit(c) || c.SewingPoints > 0)
            text += $" Sewing, level {Sewing.Level(c)}, boost {Sewing.Boost(c)} percent{(Sewing.AutoUnlocked(c) ? ", auto sew unlocked, choose it while sewing" : "")}. " +
                    $"{Say.Count(Sewing.PointsPerLevel - c.SewingPoints % Sewing.PointsPerLevel, "more point")} to the next level.";
        if (Garden.Learned(c)) text += " " + Garden.Status(c);
        return text;
    }

    private static string BoostLine(Character c)
    {
        var found = $"You have found {Say.Count(c.PanningNuggets, "nugget")}.";
        if (AutoPanUnlocked(c)) return found;
        int toNext = NuggetsPerBoost - c.PanningNuggets % NuggetsPerBoost;
        return BoostSteps(c) == 0
            ? $"{found} Find {toNext} more to start your panning boost."
            : $"{found} {Say.Count(toNext, "more nugget")} raise{(toNext == 1 ? "s" : "")} your boost.";
    }

    /// <summary>Stats after the body's needs take their toll: hunger and tiredness sap Strength and Endurance, thirst saps Endurance and Wits.</summary>
    public static (int Strength, int Endurance, int Wits, int Charm) Effective(Character c)
    {
        int h = Penalty(c.Hunger), t = Penalty(c.Thirst), f = Penalty(c.Fatigue);
        var v = c.Stats.Values;
        return (Math.Max(1, v[0] - h - f), Math.Max(1, v[1] - h - t - f), Math.Max(1, v[2] - t), v[3]);
    }

    private static int Penalty(int need) => need >= 80 ? 2 : need >= 50 ? 1 : 0;

    public static string HungerWord(int hunger) =>
        hunger < 25 ? "not hungry" : hunger < 50 ? "a little hungry" : hunger < 80 ? "hungry" : "starving";

    public static string ThirstWord(int thirst) =>
        thirst < 25 ? "not thirsty" : thirst < 50 ? "a little thirsty" : thirst < 80 ? "thirsty" : "parched";

    /// <summary>Whether food is worth offering: not once the H key would call her not hungry.</summary>
    public static bool WantsFood(Character c) => c.Hunger >= 25;

    /// <summary>Coffee is offered only while she is thirsty. It still takes the edge off weariness when she drinks it.</summary>
    public static bool WantsCoffee(Character c) => c.Thirst >= 25;

    /// <summary>Rested enough to be called fresh. A fresh body starts a whole new session of work.</summary>
    public static bool Fresh(Character c) => c.Fatigue < 20;

    public static string FatigueWord(int fatigue) =>
        fatigue < 20 ? "fresh" : fatigue < 40 ? "a little winded" : fatigue < 60 ? "tired" : fatigue < 80 ? "very tired" : "worn out";

    /// <summary>
    /// How tiring one pan is. Every pan adds a little: a character with 5 Endurance who pans four times in each of
    /// three sessions is worn out by night. Endurance (her own, not what tiredness has left of it) makes each pan easier.
    /// </summary>
    public static int FatiguePerPan(Character c) => Math.Max(4, 10 - c.Stats.Values[1] / 2) + (Family.Heavy(c) ? Family.LateFatigue : 0);

    /// <summary>Effort toward a stat's next point. Each stat is worked by different things: Strength and Endurance by panning, Wits by reading the sand and learning, Charm by dealing with people.</summary>
    public static void AddEffort(Character c, int stat, int amount)
    {
        c.StatEffort[stat] += amount;
        c.DayEffort[stat] += amount;
    }

    /// <summary>What it takes to raise a stat from its current value: more each time.</summary>
    public static int EffortNeeded(int statValue) => 30 + 10 * statValue;

    /// <summary>One pan's toll: she tires, and Strength and Endurance get a little practice.</summary>
    public static void Tire(Character c, bool shovel = true)
    {
        Work(c, 0, 1);
        c.Fatigue = Math.Min(100, c.Fatigue + FatiguePerPan(c) + (shovel && ShovelOn(c) ? ShovelFatigue : 0) + Weather.ExtraFatigue(c));
        AddEffort(c, 0, 1);
        AddEffort(c, 1, 1);
    }

    private static void Work(Character c, int hunger, int thirst)
    {
        c.Hunger = Math.Min(100, c.Hunger + hunger);
        c.Thirst = Math.Min(100, c.Thirst + thirst);
    }

    private static readonly string[] Growing =
    {
        "Your arms are getting stronger.",
        "You are building up your stamina.",
        "Your mind is getting sharper.",
        "You are getting better with people.",
    };

    /// <summary>One real second in the shade takes her one step fresher: worn out, very tired, tired, a little winded, fresh.</summary>
    public static string RestASecond(Character c)
    {
        c.Fatigue = c.Fatigue >= 20 ? c.Fatigue / RestStep * RestStep - 1 : 0;
        var word = FatigueWord(c.Fatigue);
        return char.ToUpperInvariant(word[0]) + word[1..] + ".";
    }

    /// <summary>
    /// She wakes: a new day, rested, a little hungrier. Stats whose effort has built up rise, and the morning says so.
    /// Whether she watched the sleep scene or skipped it makes no difference to any of this.
    /// </summary>
    public static string RoughWarning =>
        "Sleeping rough by the creek costs nothing, but you rest less well, the creek can rise in the night and soak you, and now and then a thief goes through your pockets.";

    public static string WakeUp(Character c, Random? rng = null)
    {
        rng ??= Random.Shared;
        string place = c.SleepPlace;
        bool flooded = place == "rough" && rng.Next(100) < FloodChancePercent;
        int percent = place == "bed" ? BedEffortPercent : place == "bunk" ? BunkEffortPercent : flooded ? FloodEffortPercent : 100;
        for (int i = 0; i < Stats.Count; i++)
            c.StatEffort[i] = Math.Max(0, c.StatEffort[i] + c.DayEffort[i] * (percent - 100) / 100);
        bool cold = Weather.Harsh && Weather.ColdNight(c), fire = Hearth.Burning(c);
        c.SleepPlace = "";
        c.Day++;
        c.Fatigue = 0;
        c.DayClock = 0;
        c.DayPart = 0;
        c.SessionPansLeft = c.SessionChopsLeft = c.SessionMineSwingsLeft = c.SessionRockerLeft = 0;
        c.SleepPending = false;
        c.Hunger = Math.Min(100, c.Hunger + HungerPerNight);
        var parts = new List<string> { $"It is 6 o'clock in the morning on day {c.Day}." };
        if (place == "bed") parts.Add("You slept well in a real bed.");
        if (place == "bunk") parts.Add((cold && !fire ? "You slept in your own cabin" : "You slept well in your own cabin") + ", so your body kept a quarter more from yesterday's work than it would have by the creek.");
        if (place == "rough" && Thieves.Night(c, rng) is { Length: > 0 } thief) parts.Add(thief);
        if (flooded) parts.Add("In the night the creek rose and soaked your blankets. You are cold and rested badly, and your body learned less from yesterday.");
        if (cold && place == "bunk" && fire) parts.Add("Your fire kept the cabin warm through a cold night.");
        else if (cold && place != "bed")
        {
            c.Fatigue = 15;
            parts.Add(place == "bunk" ? "But the night was cold, and with no fire you wake a little tired."
                : "The night was cold, out in the open. You wake stiff and a little tired.");
        }
        if (Weather.SeasonNews(c) is { Length: > 0 } season) parts.Add(season);
        parts.Add(Weather.Describe(c));
        if (AfterRainPercent(c) > 0) parts.Add("Yesterday's high water has washed fresh gold down the creek.");
        if (Weather.Warning(c) is { Length: > 0 } warning) parts.Add(warning);
        // Friends in town go on raising her Charm, a little every day.
        if (c.Stats.Values[3] < MaxStat) c.StatEffort[3] += People.Friends(c) * People.FriendCharmPerDay;
        for (int i = 0; i < Stats.Count; i++)
        {
            int gained = 0;
            while (c.Stats.Values[i] < MaxStat && c.StatEffort[i] >= EffortNeeded(c.Stats.Values[i]))
            {
                c.StatEffort[i] -= EffortNeeded(c.Stats.Values[i]);
                c.Stats.Values[i]++;
                gained++;
            }
            if (c.DayEffort[i] >= ProgressEffort || gained > 0) parts.Add(Growing[i]);
            if (gained > 0) parts.Add($"Your {Stats.Names[i]} rose by {Say.Count(gained, "point")}.");
        }
        Array.Clear(c.DayEffort);
        if (Family.Morning(c, rng) is { Length: > 0 } family) parts.Add(family);
        if (Sweetheart.Morning(c, rng) is { Length: > 0 } love) parts.Add(love);
        if (Mule.Morning(c) is { Length: > 0 } mule) parts.Add(mule);
        if (Jumpers.DogMorning(c) is { Length: > 0 } dog) parts.Add(dog);
        if (Garden.Morning(c) is { Length: > 0 } garden) parts.Add(garden);
        if (OldClaim.Morning(c, rng) is { Length: > 0 } share) parts.Add(share);
        if (Jumpers.Morning(c, rng) is { Length: > 0 } jumper) parts.Add(jumper);
        if (c.Hunger >= 40) parts.Add($"You are {HungerWord(c.Hunger)}.");
        if (c.Thirst >= 40) parts.Add($"You are {ThirstWord(c.Thirst)}.");
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Pans in a session. Strength and Endurance both count: every six points between them is one more pan, and Endurance alone
    /// still gives one more for every four. Boots add one. An even start (5 and 5) still gives 4, or 5 in boots.
    /// </summary>
    public static int PansPerSession(Character c)
    {
        var e = Effective(c);
        return 3 + Math.Max(e.Endurance / 4, (e.Strength + e.Endurance) / 6) + (Gear.Has(c, Gear.Boots) ? 1 : 0);
    }

    /// <summary>Chance, in percent, that a pan holds gold on an ordinary day. Wits help her read the sand; practice helps too.</summary>
    private static int UsualChance(Character c, Spot spot) =>
        (20 + 2 * Effective(c).Wits + 3 * PanningLevel(c) + spot.ChanceBonusPercent + (Gear.Has(c, Gear.TinPan) ? 5 : 0)) * (100 + BoostPercent(c)) / 100;

    /// <summary>Chance, in percent, that a pan holds gold today. The creek shifts its gold overnight, so each spot is richer some days than others.</summary>
    public static int FindChance(Character c, Spot spot) =>
        Math.Clamp(UsualChance(c, spot) * DayRichnessPercent(c, spot) / 100 + AfterRainPercent(c) + LowWaterPercent(c, spot) - (spot.Name == "Your claim" ? OldClaim.Penalty(c) : 0), 5, 90);

    /// <summary>A hot spell drops the creek and bares more of the gravel bar.</summary>
    public static int LowWaterPercent(Character c, Spot spot) => spot.Name == GravelBar && Weather.Today(c) == Weather.Kind.Hot ? 10 : 0;

    public const string GravelBar = "Rocky gravel bar";

    /// <summary>High snowmelt water covers the gravel bar for the day.</summary>
    public static bool SpotClosed(Character c, Spot spot) => Weather.Harsh && spot.Name == GravelBar && Weather.Today(c) == Weather.Kind.Melt;

    /// <summary>Rain washes fresh gold down the creek for the next day.</summary>
    public static int AfterRainPercent(Character c) => c.Day > 1 && Weather.Wet(Weather.On(c, c.Day - 1)) ? 10 : 0;

    /// <summary>
    /// How rich a spot is today, from 50 to 150 percent of usual, most often near 100. It is worked out from the day and the spot,
    /// not rolled, so it holds all day, the test scoop and the pans agree, and loading a save doesn't change it.
    /// </summary>
    public static int DayRichnessPercent(Character c, Spot spot)
    {
        // FNV-1a: a fixed hash, unlike string.GetHashCode, which changes every time the game runs.
        uint h = 2166136261;
        foreach (char ch in $"{c.Name}|{c.Day}|{spot.Name}")
        {
            h ^= ch;
            h *= 16777619;
        }
        // Two halves added together make middling days common and very rich or very poor days rare.
        return 50 + (int)(h % 51) + (int)((h >> 16) % 51);
    }

    /// <summary>Gold she can expect from one pan at a spot, in grains, with the given chance of a find.</summary>
    private static double ExpectedPerPan(Character c, Spot spot, int chance) =>
        chance / 100.0 * ((spot.MinGrains + spot.MaxGrains) / 2.0 + Effective(c).Strength / 2 + ShovelGrains(c)) * (100 + BoostPercent(c)) / 100.0;

    /// <summary>Grains found in a pan that has gold; Strength lets her work more gravel.</summary>
    public static int Grains(Character c, Spot spot, Random rng) =>
        Math.Max(1, (rng.Next(spot.MinGrains, spot.MaxGrains + 1) + Effective(c).Strength / 2 + ShovelGrains(c)) * (100 + BoostPercent(c)) / 100);

    // ---- The tool in her hands

    public const int ShovelGrainsBonus = 2;
    public const int ShovelFatigue = 2;

    /// <summary>The shovel is used together with the pan: she digs the gravel, then washes it. It only counts while it is the tool in her hands.</summary>
    public static bool ShovelOn(Character c) => c.Equipped == "shovel" && Gear.Has(c, Gear.Shovel);

    public static int ShovelGrains(Character c) => ShovelOn(c) ? ShovelGrainsBonus : 0;

    /// <summary>If the tool she holds is not hers (an old save, a reset), she goes back to the pan.</summary>
    public static void FixEquipped(Character c)
    {
        bool ok = c.Equipped switch
        {
            "shovel" => Gear.Has(c, Gear.Shovel),
            "axe" => Gear.Has(c, Gear.Axe),
            "pick" => Gear.Has(c, Gear.Pick),
            "hoe" => Gear.Has(c, Gear.Hoe),
            "sewing" => Gear.Has(c, Gear.SewingKit),
            _ => true,
        };
        if (!ok || string.IsNullOrEmpty(c.Equipped)) c.Equipped = "pan";
    }

    public static string EquippedName(Character c) => c.Equipped switch
    {
        "shovel" => "your shovel and gold pan",
        "axe" => "your felling axe",
        "pick" => "your miner's pick",
        "hoe" => "your garden hoe",
        "sewing" => "your needle and thread",
        _ => Gear.Has(c, Gear.TinPan) ? "your tin gold pan" : "your borrowed gold pan",
    };

    public static string EquippedWork(Character c) => c.Equipped switch
    {
        "shovel" => "panning, with the shovel digging for you",
        "axe" => "chopping wood",
        "pick" => "mining",
        "hoe" => "gardening",
        "sewing" => "sewing",
        _ => "panning",
    };

    /// <summary>What the store pays for her gold. Charm talks the price up by that many percent.</summary>
    public static int SellValueCents(Character c) =>
        (int)(c.GoldGrains * 10L / 3 * (100 + Effective(c).Charm) / 100);

    // ---- What the pokes hold

    public const int FlakeGrains = 3;

    /// <summary>What a find of this many grains is called: a nugget (12 or more), a flake (3 to 11) or fine dust (1 or 2).</summary>
    public static string KindOfFind(int grains) => grains >= NuggetGrains ? "nugget" : grains >= FlakeGrains ? "flake" : "dust";

    /// <summary>A find, said the way a prospector would say it.</summary>
    public static string FindText(int grains) => KindOfFind(grains) switch
    {
        "nugget" => $"It is a nugget of {Say.Count(grains, "grain")}.",
        "flake" => $"You find a flake of {Say.Count(grains, "grain")}.",
        _ => $"You find {Say.Count(grains, "grain")} of fine gold dust.",
    };

    /// <summary>Everything one outing brought in, by kind, so the poke can say what is in it.</summary>
    public sealed class Haul
    {
        public int Grains, Nuggets, Flakes, Dust;

        public void Add(int grains)
        {
            if (grains <= 0) return;
            Grains += grains;
            switch (KindOfFind(grains))
            {
                case "nugget": Nuggets++; break;
                case "flake": Flakes++; break;
                default: Dust += grains; break;
            }
        }

        public void ApplyTo(Character c)
        {
            EnsurePieces(c);
            c.GoldGrains += Grains;
            c.PokeNuggets += Nuggets;
            c.PokeFlakes += Flakes;
            c.PokeDust += Dust;
        }
    }

    /// <summary>Splits plain grains into nuggets, flakes and dust, biggest pieces first. Used for gold with no record of its pieces (old saves, gold gathered from the creek).</summary>
    public static void AddGreedy(Character c, int grains)
    {
        EnsurePieces(c);
        c.GoldGrains += grains;
        c.PokeNuggets += grains / NuggetGrains;
        int rest = grains % NuggetGrains;
        c.PokeFlakes += rest / FlakeGrains;
        c.PokeDust += rest % FlakeGrains;
    }

    /// <summary>Characters saved before pokes listed their contents have gold but no pieces. Sort it out the first time it is needed.</summary>
    public static void EnsurePieces(Character c)
    {
        if (c.GoldGrains <= 0)
        {
            c.PokeNuggets = c.PokeFlakes = c.PokeDust = 0;
            return;
        }
        if (c.PokeNuggets + c.PokeFlakes + c.PokeDust > 0) return;
        c.PokeNuggets = c.GoldGrains / NuggetGrains;
        int rest = c.GoldGrains % NuggetGrains;
        c.PokeFlakes = rest / FlakeGrains;
        c.PokeDust = rest % FlakeGrains;
    }

    public static void EmptyPoke(Character c)
    {
        c.GoldGrains = 0;
        c.PokeNuggets = c.PokeFlakes = c.PokeDust = 0;
    }

    private static string JoinList(List<string> parts) => parts.Count switch
    {
        0 => "",
        1 => parts[0],
        _ => string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1],
    };

    /// <summary>"1 nugget, 2 flakes and 3 grains of fine dust". A nugget is 12 grains or more, a flake 3 to 11, and fine dust is counted in single grains.</summary>
    public static string PokeContents(Character c)
    {
        EnsurePieces(c);
        var parts = new List<string>();
        if (c.PokeNuggets > 0) parts.Add(Say.Count(c.PokeNuggets, "nugget"));
        if (c.PokeFlakes > 0) parts.Add(Say.Count(c.PokeFlakes, "flake"));
        if (c.PokeDust > 0) parts.Add($"{Say.Count(c.PokeDust, "grain")} of fine dust");
        return JoinList(parts);
    }

    /// <summary>The pokes hold gold only. Money lives in her pocket. With the roomier poke she carries two, and the gold fills them together.</summary>
    public static string PokeText(Character c)
    {
        bool two = Gear.Has(c, Gear.Poke), satchel = Gear.Has(c, Gear.Satchel);
        string who = two ? "Your two pokes" : "Your poke";
        bool bags = Gear.Has(c, Gear.Saddlebags);
        if (satchel && bags) who += ", satchel and saddlebags";
        else if (satchel) who += " and satchel";
        else if (bags) who += " and saddlebags";
        bool many = two || satchel || bags;
        if (c.GoldGrains == 0)
            return $"{who} {(many ? "are" : "is")} empty. {(many ? "Together they" : "It")} can carry {c.PokeCapacityGrains} grains of gold.";
        return $"{who} {(many ? "hold" : "holds")} {PokeContents(c)}, {SpokenGold(c.GoldGrains)} in all, of the {c.PokeCapacityGrains} grains {(many ? "they" : "it")} can carry.";
    }

    /// <summary>The key line for gold: a nugget is 12 grains or more, a flake 3 to 11, fine dust 1 or 2 at a time.</summary>
    public const string KindsNote = "A nugget is 12 grains or more, a flake is 3 to 11 grains, and fine dust is found 1 or 2 grains at a time.";

    /// <summary>
    /// Gold goes into her saddlebags first, then the satchel, and her pokes last. When one of the first two fills up,
    /// this says so. When everything is full, the message that her poke is full covers it.
    /// </summary>
    public static string BagNews(Character c, int before)
    {
        var news = "";
        int full = 0;
        void Fill(bool owns, int size, string says, string next)
        {
            if (!owns) return;
            full += size;
            if (before < full && c.GoldGrains >= full && c.GoldGrains < c.PokeCapacityGrains)
                news += $" {says}, so the rest goes in your {next}.";
        }
        bool satchel = Gear.Has(c, Gear.Satchel);
        string pokes = Gear.Has(c, Gear.Poke) ? "pokes" : "poke";
        Fill(Gear.Has(c, Gear.Saddlebags), Mule.SaddlebagGrains, "Your saddlebags are full", satchel ? "satchel" : pokes);
        Fill(satchel, Gear.SatchelGrains, "Your satchel is full", pokes);
        return news;
    }

    public static int PokeRoom(Character c) => Math.Max(0, c.PokeCapacityGrains - c.GoldGrains);

    public static string SpokenGold(int grains) => $"{grains} {(grains == 1 ? "grain" : "grains")} of gold";

    /// <summary>The day she arrived in Golden Springs.</summary>
    public static readonly DateTime StartDate = new(1848, 4, 3);

    /// <summary>The D key: the calendar date and time of day.</summary>
    public static string DateAndTime(Character c) =>
        $"{StartDate.AddDays(c.Day - 1).ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture)}, {TimeOfDay(c)}. Day {c.Day} in Golden Springs. {Weather.Describe(c)}";

    /// <summary>Morning, midday or afternoon, and "night" from the moment night falls until she wakes (the day count only rolls over at waking).</summary>
    public static string TimeOfDay(Character c) => c.SleepPending ? "night" : SpokenTime(MinuteOfDay(c));

    // The clock. She wakes at 6 and has to be in bed by 10 at night; in between is about fifteen real minutes.
    public const int WakeMinute = 6 * 60, NoonMinute = 12 * 60, BedWarningMinute = 17 * 60, NightfallMinute = 19 * 60,
        DrowsyMinute = 21 * 60, BedtimeMinute = 22 * 60;
    public const int SecondsPerDay = 15 * 60;

    /// <summary>Real seconds since 6 in the morning. Older saves only knew the part of the day.</summary>
    private static int SecondsAwake(Character c) => Math.Max(c.DayClock, c.DayPart * (SecondsPerDay / 3));

    /// <summary>The game time, in minutes after midnight.</summary>
    public static int MinuteOfDay(Character c) => MinuteAt(SecondsAwake(c));

    private static int MinuteAt(int seconds) => WakeMinute + seconds * (BedtimeMinute - WakeMinute) / SecondsPerDay;

    /// <summary>A time as people say it, to the ten minutes.</summary>
    public static string SpokenTime(int minute)
    {
        minute -= minute % 10;
        if (minute == NoonMinute) return "noon";
        int hour = minute / 60, past = minute % 60;
        int twelve = hour % 12 == 0 ? 12 : hour % 12;
        var clock = past == 0 ? $"{twelve} o'clock" : $"{twelve}:{past:00}";
        var part = hour < 12 ? "in the morning" : hour < 17 ? "in the afternoon" : minute < NightfallMinute ? "in the evening" : "at night";
        return $"{clock} {part}";
    }

    /// <summary>From the evening warning on, she can turn in.</summary>
    public static bool CanGoToBed(Character c) => MinuteOfDay(c) >= BedWarningMinute;

    /// <summary>The C key: what she is carrying.</summary>
    public static string Cash(Character c) =>
        $"You have {OpeningContent.SpokenMoney(c.MoneyCents)} in your pocket. {PokeText(c)}";

    /// <summary>
    /// The T key: a free test scoop that says roughly how rich a spot is today. It compares the spot with an ordinary day at the
    /// bend for her, so the words keep their meaning as she gets better. The gravel bar reads rich most often and the shallows almost never. Sharp Wits make it reliable.
    /// </summary>
    public static (string Text, int Level) TestPan(Character c, Spot spot, Random rng)
    {
        var bend = Spots[1];
        double yardstick = ExpectedPerPan(c, bend, Math.Clamp(UsualChance(c, bend), 5, 90));
        double ratio = ExpectedPerPan(c, spot, FindChance(c, spot)) / Math.Max(0.1, yardstick);
        int level = ratio < 0.6 ? 0 : ratio < 0.85 ? 1 : ratio < 1.15 ? 2 : ratio < 1.45 ? 3 : 4;
        if (Effective(c).Wits <= 4 && rng.Next(100) < 30)
            level = Math.Clamp(level + (rng.Next(2) == 0 ? -1 : 1), 0, 4);
        var words = new[] { "very poor", "poor", "fair", "good", "rich" };
        return ($"You swirl a small test scoop from {(spot.Name == "Your claim" ? "your claim" : "the " + spot.Name.ToLowerInvariant())}. The sand looks {words[level]}.", level);
    }

    public static string Clock(Character c) => $"Day {c.Day}, {TimeOfDay(c)}";

    /// <summary>
    /// One second of play, out walking or at work. Returns what to say when the time matters: noon, the warning to find
    /// a bed, nightfall, growing sleepy, and bedtime. She grows hungrier and thirstier at three points in the day.
    /// </summary>
    public static string PassASecond(Character c)
    {
        if (c.SleepPending) return "";
        int was = SecondsAwake(c), now = was + 1;
        c.DayClock = now;
        const int part = SecondsPerDay / 3;
        bool hungrier = now / part > was / part;
        if (hungrier)
        {
            c.Hunger = Math.Min(100, c.Hunger + HungerPerDayPart + (Family.Heavy(c) ? Family.LateHunger : 0));
            c.Thirst = Math.Min(100, c.Thirst + ThirstPerDayPart + Weather.ExtraThirst(c));
        }
        c.DayPart = Math.Min(DayParts.Length - 1, now / part);
        int before = MinuteAt(was), after = MinuteAt(now);
        bool Reached(int minute) => before < minute && after >= minute;
        if (Reached(BedtimeMinute))
        {
            // The sleep scene follows, and WakeUp starts the new day.
            c.SleepPending = true;
            return "It is 10 o'clock at night. You cannot stay awake any longer.";
        }
        var notes = new List<string>();
        if (Reached(NoonMinute)) notes.Add("It is noon.");
        if (Reached(BedWarningMinute))
            notes.Add("It is 5 o'clock in the evening. You will need a bed by 10 tonight, or you will sleep rough by the creek." +
                      (c.HasBunk ? " Your own bed is at your cabin." : c.Knows(Place.BoardingHouse) ? $" A bed at Widow Bell's boarding house costs {News.Cost(c, BedCents)} cents." : ""));
        if (Reached(NightfallMinute)) notes.Add("Night falls.");
        if (Reached(DrowsyMinute)) notes.Add("It is 9 o'clock at night. You can hardly keep your eyes open.");
        if (hungrier && Needs(c) is { Length: > 0 } needs) notes.Add(needs);
        return string.Join(" ", notes);
    }

    /// <summary>One session is done. The clock, not the session, moves the day on. Returns what to say.</summary>
    public static string EndSession(Character c, bool foundGold) => c.SleepPending ? "It is bedtime." : Needs(c);

    private static string Needs(Character c)
    {
        var notes = new List<string>();
        if (c.Fatigue >= 40) notes.Add($"You are {FatigueWord(c.Fatigue)}.");
        if (c.Hunger >= 25) notes.Add($"You are {HungerWord(c.Hunger)}.");
        if (c.Thirst >= 25) notes.Add($"You are {ThirstWord(c.Thirst)}.");
        return string.Join(" ", notes);
    }

    public static string ShortCondition(Character c) =>
        $"You are {HungerWord(c.Hunger)}, {ThirstWord(c.Thirst)}, and {FatigueWord(c.Fatigue)}.";

    /// <summary>The H key: how she feels right now, and what hunger and thirst are costing her.</summary>
    public static string Condition(Character c)
    {
        var parts = new List<string> { $"You are {HungerWord(c.Hunger)}, {ThirstWord(c.Thirst)}, and {FatigueWord(c.Fatigue)}." };
        int h = Penalty(c.Hunger), t = Penalty(c.Thirst), f = Penalty(c.Fatigue);
        if (h > 0) parts.Add($"Hunger is lowering your Strength and Endurance by {h}.");
        if (f > 0) parts.Add($"Tiredness is lowering your Strength and Endurance by {f}.");
        if (t > 0) parts.Add($"Thirst is lowering your Endurance and Wits by {t}.");
        if (Family.Status(c) is { Length: > 0 } family) parts.Add(family);
        if (h == 0 && t == 0 && f == 0) parts.Add("You feel fine.");
        else if (f > 0 && h == 0 && t == 0) parts.Add("A rest, a meal or a night's sleep would help.");
        else if (c.Hunger >= 50 && c.Thirst < 50) parts.Add(c.Knows(Place.BoardingHouse) ? "A meal would help." : "Maybe Dusty knows where to get a meal.");
        else if (c.Thirst >= 50 && c.Hunger < 50) parts.Add("A drink from the creek would help.");
        else if (c.Hunger >= 50 && c.Thirst >= 50) parts.Add(c.Knows(Place.BoardingHouse) ? "You need a meal and a drink." : "You need a drink from the creek, and maybe Dusty knows where to get a meal.");
        return string.Join(" ", parts);
    }

    /// <summary>The Y key: her four stats, and what hunger, thirst or tiredness has taken off any of them.</summary>
    public static string StatsText(Character c)
    {
        var e = Effective(c);
        var v = c.Stats.Values;
        var now = new[] { e.Strength, e.Endurance, e.Wits, e.Charm };
        var verbs = new[] { "is", "is", "are", "is" };
        var parts = new List<string>();
        for (int i = 0; i < Stats.Count; i++)
            parts.Add($"your {Stats.Names[i]} {verbs[i]} {v[i]}" + (now[i] != v[i] ? $", now {now[i]}" : ""));
        string text = JoinList(parts);
        text = char.ToUpperInvariant(text[0]) + text[1..] + ".";
        if (now[0] != v[0] || now[1] != v[1] || now[2] != v[2]) text += " Press H to see what is lowering them.";
        return text;
    }

    /// <summary>The S key: what she can do and how good she is at it.</summary>
    public static string SkillsText(Character c)
    {
        var parts = new List<string> { $"Panning is at level {PanningLevel(c)}, with {Say.Count(c.PanningPoints, "point")}" };
        if (BoostPercent(c) > 0) parts[0] += $", and a practice boost of {BoostPercent(c)} percent";
        if (c.Skills.Contains(WoodcuttingSkill)) parts.Add($"woodcutting is at level {WoodcuttingLevel(c)}, with {Say.Count(c.WoodcuttingPoints, "point")}");
        else if (Gear.Has(c, Gear.Axe)) parts.Add("woodcutting is not learned yet, so ask Dusty to show you how to swing your axe");
        if (MiningUnlocked(c)) parts.Add(CanMine(c) ? $"mining is at level {MiningSkillLevel(c)}, with {Say.Count(c.MiningPoints, "point")}" : $"mining is open, but you still need a miner's pick and Strength {MiningStrength}");
        else parts.Add($"mining opens at panning level {MiningLevel}");
        if (Sewing.HasKit(c) || c.SewingPoints > 0) parts.Add($"sewing is at level {Sewing.Level(c)}, with {Say.Count(c.SewingPoints, "point")}");
        if (Garden.Learned(c)) parts.Add($"gardening is at level {Garden.Level(c)}, with {Say.Count(c.GardenPoints, "point")}");
        return char.ToUpperInvariant(JoinList(parts)[0]) + JoinList(parts)[1..] + ". Press L for how far you are to each next level.";
    }

    public static List<string> StatusLines(Character c)
    {
        var e = Effective(c);
        var s = c.Stats.Values;
        string Stat(string n, int baseV, int eff) => eff == baseV ? $"{n} {baseV}" : $"{n} {baseV}, now {eff}";
        var lines = new List<string>
        {
            $"{Sweetheart.DisplayName(c)}, age {c.Age}",
            Clock(c),
            Stat("Strength", s[0], e.Strength),
            Stat("Endurance", s[1], e.Endurance),
            Stat("Wits", s[2], e.Wits),
            Stat("Charm", s[3], e.Charm),
            $"You are {HungerWord(c.Hunger)}, {ThirstWord(c.Thirst)}, and {FatigueWord(c.Fatigue)}",
            $"You have {OpeningContent.SpokenMoney(c.MoneyCents)} in your pocket",
            PokeText(c),
            $"Panning level {PanningLevel(c)}",
            c.Skills.Contains(WoodcuttingSkill) ? $"Woodcutting level {WoodcuttingLevel(c)}" : "Woodcutting not learned",
            MiningUnlocked(c) ? $"Mining level {MiningSkillLevel(c)}" : $"Mining opens at panning level {MiningLevel}",
            c.HasCabin ? (c.HasBunk ? "You have a cabin with a bed" : "You have a cabin, with no bed yet") : Homestead.Progress(c),
            Goals.Current(c),
        };
        if (Sweetheart.Status(c) is { Length: > 0 } love) lines.Add(love);
        if (Family.Status(c) is { Length: > 0 } family) lines.Add(family);
        if (c.HasMule) lines.Add(Mule.Status(c));
        else if (c.HasStable) lines.Add("Your stable is built and waiting for a mule");
        if (Sewing.HasKit(c)) lines.Add(Sewing.Status(c));
        if (Garden.Learned(c)) lines.Add(Garden.Status(c));
        if (c.HasStrongbox) lines.Add($"Your strongbox: {Jumpers.Holds(c).ToLowerInvariant()}.");
        return lines;
    }
}
