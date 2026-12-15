using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// A light-fingered partner. Corbin may keep a little of the cleanup. Nobody is falsely accused: she needs a second count
/// to prove it, warns him the first time and lets him go the second. A setting turns it all off.
/// </summary>
public static class Skimming
{
    public const string Corbin = "corbin";
    public const int MabelCountCents = 25, SharpEyeLevel = 10;

    public const string MabelCounts = "Hand it here, sugar. Let Mabel count it.";
    public const string MabelShort = "It's light. Somebody's had his fingers in your gold.";
    public const string MabelFair = "Every grain's right where it ought to be.";

    /// <summary>What Mabel says when she is paid to count, each with its recording.</summary>
    public static (string Line, string File)[] MabelLines =>
        new[] { (MabelCounts, "mabel-count"), (MabelShort, "mabel-short"), (MabelFair, "mabel-fair") };

    /// <summary>Takes his share out of a cleanup, if he is going to, and returns what is left to count.</summary>
    public static int Take(Character c, int grains, Random rng)
    {
        c.Skimmed = 0;
        c.SkimDay = c.Day;
        c.SkimProof = c.SkimCounted = false;
        if (grains < 20) return grains;
        int chance = Workers.Record(c, Corbin).Caught > 0 ? 25 : 50;
        if (rng.Next(100) >= chance) return grains;
        c.Skimmed = Math.Max(2, grains * rng.Next(10, 21) / 100);
        return grains - c.Skimmed;
    }

    /// <summary>True when there is a cleanup of today's that she can still ask about.</summary>
    public static bool Open(Character c) => Workers.Hired(c)?.Id == Corbin && c.SkimDay == c.Day;

    public static string CountAgain(Character c, Random? rng = null)
    {
        c.SkimCounted = true;
        int chance = Math.Clamp(15 + 5 * Rules.Effective(c).Wits, 10, 90);
        if (c.Skimmed > 0 && (rng ?? Random.Shared).Next(100) < chance)
        {
            c.SkimProof = true;
            return $"You count it over, grain by grain. It comes up short by {Rules.SpokenGold(c.Skimmed)}. Now you have proof.";
        }
        return "You count it over, and you can't find anything wrong.";
    }

    public static string AskMabel(Character c)
    {
        int fee = News.Cost(c, MabelCountCents);
        if (c.MoneyCents < fee) return "You can't pay Mabel to count it just now.";
        c.MoneyCents -= fee;
        c.SkimCounted = true;
        c.SkimProof = c.Skimmed > 0;
        var mabel = Workers.All.First(w => w.Id == "mabel");
        var found = c.Skimmed > 0
            ? $"{mabel.Says(MabelShort)} She finds it short by {Rules.SpokenGold(c.Skimmed)}. Now you have proof."
            : mabel.Says(MabelFair);
        return $"You pay Mabel Ames {fee} cents. {mabel.Says(MabelCounts)} {found}";
    }

    public static string Accuse(Character c)
    {
        var w = Workers.All.First(x => x.Id == Corbin);
        var r = Workers.Record(c, Corbin);
        c.SkimDay = 0;
        if (!c.SkimProof)
        {
            r.Loyalty = Math.Max(0, r.Loyalty - 3);
            return "You accuse Corbin without proof. He turns out his pockets, stiff and hurt. He thinks less of you now.";
        }
        c.SkimProof = false;
        int back = Math.Min(c.Skimmed, Math.Max(0, Rules.PokeRoom(c)));
        int before = c.GoldGrains;
        Rules.AddGreedy(c, back);
        var bags = Rules.BagNews(c, before);
        c.LeftInCreek = Math.Min(Rules.MaxLeftInCreek, c.LeftInCreek + c.Skimmed - back);
        c.Skimmed = 0;
        r.Caught++;
        if (r.Caught == 1) return "You show Corbin the count. He hands the gold back, and you warn him that there will be no second chance." + bags;
        r.Fired = true;
        c.HiredWorker = "";
        c.CanShare = false;
        foreach (var (id, other) in c.Workers)
            if (id != Corbin) other.Loyalty++;
        return $"You show {w.Name} the count. He hands the gold back, and you let him go. He leaves without a word, and the town will hear of it." + bags;
    }
}
