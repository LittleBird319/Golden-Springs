namespace GoldenSprings.World;

/// <summary>
/// The lines Dusty, Tom and Hen have recordings for. When the game is about to say one of these, it plays the recording
/// instead and speaks only what comes after it. See docs/DUSTY-LINES.md and docs/TOM-LINES.md.
/// </summary>
public static class VoiceLines
{
    public const string DustyAxeLesson = "Grab the handle low, kid, and let the weight of the head do the work. You're not fighting the tree. You're just asking it to move.";
    public const string DustyAxeHit = "There! You heard that? That's wood saying yes. Do it again.";
    public const string DustyAxeMiss = "Whiff. Happens to the best of us. Breathe, set your feet, swing again.";
    public const string DustySawmill = "That's all I know about timber. Tom Ashby at the sawmill knows the rest, and he'll tell you slow enough to remember it.";
    public const string DustyGoose = "Hungry for news as much as supper? Hen Pike runs the Golden Goose. Preacher's wife. Whatever you do in this town, she'll have it told by suppertime.";
    public const string TomLogs = "Good timber. Sound all the way through. I'll give you a fair price, and I'll count it twice.";

    public const string HenIntro = "Oh, mercy! A new face! Sit yourself down, honey. I'm Henrietta Pike, but everybody calls me Hen.";
    public const string HenBack = "Well, look what the creek washed up! Come in, come in.";
    public const string HenMeal = "Eat it while it's hot. And while you chew, I'll talk.";
    public const string HenBroke = "Oh, mercy, your pockets are as empty as a Monday church. Come back when they jingle.";
    public const string HenNugget = "I heard you pulled a nugget out of that creek! No, don't ask me who told.";
    public const string HenRough = "Word is you slept by the creek. Honey, the frogs don't even like it out there.";
    public const string HenEzra = "Now, I shouldn't be telling you this, but Ezra Penny weighs his own breakfast. Twice!";

    private static readonly (string Text, string File)[] All =
    {
        ("Belly rumbling like a dry creek bed, eh? Widow Bell keeps a table at the boarding house, just up the road. Plain food, hot and cheap. Tell her Dusty sent you, and she'll still charge you.", "dusty-boarding"),
        ("That dust won't spend itself, kid. Ezra Penny weighs gold at the assayer's office. He weighs it twice and trusts nobody, but he pays fair.", "dusty-assayer"),
        ("Need a pan of your own, or boots that don't leak? Hattie Mercer runs the general store. She'll call you sugar and sell you the moon if you let her.", "dusty-store"),
        ("I've told you all I know, kid. Creek was better in my day.", "dusty-grumble-1"),
        ("Hm. Gold's heavy. It stays put till you stop paying attention.", "dusty-grumble-2"),
        ("Fill your belly, empty your poke, and keep your eyes on the pan.", "dusty-grumble-3"),
        ("The bend drops the heavy flecks. The gravel bar's the richest water on the creek, but it'll wear you to the bone. Eat before you try it.", "dusty-bend"),
        ("Sharp eyes find gold. Dull ones find sand. Same pan, same creek. Funny how that works.", "dusty-wits"),
        ("Know what separates a panner from a miner, kid? Ground of your own. Ezra Penny at the assayer's office will sell you a claim on the creek, once he's seen you're serious.", "dusty-claim"),
        (DustyAxeLesson, "dusty-axe-lesson"),
        (DustyAxeHit, "dusty-axe-hit"),
        (DustyAxeMiss, "dusty-axe-miss"),
        (DustySawmill, "dusty-tom"),
        (DustyGoose, "dusty-goose"),
        ("Tom Ashby. I run the mill. Everything here is counted in boards, so if you want to know what something's worth, ask me how many.", "tom-intro"),
        ("Let the axe do the work. You're not mad at the tree. Listen to the wood, and it'll tell you when it's ready.", "tom-axe"),
        ("See this finger? Or what's left of it? Short lesson, that was. Keep your hands where the axe isn't.", "tom-finger"),
        (TomLogs, "tom-logs"),
        ("Measure twice, and then once more for luck.", "tom-luck"),
        ("Dusty tells you I'm slow, does he? That man talks more than he digs.", "tom-dusty"),
        (HenIntro, "hen-intro"),
        (HenBack, "hen-back"),
        (HenMeal, "hen-meal"),
        (HenBroke, "hen-broke"),
        (HenNugget, "hen-nugget"),
        (HenRough, "hen-rough"),
        (HenEzra, "hen-ezra"),
    };

    /// <summary>The sound file for a recorded line, or null if there is none.</summary>
    public static string? FileFor(string line) => All.FirstOrDefault(l => l.Text == line).File;

    /// <summary>
    /// If the text begins with a recorded line, returns that recording and whatever the game still has to say after it.
    /// Otherwise the file is null and the whole text comes back.
    /// </summary>
    public static (string? File, string Remainder) Split(string text)
    {
        foreach (var (line, file) in All)
            if (text.StartsWith(line, StringComparison.Ordinal))
                return (file, text.Substring(line.Length).Trim());
        return (null, text);
    }
}
