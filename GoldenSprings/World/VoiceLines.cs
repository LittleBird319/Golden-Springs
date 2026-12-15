namespace GoldenSprings.World;

/// <summary>
/// The lines the townspeople have recordings for. When the game is about to say one of these, it plays the recording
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
    public const string TravelerNews = "Have you heard? All San Francisco has gone mad for gold. Men are leaving their shops and ships to come up here. If you need anything, buy it now.";
    public const string HenGold = "Honey, sit down. That traveler wasn't fibbing. They say half of San Francisco is on its way, and flour and shovels are getting scarce. Don't you tell Hattie I said so.";
    public const string HattieGold = "Sugar, I won't fool you. Every wagon that comes up charges me more than the last, with all these gold hunters buying. My prices have to go up.";
    public const string HenBack = "Well, look what the creek washed up! Come in, come in.";
    public const string HenMeal = "Eat it while it's hot. And while you chew, I'll talk.";
    public const string HenBroke = "Oh, mercy, your pockets are as empty as a Monday church. Come back when they jingle.";
    public const string HenNugget = "I heard you pulled a nugget out of that creek! No, don't ask me who told.";
    public const string HenRough = "Word is you slept by the creek. Honey, the frogs don't even like it out there.";
    public const string HenEzra = "Now, I shouldn't be telling you this, but Ezra Penny weighs his own breakfast. Twice!";

    public const string DustyPanBack = "Got yourself a pan of your own, kid? Good. Mine's glad to be home.";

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
        (DustyPanBack, "dusty-pan"),
        ("Tom Ashby. I run the mill. Everything here is counted in boards, so if you want to know what something's worth, ask me how many.", "tom-intro"),
        ("Let the axe do the work. You're not mad at the tree. Listen to the wood, and it'll tell you when it's ready.", "tom-axe"),
        ("See this finger? Or what's left of it? Short lesson, that was. Keep your hands where the axe isn't.", "tom-finger"),
        (TomLogs, "tom-logs"),
        ("Measure twice, and then once more for luck.", "tom-luck"),
        ("Dusty tells you I'm slow, does he? That man talks more than he digs.", "tom-dusty"),
        (TravelerNews, "traveler-news"),
        ("Josiah Pike. I preach on Sundays and wash dishes for Henny the other six. Both are the Lord's work.", "pike-intro"),
        ("When two people are ready, I marry them. I ask only that they be sure, and that there be cake.", "pike-wedding"),
        ("The love of money is a root of all evil. A modest poke of dust is merely practical.", "pike-gold"),
        ("Marriage is like a sluice box. Keep at it daily and the good settles out.", "pike-married"),
        ("A little bird tells me you've been walking out with someone. The little bird is my wife. Take your time, and be kind.", "pike-courting"),
        ("Whitfield. I'm the doctor. Mostly I pull splinters and tell miners to stop standing in cold water. They don't stop.", "doc-intro"),
        ("A baby on the way. Eat, sleep, and lift nothing you'd be sorry to drop. That'll be no charge, which pains me.", "doc-expecting"),
        ("Loud, pink and hungry. In my professional opinion, that child is fine.", "doc-baby"),
        ("I sell a tonic for weariness. It tastes like a boot, which is how you know it's working.", "doc-tonic"),
        ("Come see me if you're poorly. Come see me if you're well, too. It'd make a change.", "doc-creek"),
        ("You're upright and complaining. That's my idea of healthy.", "doc-grumble-1"),
        ("Rest. It's the only medicine I give away.", "doc-grumble-2"),
        ("Bear ye one another's burdens. And wipe your boots, Henny just mopped.", "pike-grumble-1"),
        ("Every creek runs somewhere, friend. So does every worry.", "pike-grumble-2"),
        (HenGold, "hen-gold"),
        (HattieGold, "hattie-gold"),
        (HenIntro, "hen-intro"),
        (HenBack, "hen-back"),
        (HenMeal, "hen-meal"),
        (HenBroke, "hen-broke"),
        (HenNugget, "hen-nugget"),
        (HenRough, "hen-rough"),
        (HenEzra, "hen-ezra"),
        ("Nails, is it? Somebody's putting down roots.", "hattie-nails"),
        ("Come in, sugar, and wipe your feet. What can I wrap up for you?", "hattie-welcome"),
        ("Well, look at you, sugar! Hattie Mercer. Pans, shovels, boots, a roomier poke, and bread and bacon for the road. Everything honest, everything fair.", "hattie-intro"),
        ("A pan of your own is worth every one of the twenty cents. Borrowed pans never get cleaned, and they never find as much.", "hattie-pan"),
        ("Wet boots make for weary diggers. Dry feet, longer work. I don't make the rules.", "hattie-boots"),
        ("Anything else, sugar? I've got more than you can carry.", "hattie-grumble-1"),
        ("Fair prices, honest goods. Ask anyone. Well, ask me.", "hattie-grumble-2"),
        ("Once it's in my book, it's yours. Until then, it's just dirt.", "ezra-book"),
        ("Ezra Penny. I weigh it twice because gold lies once. Sixteen dollars an ounce, and not a cent less, whatever you hear from the East.", "ezra-intro"),
        ("Set it on the scale. Gently. I'll weigh it twice.", "ezra-scale"),
        ("A pleasant word shifts the scales, they say. Not mine. But I do notice who smiles. Don't repeat that.", "ezra-charm"),
        ("You've sold enough to be taken seriously. Fifteen dollars buys a claim on the creek, a stretch of ground that is yours and nobody else's. I'll write it in my book. Come back when you have the money.", "ezra-claim"),
        ("Weigh it twice. That's the whole trade.", "ezra-grumble-1"),
        ("Gold doesn't lie, but people carrying it do.", "ezra-grumble-2"),
        ("Now, don't tell me you're not. I've seen that look. You'll eat a full plate, and when your time comes, you send for me.", "bell-expecting"),
        ("You're carrying low. No more hauling logs like a mule, you hear?", "bell-heavy"),
        ("Leave that little one with me while you work. I've rocked worse-tempered boarders.", "bell-baby"),
        ("Sit, sit. Twelve cents and you won't leave hungry. I don't run a charity, but I don't run a fool's table either.", "bell-intro"),
        ("Work hard on an empty belly and the creek takes more than it gives. Eat when you're a little hungry, not when you're starving.", "bell-rest"),
        ("If you can't make it to my table, Hattie sells bread and bacon at the store. Not so good as mine, mind. But it keeps.", "bell-bread"),
        ("Plates are hot and the bench is hard. Pay first, eat after.", "bell-grumble-1"),
        ("Mind the stove. And mind your manners.", "bell-grumble-2"),
        (Haggle.Ezra.Wins[0], "ezra-haggle-win-1"),
        (Haggle.Ezra.Wins[1], "ezra-haggle-win-2"),
        (Haggle.Ezra.Wins[2], "ezra-haggle-win-3"),
        (Haggle.Ezra.Losses[0], "ezra-haggle-no-1"),
        (Haggle.Ezra.Losses[1], "ezra-haggle-no-2"),
        (Haggle.Ezra.Done, "ezra-haggle-done"),
        (Haggle.Hattie.Wins[0], "hattie-haggle-win-1"),
        (Haggle.Hattie.Wins[1], "hattie-haggle-win-2"),
        (Haggle.Hattie.Wins[2], "hattie-haggle-win-3"),
        (Haggle.Hattie.Losses[0], "hattie-haggle-no-1"),
        (Haggle.Hattie.Losses[1], "hattie-haggle-no-2"),
        (Haggle.Hattie.Done, "hattie-haggle-done"),
        (Haggle.Tom.Wins[0], "tom-haggle-win-1"),
        (Haggle.Tom.Wins[1], "tom-haggle-win-2"),
        (Haggle.Tom.Wins[2], "tom-haggle-win-3"),
        (Haggle.Tom.Losses[0], "tom-haggle-no-1"),
        (Haggle.Tom.Losses[1], "tom-haggle-no-2"),
        (Haggle.Tom.Done, "tom-haggle-done"),
    };

    /// <summary>True if the sound is someone speaking, so two of them must never play on top of each other.</summary>
    public static bool IsVoice(string file) =>
        All.Any(l => l.File == file) || Workers.All.Any(w => w.Lines.Any(l => l.File == file));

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
