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
        new($"Golden Springs: From Gold to the Stars. The year is {Year}. Press Enter to continue, R to hear a line again, or Escape to skip.", "opening-music"),
        new("In January, a carpenter named James Marshall noticed shining flecks in the water at Sutter's Mill, in California."),
        new("In February, a treaty ended the war with Mexico, and California became part of the United States."),
        new("News of gold travels slowly, by letter, by ship, and by word of mouth. Most of the country has not heard of it yet."),
        new("Far from California, a creek winds out of the hills past a small town called Golden Springs. People have found a few flecks in its sand, enough to give the town its name, but no one has made a living from it.", "creek"),
    };

    public static readonly List<Reason> Reasons = new()
    {
        new("fresh-start", "Looking for work and a fresh start",
            "Work back home dried up, and there was nothing to keep you there.",
            "Work back home dried up, and there was nothing to keep you there.",
            1000),
        new("no-room", "No room left on the family farm",
            "The farm will pass to your brother, and the only place left for you was a marriage you didn't want.",
            "The farm will pass to your eldest brother, and there was no living left in it for you.",
            800),
        new("gold-rumor", "Chasing word of gold",
            "A traveler passing through told stories of gold found in creeks, and you couldn't stop thinking about it.",
            "A traveler passing through told stories of gold found in creeks, and you couldn't stop thinking about it.",
            1000),
        new("disaster", "Starting over after a disaster",
            "A fire took the house and nearly everything in it. You left with what you could carry.",
            "A fire took the house and nearly everything in it. You left with what you could carry.",
            100),
        new("with-child", "Leaving with a child",
            "You are expecting a baby and have no husband, and your family turned you out. You took the child's future with you and walked away.",
            "You are a young widower with a small child, and with no one left to help raise the little one, you took the road.",
            500,
            WithChild: true,
            Note: "A note on the times: in 1848, a woman with a child and no husband was shunned by most of society, and a widower raising a small child alone was very rare."),
    };

    public static string ReasonText(Reason r, Gender gender) => gender == Gender.Female ? r.Female : r.Male;

    public static string Money(int cents) => $"${cents / 100}.{cents % 100:00}";

    public static List<Line> Arrival(Character c, Reason r)
    {
        var lines = new List<Line>
        {
            new(ReasonText(r, c.Gender)),
        };
        if (r.Note != null) lines.Add(new(r.Note));
        lines.Add(new($"You have {Money(r.Cents)} in your pocket."));
        lines.Add(new("The road ends at the edge of Golden Springs. Past the last few buildings, you can hear the creek.", "creek"));
        lines.Add(new("An old-timer crouches at the water's edge, swirling a flat iron pan. Seeing you, the old-timer waves you over."));
        return lines;
    }

    public const string LessonPrompt =
        "The old-timer offers to show you how to pan for gold. Press Y to learn, or N or Escape if you already know how.";

    public const string LessonYes =
        "The old-timer shows you how to tilt the pan, let the creek carry the sand away, and watch for what stays behind. You learn panning.";

    public const string LessonNo =
        "You nod to the old-timer and head for the creek on your own. You already know how to pan.";

    public const string Ending =
        "Press Enter to begin.";
}
