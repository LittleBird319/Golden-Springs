using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>The people of Golden Springs and what they say. Each line is fixed, heard once, in order, so it can be voiced later.</summary>
public static class People
{
    public const string Dusty = "dusty";
    public const string WidowBell = "bell";
    public const string EzraPenny = "ezra";
    public const string HattieMercer = "hattie";
    public const string TomAshby = "tom";
    public const string Hen = "hen";
    public const string Doc = "doc";
    public const string Reverend = "pike";

    private sealed record Line(string Id, string Text, Func<Character, bool>? When = null);

    public sealed record Person(string Id, string Name, string? PlaceId, string[] Grumbles);

    public static readonly Person[] All =
    {
        new(Dusty, "Dusty", null, new[]
        {
            "I've told you all I know, kid. Creek was better in my day.",
            "Hm. Gold's heavy. It stays put till you stop paying attention.",
            "Fill your belly, empty your poke, and keep your eyes on the pan.",
        }),
        new(WidowBell, "Widow Bell", Place.BoardingHouse, new[]
        {
            "Plates are hot and the bench is hard. Pay first, eat after.",
            "Mind the stove. And mind your manners.",
        }),
        new(EzraPenny, "Ezra Penny", Place.Assayer, new[]
        {
            "Weigh it twice. That's the whole trade.",
            "Gold doesn't lie, but people carrying it do.",
        }),
        new(HattieMercer, "Hattie Mercer", Place.GeneralStore, new[]
        {
            "Anything else, sugar? I've got more than you can carry.",
            "Fair prices, honest goods. Ask anyone. Well, ask me.",
        }),
        new(TomAshby, "Tom Ashby", Place.Sawmill, new[]
        {
            "Measure twice, and then once more for luck.",
        }),
        new(Doc, "Doc Whitfield", Place.BoardingHouse, new[]
        {
            "You're upright and complaining. That's my idea of healthy.",
            "Rest. It's the only medicine I give away.",
        }),
        new(Reverend, "Reverend Pike", Place.GoldenGoose, new[]
        {
            "Bear ye one another's burdens. And wipe your boots, Henny just mopped.",
            "Every creek runs somewhere, friend. So does every worry.",
        }),
    };

    private static readonly Dictionary<string, Line[]> Lines = new()
    {
        [Dusty] = new[]
        {
            new Line("dusty-bend", "The bend drops the heavy flecks. The gravel bar's the richest water on the creek, but it'll wear you to the bone. Eat before you try it."),
            new Line("dusty-wits", "Sharp eyes find gold. Dull ones find sand. Same pan, same creek. Funny how that works."),
            new Line("dusty-claim", "Know what separates a panner from a miner, kid? Ground of your own. Ezra Penny at the assayer's office will sell you a claim on the creek, once he's seen you're serious.",
                c => c.Knows(Place.Assayer)),
        },
        [WidowBell] = new[]
        {
            new Line("bell-expecting", "Now, don't tell me you're not. I've seen that look. You'll eat a full plate, and when your time comes, you send for me.", Family.Carrying),
            new Line("bell-heavy", "You're carrying low. No more hauling logs like a mule, you hear?", Family.Heavy),
            new Line("bell-baby", "Leave that little one with me while you work. I've rocked worse-tempered boarders.", c => c.BabyBorn),
            new Line("bell-intro", "Sit, sit. Twelve cents and you won't leave hungry. I don't run a charity, but I don't run a fool's table either."),
            new Line("bell-rest", "Work hard on an empty belly and the creek takes more than it gives. Eat when you're a little hungry, not when you're starving."),
            new Line("bell-bread", "If you can't make it to my table, Hattie sells bread and bacon at the store. Not so good as mine, mind. But it keeps."),
        },
        [EzraPenny] = new[]
        {
            new Line("ezra-book", "Once it's in my book, it's yours. Until then, it's just dirt.", c => c.Items.Contains(Gear.Claim)),
            new Line("ezra-intro", "Ezra Penny. I weigh it twice because gold lies once. Sixteen dollars an ounce, and not a cent less, whatever you hear from the East."),
            new Line("ezra-scale", "Set it on the scale. Gently. I'll weigh it twice.", c => c.Heard.Contains("ezra-intro")),
            new Line("ezra-charm", "A pleasant word shifts the scales, they say. Not mine. But I do notice who smiles. Don't repeat that."),
            new Line("ezra-claim", "You've sold enough to be taken seriously. Fifteen dollars buys a claim on the creek, a stretch of ground that is yours and nobody else's. I'll write it in my book. Come back when you have the money.",
                c => c.EarnedCents >= 100),
        },
        [Doc] = new[]
        {
            new Line("doc-expecting", "A baby on the way. Eat, sleep, and lift nothing you'd be sorry to drop. That'll be no charge, which pains me.", Family.Expecting),
            new Line("doc-baby", "Loud, pink and hungry. In my professional opinion, that child is fine.", c => c.BabyBorn),
            new Line("doc-intro", "Whitfield. I'm the doctor. Mostly I pull splinters and tell miners to stop standing in cold water. They don't stop."),
            new Line("doc-tonic", "I sell a tonic for weariness. It tastes like a boot, which is how you know it's working."),
            new Line("doc-creek", "Come see me if you're poorly. Come see me if you're well, too. It'd make a change."),
        },
        [Reverend] = new[]
        {
            new Line("pike-married", "Marriage is like a sluice box. Keep at it daily and the good settles out.", World.Sweetheart.Married),
            new Line("pike-courting", "A little bird tells me you've been walking out with someone. The little bird is my wife. Take your time, and be kind.", World.Sweetheart.Courting),
            new Line("pike-intro", "Josiah Pike. I preach on Sundays and wash dishes for Henny the other six. Both are the Lord's work."),
            new Line("pike-wedding", "When two people are ready, I marry them. I ask only that they be sure, and that there be cake."),
            new Line("pike-gold", "The love of money is a root of all evil. A modest poke of dust is merely practical."),
        },
        [TomAshby] = new[]
        {
            new Line("tom-intro", "Tom Ashby. I run the mill. Everything here is counted in boards, so if you want to know what something's worth, ask me how many."),
            new Line("tom-axe", "Let the axe do the work. You're not mad at the tree. Listen to the wood, and it'll tell you when it's ready."),
            new Line("tom-finger", "See this finger? Or what's left of it? Short lesson, that was. Keep your hands where the axe isn't."),
            new Line("tom-dusty", "Dusty tells you I'm slow, does he? That man talks more than he digs."),
            new Line("tom-mule", "That stable of yours is too empty. I've a mule I could part with. She's stubborn, but she's honest about it.", c => c.HasStable && !c.HasMule),
        },
        [HattieMercer] = new[]
        {
            new Line("hattie-nails", "Nails, is it? Somebody's putting down roots.", c => c.Items.Contains(Gear.CabinNails) || c.Items.Contains(Gear.BedNails)),
            new Line("hattie-welcome", "Come in, sugar, and wipe your feet. What can I wrap up for you?"),
            new Line("hattie-intro", "Well, look at you, sugar! Hattie Mercer. Pans, shovels, boots, a roomier poke, and bread and bacon for the road. Everything honest, everything fair."),
            new Line("hattie-pan", "A pan of your own is worth every one of the twenty cents. Borrowed pans never get cleaned, and they never find as much."),
            new Line("hattie-boots", "Wet boots make for weary diggers. Dry feet, longer work. I don't make the rules."),
        },
    };

    public static Person Get(string id) => All.First(p => p.Id == id);

    /// <summary>The next line this person has not told her yet, or null if she has heard them all.</summary>
    public static string? Next(Character c, string id)
    {
        if (!Lines.TryGetValue(id, out var lines)) return null;
        foreach (var line in lines)
        {
            if (c.Heard.Contains(line.Id)) continue;
            if (line.When != null && !line.When(c)) continue;
            c.Heard.Add(line.Id);
            return line.Text;
        }
        return null;
    }

    /// <summary>What a person says to someone they have nothing new to tell.</summary>
    public static string Grumble(Character c, string id)
    {
        var person = Get(id);
        c.TalkCount++;
        return person.Grumbles[c.TalkCount % person.Grumbles.Length];
    }

    /// <summary>Charm practice for making a friend, and what each friend adds every night after.</summary>
    public const int FriendCharm = 30, FriendCharmPerDay = 3;

    /// <summary>Whether this person has anything she has not heard yet. Asking changes nothing.</summary>
    public static bool HasNews(Character c, string id)
    {
        bool Unheard(string line) => !c.Heard.Contains(line);
        if (id == Hen)
            return Unheard("hen-ezra") || (c.PanningNuggets > 0 && Unheard("hen-nugget")) || (c.SleptRough && Unheard("hen-rough"));
        if (id == Dusty && World.Dusty.HasPlace(c)) return true;
        return Lines.TryGetValue(id, out var lines) && lines.Any(l => Unheard(l.Id) && (l.When == null || l.When(c)));
    }

    /// <summary>The first time she has heard all a person has to tell, they become friends. Returns what to say, or "".</summary>
    public static string Befriend(Character c, string id)
    {
        if (c.Heard.Contains("friend-" + id) || HasNews(c, id)) return "";
        c.Heard.Add("friend-" + id);
        Rules.AddEffort(c, 3, FriendCharm);
        var name = id == Hen ? "Hen" : Get(id).Name;
        return $"You and {name} are good friends now, and you have heard all there is for now. Your charm will grow from this friendship.";
    }

    public static int Friends(Character c) => c.Heard.Count(h => h.StartsWith("friend-", StringComparison.Ordinal));

    /// <summary>A friend with nothing new is left off the menu until there is news again.</summary>
    public static bool Worth(Character c, string id) => !c.Heard.Contains("friend-" + id) || HasNews(c, id);

    public static string Talk(Character c, string id)
    {
        if (id == Dusty) return World.Dusty.Next(c).Text;
        return Next(c, id) ?? Grumble(c, id);
    }
}
