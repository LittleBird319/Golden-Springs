using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>
/// Courting, marriage and family, all by choice. Someone new comes to town, friendship grows over days of talking,
/// and in time there may be a proposal. A man asks; a woman is asked and may say yes or no.
/// </summary>
public static class Sweetheart
{
    public sealed record Person(string Id, string First, string Last, bool Man, string About, int WeeklyCents,
        string Meet, string[] Friend, string[] Courting, string Proposal, string[] Married);

    public const int FirstDay = 4, FriendTalks = 3, CourtingTalks = 6, ProposalTalks = 10, ProposalDays = 18, WeddingWait = 3;
    public const int PayEvery = 7, FamilyAfterDays = 10, BabyChance = 8;

    public static readonly Person[] All =
    {
        new("arthur", "Arthur", "Calloway", true, "a freight hauler, broad and easy in his manner", 200,
            "Beg pardon. I haul freight through here, and my mules insisted I stop. Arthur Calloway.",
            new[] {
                "Whistled my team the whole way from the river. They won't pull without a tune.",
                "Ask me about the night a bear sat on my wagon. No, ask me twice. It gets better.",
                "You work hard. I notice that. Most folks here only talk about working." },
            new[] {
                "I took the long road back. It isn't shorter, but you're on this end of it.",
                "Brought you nothing but news. Well, and this ribbon. The news was an excuse.",
                "I've been thinking a man could haul out of one town and always come home to it." },
            "I'm no hand at speeches. I'd like to come home to you, for good. Will you marry me?",
            new[] {
                "Home. Sit, and I'll tell you what flour costs two towns over. It's shocking.",
                "The mules asked after you. I told them you're spoken for.",
                "Road was long. This is the good part." }),
        new("samuel", "Samuel", "Reed", true, "a carpenter, quiet, with sawdust in his hair", 180,
            "Sorry. I was looking at how that door hangs and not at where I was going. Samuel Reed. I build things.",
            new[] {
                "That hinge has bothered me all week. I fixed it last night. Don't tell anyone.",
                "Pine is friendly. Oak argues. I like them both, to be truthful.",
                "I talk more with you than I do with most. I'm not sure why. I don't mind it." },
            new[] {
                "I carved you a spoon. It's a very good spoon. I made four before it.",
                "Would you walk a while? We needn't talk. Or we can. Either suits me.",
                "I drew a house on a board today. It had two chairs on the porch." },
            "I've measured this more than twice. I want my life built next to yours. Will you marry me?",
            new[] {
                "You're home. I shaved the door so it won't stick anymore.",
                "I like the sound of you coming in.",
                "I made a shelf. You may put anything on it you please." }),
        new("jonah", "Jonah", "Whitaker", true, "a land surveyor who carries odd rocks in his pockets", 190,
            "Excuse me, you're standing on a very interesting rock. No hurry. Jonah Whitaker, surveyor.",
            new[] {
                "I've paced this town three times. It is crooked by nearly four yards.",
                "Hold this. It's quartz. There's a whole story in that white stripe.",
                "You asked a good question yesterday. I lay awake working out the answer." },
            new[] {
                "I named a hill on my map today. I'd like to tell you what I called it.",
                "I've surveyed a great deal of country, and I keep ending up here.",
                "If a person wanted to stop wandering, where do you suppose they'd stop?" },
            "I've got every corner of this valley written down, and you're the middle of it. Will you marry me?",
            new[] {
                "I found you a rock. It's the best one this week.",
                "Home is a fixed point. A surveyor needs one.",
                "Tell me your day, and leave nothing out. I like the small measurements." }),
        new("eliza", "Eliza", "Hart", false, "a laundress with rolled sleeves and a quick laugh", 180,
            "Mind the basket! There. I'm Eliza Hart. I wash half this town's shirts, and yours could use it.",
            new[] {
                "I know who's prosperous by their collars. Don't worry, I never tell.",
                "I sing while I scrub. The neighbors have opinions.",
                "You listen. Do you know how rare that is in a gold town?" },
            new[] {
                "I saved you a piece of pie. I defended it bravely.",
                "Walk me home? The long way. The very long way.",
                "I find I'm ironing and thinking of you. I've scorched two shirts." },
            "Then ask me, if you're going to. I've been ready for days.",
            new[] {
                "There you are. Feet off the clean linen.",
                "I hummed all day, and I blame you.",
                "Sit by me. The wash can wait, and it rarely does." }),
        new("rose", "Rose", "Ellery", false, "a schoolteacher with ink on her fingers", 170,
            "Oh! Pardon me, I was reading as I walked. Rose Ellery. I've come to start a school, if I can find any children.",
            new[] {
                "I have three pupils and one of them is a goat. He keeps coming back.",
                "Do you know the names of the stars out here? I'd like to learn them with someone.",
                "I wrote home that I'd made a friend. I meant you." },
            new[] {
                "I lost my place in my book twice today. I was thinking about our walk.",
                "I wrote you a few lines. No, you may not read them yet.",
                "I came out here for one year. I've stopped counting." },
            "You have the look of someone with a question. I am very fond of answering questions.",
            new[] {
                "Come and tell me everything. I've marked nothing but sums all day.",
                "I saved the best part of the book to read with you.",
                "The goat says good evening. So do I." }),
        new("nell", "Nell", "Bartlett", false, "a baker who is always dusted with flour", 190,
            "Taste this and tell me the truth. I'm Nell Bartlett, and I'm trying a new loaf on strangers.",
            new[] {
                "Bread tells on you. Rush it and it sulks all day.",
                "I burned a whole tray on Tuesday. We will not speak of it.",
                "I bake one extra now. You may guess who it's for." },
            new[] {
                "I made you honey cakes. If you don't like them, lie beautifully.",
                "Sit with me while the dough rises. It rises better with company.",
                "My mother said I'd know. She never said it would be over a loaf of bread." },
            "Well? The bread's out, my hands are clean, and I'm waiting.",
            new[] {
                "Supper's hot. Wash first.",
                "You smell of creek, and I smell of yeast. A fine pair.",
                "I kept the heel of the loaf for you, because you like it." }),
    };

    public static Person? Of(Character c) => All.FirstOrDefault(p => p.Id == c.Sweetheart);

    public static bool Married(Character c) => c.MarriedDay > 0;
    public static bool Engaged(Character c) => c.WeddingDay > 0 && !Married(c);

    /// <summary>The married name she or he goes by. The save file keeps the first name it was made with.</summary>
    public static string DisplayName(Character c) =>
        Married(c) && c.Gender == Gender.Female && Of(c) is { } p ? $"{c.Name.Split(' ')[0]} {p.Last}" : c.Name;

    /// <summary>Their spouse's full name; a wife takes her husband's last name.</summary>
    public static string SpouseName(Character c)
    {
        if (Of(c) is not { } p) return "";
        var parts = c.Name.Split(' ');
        return Married(c) && !p.Man ? $"{p.First} {(parts.Length > 1 ? parts[^1] : p.Last)}" : $"{p.First} {p.Last}";
    }

    /// <summary>Whether someone new may cross their path here. Never at the claim or inside the cabin.</summary>
    public static bool MayMeet(Character c) => c.Sweetheart.Length == 0 && !c.CourtingOff && c.Day >= Math.Max(FirstDay, c.NextMeetDay);

    public static Person Meet(Character c, Random rng)
    {
        var choices = All.Where(p => p.Man == (c.Gender == Gender.Female) && p.Id != c.PassedBy).ToArray();
        return choices[rng.Next(choices.Length)];
    }

    public static void Befriend(Character c, Person p)
    {
        c.Sweetheart = p.Id;
        c.SweetMetDay = c.Day;
        c.SweetTalks = 0;
        c.SweetTalkedDay = c.Day;
    }

    public static void PassBy(Character c, Person p)
    {
        c.PassedBy = p.Id;
        c.NextMeetDay = c.Day + 7;
    }

    /// <summary>A visit a day, until the wedding and after it.</summary>
    public static bool CanTalk(Character c) => c.Sweetheart.Length > 0 && c.SweetTalkedDay < c.Day;

    public static bool Courting(Character c) => c.Sweetheart.Length > 0 && c.Courting && !Married(c);

    /// <summary>True when friendship is deep enough to ask whether they will walk out together.</summary>
    public static bool ReadyToWalkOut(Character c) => c.Sweetheart.Length > 0 && !c.Courting && !c.CourtingOff && c.WeddingDay == 0 && c.SweetTalks >= CourtingTalks;

    /// <summary>How many days the question of walking out stays open once the friendship is deep enough.</summary>
    public const int WalkOutDays = 7;

    /// <summary>Starts the week, if it has not started: from the first day the friendship is ready.</summary>
    public static void OpenWalkOut(Character c)
    {
        if (c.WalkOutDeadline == 0) c.WalkOutDeadline = c.Day + WalkOutDays - 1;
    }

    /// <summary>Days she still has to ask, counting today.</summary>
    public static int WalkOutDaysLeft(Character c) => Math.Max(0, c.WalkOutDeadline - c.Day + 1);

    public static bool ReadyToPropose(Character c) =>
        Courting(c) && c.WeddingDay == 0 && c.SweetTalks >= ProposalTalks && c.Day - c.SweetMetDay >= ProposalDays && c.Day >= c.ProposeAfterDay;

    public static string Talk(Character c)
    {
        var p = Of(c)!;
        c.SweetTalkedDay = c.Day;
        Rules.AddEffort(c, 3, 6);
        if (Married(c))
        {
            c.Fatigue = Math.Max(0, c.Fatigue - 10);
            return p.Married[c.Day % p.Married.Length];
        }
        c.SweetTalks++;
        if (Engaged(c)) return $"{p.First} can't stop smiling. The wedding is on day {c.WeddingDay}.";
        var lines = c.Courting ? p.Courting : p.Friend;
        var line = lines[(c.SweetTalks - 1) % lines.Length];
        if (c.SweetTalks == FriendTalks) line += $" You and {p.First} are friends now.";
        return line;
    }

    public static void Engage(Character c) => c.WeddingDay = c.Day + WeddingWait;

    /// <summary>Whether to offer the question of children.</summary>
    public static bool MayPlanFamily(Character c) => Married(c) && !c.BabyBorn && c.ExpectingSince == 0 && !Family.Expecting(c);

    public static string Morning(Character c, Random rng)
    {
        if (Of(c) is not { } p) return "";
        // A friend who is ready to walk out and is never asked does not wait for ever.
        if (ReadyToWalkOut(c) && c.WalkOutDeadline > 0 && c.Day > c.WalkOutDeadline)
        {
            c.Sweetheart = "";
            c.SweetTalks = 0;
            c.WalkOutDeadline = 0;
            c.PassedBy = p.Id;
            c.NextMeetDay = c.Day + 7;
            return rng.Next(2) == 0
                ? $"Word comes that {p.First} {p.Last} has left Golden Springs for good. You never did say what was in your heart, and now it is too late."
                : $"You realize you have not thought of {p.First} in days. The warmth between you has cooled, and the two of you have drifted apart.";
        }
        if (Engaged(c) && c.Day >= c.WeddingDay)
        {
            c.MarriedDay = c.Day;
            var name = c.Gender == Gender.Female ? $" You are {DisplayName(c)} now." : $" {p.First} is {SpouseName(c)} now.";
            return $"It is your wedding day. Reverend Josiah Pike says the words over you and {p.First}, Hen Pike cries into her apron, and the whole town eats at the Golden Goose.{name}";
        }
        if (!Married(c)) return "";
        var news = "";
        if ((c.Day - c.MarriedDay) % PayEvery == 0 && c.Day > c.MarriedDay)
        {
            c.MoneyCents += p.WeeklyCents;
            news = $"{p.First} puts {Chores.Money(p.WeeklyCents)} from the week's work in your hand.";
        }
        if (c.WantsFamily && MayPlanFamily(c) && c.Day - c.MarriedDay >= FamilyAfterDays && rng.Next(BabyChance) == 0)
        {
            c.ExpectingSince = c.Day;
            var baby = c.Gender == Gender.Female
                ? "You feel unwell at breakfast, and Widow Bell only has to look at you. You are expecting a baby."
                : $"{p.First} takes your hands at breakfast and tells you: you are going to have a baby.";
            news = $"{news} {baby}".Trim();
        }
        return news;
    }

    public static string Status(Character c)
    {
        if (Of(c) is not { } p) return "";
        if (Married(c)) return $"You are married to {SpouseName(c)}, {p.About}.";
        if (Engaged(c)) return $"You are engaged to {p.First} {p.Last}. The wedding is on day {c.WeddingDay}.";
        var how = c.Courting ? "You are courting" : c.SweetTalks >= FriendTalks ? "You are friends with" : "You have met";
        return $"{how} {p.First} {p.Last}, {p.About}.";
    }
}
