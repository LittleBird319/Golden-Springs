using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Sewing for money. Anyone may learn it. Women sew shirts and linens; men stitch sturdy goods. The pay, levels and
/// boost are the same. Men sewing for pay is the creator's creative license (see the help file).
/// </summary>
public static class Sewing
{
    public sealed record Job(string ForWomen, string ForMen, int Level, int MaterialCents, int PayCents, int Minutes, int Points)
    {
        public string Name(Character c) => c.Gender == Gender.Female ? ForWomen : ForMen;
    }

    public static readonly Job[] Jobs =
    {
        new("Mend a miner's shirt", "Patch a miner's tent", 1, 0, 6, 60, 1),
        new("Hem a stack of kerchiefs", "Stitch canvas gold pokes", 2, 8, 22, 90, 2),
        new("Sew a man's shirt", "Make a wagon cover's worth of seams", 3, 20, 50, 180, 4),
    };

    public const int PointsPerLevel = 15, TiredAt = 90, GownCents = 30;

    public static int Level(Character c) => 1 + c.SewingPoints / PointsPerLevel;
    public static int Boost(Character c) => Math.Min(25, 5 * (Level(c) - 1));
    public static bool AutoUnlocked(Character c) => Boost(c) >= 25;
    public static bool HasKit(Character c) => Storage.Owns(c, Gear.SewingKit);

    public static int Pay(Character c, Job job) => (News.Cost(c, job.PayCents) * (100 + Boost(c)) + 50) / 100;
    public static int Materials(Character c, Job job) => job.MaterialCents == 0 ? 0 : News.Cost(c, job.MaterialCents);

    public static string Blocker(Character c, Job job) =>
        !HasKit(c) ? "You need a needle, thread and thimble. Hattie sells them."
        : Level(c) < job.Level ? $"That takes sewing level {job.Level}."
        : c.MoneyCents < Materials(c, job) ? $"The cloth costs {Chores.Money(Materials(c, job))}, and you don't have it."
        : c.Fatigue >= TiredAt ? "You are too tired to thread a needle."
        : c.SleepPending ? "It is too late to sew." : "";

    /// <summary>One piece, start to finish: cloth bought, time passed, pay in hand.</summary>
    public static string Do(Character c, Job job)
    {
        if (Blocker(c, job) is { Length: > 0 } no) return no;
        int level = Level(c), cost = Materials(c, job), pay = Pay(c, job);
        c.MoneyCents += pay - cost;
        c.SewingPoints += job.Points;
        c.PiecesSewn++;
        c.Fatigue = Math.Min(100, c.Fatigue + 3 + job.Level);
        var passed = Chores.Pass(c, job.Minutes);
        var said = $"{job.Name(c)}: done. You are paid {Chores.Money(pay)}" + (cost > 0 ? $", after {Chores.Money(cost)} for cloth." : ".");
        return said + LevelNews(c, level) + passed;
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
        if (pieces == 0) return "You can't sew any more just now.";
        return $"You sew {Say.Count(pieces, "piece")} and earn {Chores.Money(c.MoneyCents - before)} after cloth.{LevelNews(c, level)}";
    }

    public static string Gown(Character c)
    {
        int cost = News.Cost(c, GownCents);
        if (!HasKit(c)) return "You need a needle, thread and thimble. Hattie sells them.";
        if (c.MoneyCents < cost) return $"Flannel for a gown costs {Chores.Money(cost)}, and you don't have it.";
        if (c.SleepPending) return "It is too late to sew.";
        c.MoneyCents -= cost;
        c.HasBabyClothes = true;
        c.SewingPoints += 2;
        c.PiecesSewn++;
        var passed = Chores.Pass(c, 120);
        return "You cut soft flannel and sew a little gown, with room to grow." + passed;
    }

    public static string Status(Character c) =>
        $"Sewing, level {Level(c)}. Boost {Boost(c)} percent. You have finished {Say.Count(c.PiecesSewn, "piece")}.";
}
