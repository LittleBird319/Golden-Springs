using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Sewing for money. Anyone may learn it. Women sew shirts and linens; men stitch sturdy goods. The pay, levels and
/// boost are the same. Men sewing for pay is the creator's creative license (see the help file).
/// </summary>
public static class Sewing
{
    public sealed record Job(string ForWomen, string ForMen, int Level, int ClothYards, int PayCents, int Minutes, int Points, int Yards)
    {
        public string Name(Character c) => c.Gender == Gender.Female ? ForWomen : ForMen;
    }

    public static readonly Job[] Jobs =
    {
        new("Mend a miner's shirt", "Patch a miner's tent", 1, 0, 6, 60, 1, 15),
        new("Hem a stack of kerchiefs", "Stitch canvas gold pokes", 2, 2, 22, 90, 2, 40),
        new("Sew a man's shirt", "Make a wagon cover's worth of seams", 3, 5, 50, 180, 4, 100),
    };

    public const int PointsPerLevel = 15, TiredAt = 90, GownCents = 30;

    /// <summary>A bolt of sewing cloth, in yards. Hem a stack of kerchiefs takes 2, a man's shirt 5.</summary>
    public const int BoltYards = 10;
    public const int SpoolYards = 200, GownYards = 60, KitNeedles = 5, PaperNeedles = 5, NeedleBreaksOneIn = 12;

    public static int Level(Character c) => 1 + c.SewingPoints / PointsPerLevel;
    public static int Boost(Character c) => Math.Min(25, 5 * (Level(c) - 1));
    public static bool AutoUnlocked(Character c) => Boost(c) >= 25;
    public static bool HasKit(Character c) => Storage.Owns(c, Gear.SewingKit);

    public static int Pay(Character c, Job job) => (News.Cost(c, job.PayCents) * (100 + Boost(c)) + 50) / 100;

    public static string Blocker(Character c, Job job) =>
        !HasKit(c) ? "You need a needle, thread and thimble. Hattie sells them."
        : Short(c, job.Yards) is { Length: > 0 } out_ ? out_
        : Level(c) < job.Level ? $"That takes sewing level {job.Level}."
        : c.ClothYards < job.ClothYards ? $"That takes {Say.Count(job.ClothYards, "yard")} of cloth, and you have {Say.Count(c.ClothYards, "yard")}. Hattie sells it by the bolt at the general store."
        : c.Fatigue >= TiredAt ? "You are too tired to thread a needle."
        : c.SleepPending ? "It is too late to sew." : "";

    /// <summary>Why she can't sew for want of a needle or thread, or nothing.</summary>
    private static string Short(Character c, int yards) =>
        c.Needles <= 0 ? "Your last needle is broken. Hattie sells them by the paper."
        : c.ThreadYards < yards ? $"That takes {Say.Count(yards, "yard")} of thread, and you have {Say.Count(c.ThreadYards, "yard")}. Hattie sells spools."
        : "";

    /// <summary>Uses up the thread, and now and then snaps a needle.</summary>
    private static string Wear(Character c, int yards, Random rng)
    {
        c.ThreadYards -= yards;
        if (rng.Next(NeedleBreaksOneIn) != 0) return "";
        c.Needles--;
        return c.Needles > 0 ? $" A needle snaps. You have {Say.Count(c.Needles, "needle")} left." : " Your last needle snaps. You will need more from Hattie.";
    }

    /// <summary>One piece, start to finish: cloth bought, time passed, pay in hand.</summary>
    public static string Do(Character c, Job job, Random? rng = null)
    {
        if (Blocker(c, job) is { Length: > 0 } no) return no;
        int level = Level(c), pay = Pay(c, job);
        c.ClothYards -= job.ClothYards;
        c.MoneyCents += pay;
        c.SewingPoints += job.Points;
        c.PiecesSewn++;
        c.Fatigue = Math.Min(100, c.Fatigue + 3 + job.Level);
        var broke = Wear(c, job.Yards, rng ?? Random.Shared);
        var passed = Chores.Pass(c, job.Minutes);
        var said = $"{job.Name(c)}: done. You are paid {Chores.Money(pay)}." + (c.ClothYards == 0 && job.ClothYards > 0 ? " That was the last of your cloth." : "");
        return said + broke + LevelNews(c, level) + passed;
    }

    private static string LevelNews(Character c, int before)
    {
        int now = Level(c);
        if (now == before) return "";
        var said = $" Your sewing is now level {now}.";
        if (now <= 6) said += Boost(c) >= 25
            ? " Your sewing boost has reached 25 percent, and you have unlocked auto sew."
            : $" Your sewing boost is now {Boost(c)} percent.";
        return said;
    }

    /// <summary>Auto sew: the best piece she can make, again and again, until tired or late.</summary>
    public static string Auto(Character c)
    {
        int pieces = 0, before = c.MoneyCents, level = Level(c);
        while (true)
        {
            var job = Jobs.LastOrDefault(j => Blocker(c, j) == "");
            // Stop in time for bed rather than sewing into the night.
            if (job == null || Rules.MinuteOfDay(c) + job.Minutes >= 21 * 60) break;
            Do(c, job);
            pieces++;
        }
        if (pieces == 0) return Blocker(c, Jobs[0]) is { Length: > 0 } why ? why : "It is too near bedtime to start a piece.";
        return $"You sew {Say.Count(pieces, "piece")} and earn {Chores.Money(c.MoneyCents - before)}.{LevelNews(c, level)}";
    }

    public static string Gown(Character c)
    {
        if (!HasKit(c)) return "You need a needle, thread and thimble. Hattie sells them.";
        if (c.Flannel <= 0) return "You need flannel for a gown. Hattie sells it at the general store.";
        if (Short(c, GownYards) is { Length: > 0 } no) return no;
        if (c.SleepPending) return "It is too late to sew.";
        c.Flannel--;
        c.HasBabyClothes = true;
        c.SewingPoints += 2;
        c.PiecesSewn++;
        var broke = Wear(c, GownYards, Random.Shared);
        var passed = Chores.Pass(c, 120);
        return "You cut soft flannel and sew a little gown, with room to grow." + broke + passed;
    }

    public static string Status(Character c) =>
        $"Sewing, level {Level(c)}. Boost {Boost(c)} percent. You have finished {Say.Count(c.PiecesSewn, "piece")}. You have {Say.Count(c.ThreadYards, "yard")} of thread, {Say.Count(c.Needles, "needle")} and {Say.Count(c.ClothYards, "yard")} of cloth.";
}
