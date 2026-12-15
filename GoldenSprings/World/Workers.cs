using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>The people she can hire, and the rocker box they work with her. Wages are explained in docs/PRICES-1848.md.</summary>
public static class Workers
{
    /// <param name="ExtraLoads">Loads added to a session, on top of what she can manage alone.</param>
    /// <param name="Yield">How much of the gold is saved, in percent.</param>
    public sealed record Worker(string Id, string Name, int WageCents, int ExtraLoads, int Yield, string Him, string About, string Greeting, string Talk,
        string Thanks, string Meal, string Devoted)
    {
        /// <summary>Everything this partner says aloud, in the order two of them can follow each other, with each recording.</summary>
        public (string Line, string File)[] Lines => Id == "mabel" ? Own.Concat(Skimming.MabelLines).ToArray() : Own;

        private (string Line, string File)[] Own => new[]
        {
            (Greeting, $"{Id}-hire"), (Talk, $"{Id}-talk"), (Thanks, $"{Id}-dime"), (Meal, $"{Id}-meal"), (Devoted, $"{Id}-top"),
        };

        /// <summary>One of their lines as the game writes it.</summary>
        public string Says(string line) => $"{Name} says, \"{line}\"";
    }

    public static readonly Worker[] All =
    {
        new("toby", "Toby Finch", 40, 4, 80, "him", "An eager young farmhand. He works cheap and fast, but spills some gold until he learns.",
            "Reckon I can do that!", "I left a farm back home. Say, do you think there's a nugget out here as big as my fist?",
            "For me? Thank you kindly!", "Hot food! I could eat the plate, too.", "I'd follow you anywhere. I mean it."),
        new("silas", "Silas Hartwell", 100, 2, 120, "him", "A gruff old placer miner. He is slow and dear, but hardly loses a flake.",
            "Slow water and patience. That's how it's done.", "Folks did this better in the old days. Here, let me show you how to set that box.",
            "Hmph. Fair is fair. Obliged.", "Well, it ain't burnt. That'll do.", "Where you go, I go. Don't make a fuss about it."),
        new("mabel", "Mabel Ames", 75, 4, 115, "her", "A widow with a sharp eye at cleanup, honest to the penny. She is at her best running a rocker box.",
            "Count it twice.", "I kept my husband's accounts for years, and never lost a cent.",
            "That's honest of you. I'll remember it.", "That's kind. It's been a while since anyone bought me supper.",
            "You've dealt square with me. I'd follow you anywhere."),
        new("corbin", "Corbin Pratt", 60, 5, 105, "him", "A smooth talker with quick hands. He works fast, but watch your count.",
            "You won't find a quicker pair of hands, friend.", "I've worked creeks from here to Georgia, and never had a boss as sharp as you.",
            "Why, that's mighty generous.", "A man could get used to this.", "Boss, I believe I'd walk the straight road for you."),
    };

    public const int ShareCents = 10, RichCleanupGrains = 40, RockerLevel = 5, MaxLoyalty = 12;

    private static int Loyalty(Character c, Worker w) => c.Workers.TryGetValue(w.Id, out var r) ? r.Loyalty : 0;

    /// <summary>What to say after loyalty grows. The top step is told only once.</summary>
    public static string News(Character c, Worker w)
    {
        if (Loyalty(c, w) < MaxLoyalty) return LoyaltyWords(c, w);
        var r = Record(c, w.Id);
        if (r.MaxLoyaltyHeard) return "";
        r.MaxLoyaltyHeard = true;
        return $"{LoyaltyWords(c, w)} {w.Says(w.Devoted)}";
    }

    /// <summary>True if what is about to be said is the one-time top loyalty news, which gets the goal chime.</summary>
    public static bool IsTopNews(string said) => said.Contains("would follow you anywhere");

    /// <summary>For menus and the workers list: quiet about the top step once she has heard it.</summary>
    public static string Standing(Character c, Worker w) =>
        Loyalty(c, w) >= MaxLoyalty && Record(c, w.Id).MaxLoyaltyHeard ? "Loyalty is at its highest." : LoyaltyWords(c, w);

    public static Worker? Hired(Character c) => c.HiredDay == c.Day ? All.FirstOrDefault(w => w.Id == c.HiredWorker) : null;

    public static WorkerRecord Record(Character c, string id)
    {
        if (!c.Workers.TryGetValue(id, out var r)) c.Workers[id] = r = new WorkerRecord();
        return r;
    }

    public static string LoyaltyWords(Character c, Worker w)
    {
        int n = c.Workers.TryGetValue(w.Id, out var r) ? r.Loyalty : 0;
        return n >= MaxLoyalty ? $"{w.Name} would follow you anywhere."
            : n >= 6 ? $"{w.Name} likes working for you."
            : n >= 2 ? $"{w.Name} seems pleased with you."
            : $"{w.Name} is still sizing you up.";
    }

    public static string Describe(Character c, Worker w)
    {
        int days = c.Workers.TryGetValue(w.Id, out var r) ? r.DaysWorked : 0;
        var worked = days == 0 ? "Has not worked for you yet." : $"Has worked {Say.Count(days, "day")} for you.";
        var today = Hired(c)?.Id == w.Id ? " Working with you today." : "";
        if (c.Workers.TryGetValue(w.Id, out var gone) && gone.Fired) return $"{w.Name}. You let him go for skimming.";
        return $"{w.Name}. {w.About} Wage {Opening.OpeningContent.SpokenMoney(World.News.Cost(c, w.WageCents))} a day. {worked}{today} {Standing(c, w)}";
    }

    /// <summary>How to hire, said from the workers list, which only tells about them.</summary>
    public static string HowToHire(Character c, Worker w)
    {
        if (Record(c, w.Id).Fired) return "He will not work for you again.";
        if (Hired(c) is { } today)
            return today.Id == w.Id ? "Already paid for today." : $"{today.Name} is working with you today. You can hire again tomorrow.";
        if (!HasRocker(c))
            return Rules.PanningLevel(c) < RockerLevel
                ? $"To hire, you need a rocker box. Hattie Mercer's general store sells one once you reach panning level {RockerLevel}."
                : "To hire, first buy a rocker box at Hattie Mercer's general store.";
        return "To hire, go into the creek, choose Hire a partner for the day, and pick a name.";
    }

    public static string Hire(Character c, Worker w)
    {
        if (Record(c, w.Id).Fired) return $"You let {w.Name} go.";
        if (Hired(c) is { } already) return $"{already.Name} is already working with you today.";
        int wage = World.News.Cost(c, w.WageCents);
        if (c.MoneyCents < wage) return $"You can't pay {w.Name} today. The wage is {Opening.OpeningContent.SpokenMoney(wage)}.";
        c.MoneyCents -= wage;
        c.HiredWorker = w.Id;
        c.HiredDay = c.Day;
        c.CanShare = false;
        if (c.SessionRockerLeft > 0) c.SessionRockerLeft += w.ExtraLoads; // hired part way through a session
        var r = Record(c, w.Id);
        r.DaysWorked++;
        r.Loyalty++; // paid fairly and on time
        var top = r.Loyalty >= MaxLoyalty ? " " + News(c, w) : "";
        return $"You pay {w.Name} {Opening.OpeningContent.SpokenMoney(wage)} for the day. {w.Says(w.Greeting)}{top}".TrimEnd();
    }

    public static string TalkWith(Character c, Worker w)
    {
        var r = Record(c, w.Id);
        if (r.TalkedDay != c.Day)
        {
            r.TalkedDay = c.Day;
            r.Loyalty += c.Stats.Values[3] >= 7 ? 2 : 1;
            Rules.AddEffort(c, 3, 1);
        }
        return $"{w.Says(w.Talk)} {News(c, w)}".TrimEnd();
    }

    public static string Share(Character c, Worker w)
    {
        if (!c.CanShare) return "There is nothing to share just now.";
        if (c.MoneyCents < ShareCents) return "You don't have a dime to spare.";
        c.MoneyCents -= ShareCents;
        c.CanShare = false;
        Record(c, w.Id).Loyalty += 2;
        return $"You give {w.Name} a dime for the good cleanup. {w.Says(w.Thanks)} {News(c, w)}".TrimEnd();
    }

    public static bool CanFeed(Character c) => Hired(c) is { } w && Record(c, w.Id).FedDay != c.Day;

    /// <summary>A meal bought for today's partner, once a day. Hen's better meal earns more loyalty.</summary>
    public static string Feed(Character c, bool goose)
    {
        if (Hired(c) is not { } w || !CanFeed(c)) return "There is nobody to feed just now.";
        int cents = World.News.Cost(c, goose ? Rules.GooseMealCents : Rules.MealCents);
        if (c.MoneyCents < cents) return $"You can't afford a meal for {w.Name}.";
        c.MoneyCents -= cents;
        var r = Record(c, w.Id);
        r.FedDay = c.Day;
        r.Loyalty += goose ? 2 : 1;
        return $"You buy {w.Name} {(goose ? "a hearty meal" : "a hot meal")} for {Opening.OpeningContent.SpokenMoney(cents)}. {w.Says(w.Meal)} {News(c, w)}".TrimEnd();
    }

    // ---- The rocker box

    public static bool HasRocker(Character c) => Gear.Has(c, Gear.RockerBox);

    public static int Loads(Character c) => Math.Max(3, Rules.PansPerSession(c) - 1) + (Hired(c)?.ExtraLoads ?? 0);

    /// <summary>The gold one load of gravel leaves behind the riffles, often none.</summary>
    public static int Load(Character c, Random rng)
    {
        if (rng.Next(100) >= 75) return 0;
        int grains = 4 + rng.Next(0, 11);
        var w = Hired(c);
        if (w == null) return grains;
        var r = Record(c, w.Id);
        int yield = w.Yield + (w.Id == "toby" ? Math.Min(20, 5 * (r.DaysWorked - 1)) : 0) + (r.Loyalty >= 6 ? 10 : 0);
        return Math.Max(1, grains * yield / 100);
    }

    /// <summary>Washes out the box: gold goes to her poke, and what won't fit stays at the creek.</summary>
    public static string CleanUp(Character c, bool autoShare = false, List<string>? voices = null, bool skimming = false, Random? rng = null)
    {
        int grains = c.RockerGrains;
        c.RockerGrains = 0;
        if (grains <= 0) return "You clean out the box, and find no gold behind the riffles.";
        bool corbin = skimming && Hired(c)?.Id == Skimming.Corbin;
        if (corbin) grains = Skimming.Take(c, grains, rng ?? Random.Shared);
        int kept = Math.Min(grains, Math.Max(0, Rules.PokeRoom(c)));
        int before = c.GoldGrains;
        Rules.AddGreedy(c, kept);
        var bags = Rules.BagNews(c, before);
        c.LeftInCreek = Math.Min(Rules.MaxLeftInCreek, c.LeftInCreek + grains - kept);
        var text = $"At cleanup you find {Rules.SpokenGold(grains)} behind the riffles.{bags}";
        if (kept < grains) text += " Your poke can't hold it all, so some stays at the creek for you to gather later.";
        if (corbin && c.Skimmed > 0 && Rules.PanningLevel(c) >= Skimming.SharpEyeLevel)
            text += $" That's light, {c.Name.Split(' ')[0]}.";
        if (Hired(c) is { } w && grains >= RichCleanupGrains)
        {
            c.CanShare = true;
            if (!autoShare) text += $" It is a good cleanup. You could share a little with {w.Name}.";
            else if (c.MoneyCents >= ShareCents)
            {
                // No words for the screen reader: the coins are heard, and the partner's thanks if voices are on.
                // Only the one-time top loyalty news is read out.
                var said = Share(c, w);
                voices?.Add($"{w.Id}-dime");
                if (IsTopNews(said))
                {
                    text += " " + LoyaltyWords(c, w);
                    voices?.Add($"{w.Id}-top");
                }
            }
            else c.CanShare = false;
        }
        return text;
    }
}
