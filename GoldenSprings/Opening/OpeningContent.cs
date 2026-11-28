using GoldenSprings.Characters;

namespace GoldenSprings.Opening;

/// <summary>
/// All the words of the opening sequence, kept in one place so they are easy to edit.
/// The game starts in 1848. Lines may name a sound file in the Sounds folder; if the file
/// isn't there yet, the line is simply spoken without it.
/// </summary>
public static class OpeningContent
{
    public record Line(string Text, string? Sound = null);

    public record Reason(string Id, string Label, string Female, string Male, int Cents, bool WithChild = false, string? Note = null);

    public const string Year = "1848";

    public static List<Line> Intro() => new()
    {
        new($"Golden Springs: From Gold to the Stars. The year is {Year}."),
        new("In January, a carpenter named James Marshall noticed shining flecks in the water at Sutter's Mill, in California."),
        new("In February, a treaty ended the war with Mexico, and California became part of the United States."),
        new("News of gold in California is spreading, and many people are passing through on their way west. A few decide to try their luck closer to home."),
        new("Far from California, a creek winds out of the hills past a small town called Golden Springs. People have found a few flecks in its sand, enough to give the town its name, but no one has made a living from it.", "creek"),
    };

    public static readonly List<Reason> Reasons = new()
    {
        new("fortune", "Seeking a fortune",
            "You heard about gold and came to try your luck, with a little savings in your pocket.",
            "You heard about gold and came to try your luck, with a little savings in your pocket.",
            1500),
        new("no-inheritance", "No inheritance",
            "The family farm will go to your oldest sibling, and your family sent you off with a small sum.",
            "The family farm will go to your oldest sibling, and your family sent you off with a small sum.",
            800),
        new("family-debt", "Family debt",
            "Your family owes more than the farm can pay, so you came to earn money to send home. You have just enough for the trip.",
            "Your family owes more than the farm can pay, so you came to earn money to send home. You have just enough for the trip.",
            300),
        new("hard-times", "Hard times back home",
            "A failed business and a financial panic left almost nothing back home, and you left with a little money.",
            "A failed business and a financial panic left almost nothing back home, and you left with a little money.",
            600),
        new("disaster", "Disaster",
            "A fire took the house and nearly everything in it. You left with what you could carry.",
            "A fire took the house and nearly everything in it. You left with what you could carry.",
            100),
        new("fresh-start", "A fresh start",
            "Home held nothing but hard memories, and you needed a place where no one knew you.",
            "Home held nothing but hard memories, and you needed a place where no one knew you.",
            1000),
        new("with-child", "Leaving with a child",
            "You are expecting a baby and have no husband, and your family turned you out. You took the child's future with you and walked away.",
            "You are a young widower with a small child, and with no one left to help raise the little one, you took the road.",
            500,
            WithChild: true,
            Note: "A note on the times: in 1848, a woman with a child and no husband was shunned by most of society, and a widower raising a small child alone was very rare."),
    };

    public static string ReasonText(Reason r, Gender gender) => gender == Gender.Female ? r.Female : r.Male;

    /// <summary>Money written the way it should be said, because some voices drop the plural from "$5.00".</summary>
    public static string SpokenMoney(int cents)
    {
        int dollars = cents / 100, rest = cents % 100;
        string d = $"{dollars} {(dollars == 1 ? "dollar" : "dollars")}";
        if (rest == 0) return d;
        string c = $"{rest} {(rest == 1 ? "cent" : "cents")}";
        return dollars == 0 ? c : $"{d} and {c}";
    }

    public const string IntroHelp =
        "Press Enter to continue, R to hear this again, Control R to read it in a window, or Escape to skip.";

    public const string ArrivalHelp = "Press Enter to continue.";

    public static List<Line> Arrival(Character c, Reason r)
    {
        var lines = new List<Line>
        {
            new(ReasonText(r, c.Gender)),
        };
        if (r.Note != null) lines.Add(new(r.Note));
        lines.Add(new($"You have {SpokenMoney(r.Cents)} in your pocket."));
        lines.Add(new("The road ends at the edge of Golden Springs. Past the last few buildings, you can hear the creek.", "creek"));
        lines.Add(new("An old prospector, Silas Gray, crouches at the water's edge, swirling a flat iron pan. Everyone calls him Dusty. Seeing you, Dusty waves you over."));
        return lines;
    }

    public const string LessonPrompt =
        "Dusty offers to show you how to pan for gold, and to lend you his spare pan until you can afford your own. Press Y to learn, or N or Escape if you already know how.";

    public const string LessonYes =
        "Dusty mutters that the creek was better in his day, then shows you how to tilt the pan, let the creek carry the sand away, and watch for what stays behind. You learn panning, and you borrow his spare pan.";

    public const string LessonNo =
        "You tell Dusty you already know how to pan. He grumbles, but lends you his spare pan anyway.";

    public const string Ending =
        "An empty leather poke hangs from your belt, for carrying gold dust. Your money stays in your pocket. Press Enter to begin.";
}
