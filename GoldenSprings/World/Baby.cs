using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Looking after the baby: feeding, diapers, baths and washing. It is gentle on purpose. Widow Bell minds the baby
/// while she works, so nothing bad ever happens to a baby who has to wait.
/// </summary>
public static class Baby
{
    public const int SoapCents = 6, WashesPerCake = 5, Diapers = 12, CradleLogs = 2;
    public const int FeedEvery = 240, ChangeEvery = 180, BathEveryDays = 3;

    public static bool Applies(Character c) => c.BabyBorn || Family.Expecting(c);

    public static string Name(Character c) => c.BabyIsGirl ? "your daughter" : "your son";
    private static string She(Character c) => c.BabyIsGirl ? "She" : "He";
    private static string Her(Character c) => c.BabyIsGirl ? "her" : "him";

    public static bool HasSupplies(Character c) => c.HadBabySupplies ||
        new[] { Gear.DiaperCloth, Gear.DiaperPins, Gear.WashTub }.All(id => Storage.Owns(c, id)) && c.SoapWashes > 0;

    private static int Now(Character c) => (c.Day - 1) * 1440 + Rules.MinuteOfDay(c);
    public static bool Hungry(Character c) => Now(c) - c.BabyFedAt >= FeedEvery;
    public static bool Wet(Character c) => Now(c) - c.BabyChangedAt >= ChangeEvery;
    public static bool NeedsBath(Character c) => c.Day - c.BabyBathDay >= BathEveryDays;
    public static bool Crying(Character c) => Hungry(c) || Wet(c);
    public static int CleanDiapers(Character c) => Storage.Owns(c, Gear.DiaperCloth) ? Diapers - c.DirtyDiapers : 0;

    /// <summary>How the baby is, and what is in the basket.</summary>
    public static string Check(Character c)
    {
        var how = new List<string>();
        if (Hungry(c)) how.Add("hungry");
        if (Wet(c)) how.Add("wet");
        if (NeedsBath(c)) how.Add("ready for a bath");
        var said = how.Count == 0 ? $"{She(c)} is fed, dry and clean." : $"{She(c)} is {string.Join(", and ", how)}.";
        if (!Storage.Owns(c, Gear.DiaperCloth)) return said + " You have no diaper cloth. Hattie sells it.";
        return $"{said} Clean diapers: {CleanDiapers(c)}. Waiting to be washed: {c.DirtyDiapers}.";
    }

    /// <summary>Lets game time pass while she does something. Returns anything the clock had to say.</summary>
    private static string Spend(Character c, int minutes)
    {
        var passed = new List<string>();
        for (int i = 0; i < minutes * Rules.SecondsPerDay / 960; i++)
            if (Rules.PassASecond(c) is { Length: > 0 } note) passed.Add(note);
        return passed.Count > 0 ? " " + string.Join(" ", passed) : "";
    }

    public static string Nurse(Character c)
    {
        if (!Hungry(c)) return $"{She(c)} turns {(c.BabyIsGirl ? "her" : "his")} head away. Not hungry yet.";
        var passed = Spend(c, 20);
        c.BabyFedAt = Now(c);
        return $"You settle down and nurse {Name(c)} until the little eyes close.{passed}";
    }

    public static string Change(Character c)
    {
        if (!Wet(c)) return $"{She(c)} is still dry.";
        if (!Storage.Owns(c, Gear.DiaperCloth)) return "You have no diaper cloth. Hattie sells it at the general store.";
        if (!Storage.Owns(c, Gear.DiaperPins)) return "You need a paper of pins to fasten a diaper. Hattie sells them.";
        if (CleanDiapers(c) <= 0) return "Every diaper is waiting to be washed.";
        var passed = Spend(c, 10);
        c.BabyChangedAt = Now(c);
        c.DirtyDiapers++;
        return $"You fold a clean diaper, pin it snug, and {Name(c)} kicks happily. Clean diapers left: {CleanDiapers(c)}.{passed}";
    }

    private static string Cannot(Character c, string what) =>
        !Storage.Owns(c, Gear.WashTub) ? $"You need a wash tub to {what}. Hattie sells one."
        : c.SoapWashes <= 0 ? $"You need a cake of soap to {what}. Hattie sells it." : "";

    public static bool CanWash(Character c) => Cannot(c, "") == "";

    public static string Bathe(Character c)
    {
        if (Cannot(c, "give a bath") is { Length: > 0 } no) return no;
        if (!NeedsBath(c)) return $"{She(c)} is still clean.";
        var passed = Spend(c, 30);
        c.BabyBathDay = c.Day;
        c.SoapWashes--;
        return $"You warm a kettle, test the water with your elbow, and bathe {Name(c)} in the tub. {She(c)} splashes you. {SoapLeft(c)}{passed}";
    }

    public static string Wash(Character c)
    {
        if (c.DirtyDiapers == 0) return "There are no diapers to wash.";
        if (Cannot(c, "wash diapers") is { Length: > 0 } no) return no;
        int n = c.DirtyDiapers;
        var passed = Spend(c, 60);
        c.DirtyDiapers = 0;
        c.SoapWashes--;
        c.Fatigue = Math.Min(100, c.Fatigue + 10);
        return $"You haul water from the creek, scrub {Say.Count(n, "diaper")}, and hang {(n == 1 ? "it" : "them")} on the line. {SoapLeft(c)}{passed}";
    }

    private static string SoapLeft(Character c) =>
        c.SoapWashes == 0 ? "That was the last of your soap." : (c.SoapWashes == 1 ? "Your soap is good for 1 more wash." : $"Your soap is good for {c.SoapWashes} more washes.");

    public static string Rock(Character c)
    {
        var passed = Spend(c, 10);
        var where = c.HasCradle ? $"You lay {Name(c)} in the cradle and rock it with your foot, humming." : $"You walk the floor with {Name(c)} on your shoulder, humming.";
        var then = Crying(c) ? $"{She(c)} quiets for a moment, then fusses again. Something is still wanted." : $"Soon {She(c).ToLowerInvariant()} is sound asleep.";
        return $"{where} {then}{passed}";
    }

    public static string CradleBlocker(Character c) =>
        !c.HasCabin ? "You need a cabin to keep a cradle in." :
        c.CabinLogs < CradleLogs ? $"A cradle takes {Say.Count(CradleLogs, "log")}, and you have {c.CabinLogs} stacked." : "";

    public static string BuildCradle(Character c)
    {
        if (CradleBlocker(c) is { Length: > 0 } no) return no;
        c.CabinLogs -= CradleLogs;
        c.HasCradle = true;
        var passed = Spend(c, 120);
        c.Fatigue = Math.Min(100, c.Fatigue + 15);
        return $"You split thin boards, peg them together and set them on two curved rockers. You have a cradle for the baby.{passed}";
    }
}
