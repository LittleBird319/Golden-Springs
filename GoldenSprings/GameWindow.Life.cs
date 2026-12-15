using GoldenSprings.Characters;
using GoldenSprings.Opening;
using GoldenSprings.Saving;
using GoldenSprings.Screens;
using GoldenSprings.World;

namespace GoldenSprings;

/// <summary>The menus for the mule, the doctor's tonic, courting and family.</summary>
public sealed partial class GameWindow
{
    private const int TonicCents = 50, TonicRelief = 40;

    private void BuyTonic()
    {
        var c = _character!;
        int cost = News.Cost(c, TonicCents);
        if (c.MoneyCents < cost) { ShowBoardingHouse("You can't afford the tonic"); return; }
        c.MoneyCents -= cost;
        c.TonicDay = c.Day;
        c.Fatigue = Math.Max(0, c.Fatigue - TonicRelief);
        _speech.LeadWith("coins", "drink");
        SaveStore.Save(c);
        ShowBoardingHouse("You swallow Doc Whitfield's tonic. It is dreadful, and you feel much less tired");
    }

    private (string, Action) FeedDogItem(Action<string> show, string quiet) => ($"Give {Jumpers.DogName(_character!)} your table scraps", () =>
    {
        var c = _character!;
        bool hungry = Jumpers.DogHungry(c) && c.HasScraps;
        var said = Jumpers.FeedDog(c);
        if (hungry) _speech.LeadWith("dog-eat");
        SaveStore.Save(c);
        show(hungry ? Food(said, quiet) : said);
    });

    // ---- The mule

    private string MuleEating => _speech.HasSound("mule-eat") ? "mule-eat" : "mule";

    /// <summary>Feeds her mule. News that the oats have run out is always said.</summary>
    private string FeedMule(Character c)
    {
        bool hungry = Mule.Hungry(c) && c.MuleOats > 0;
        var said = Mule.Feed(c);
        return hungry && c.MuleOats > 0 ? Food(said, "") : said;
    }

    private string StableText()
    {
        var c = _character!;
        return c.HasMule ? $"Your stable. {Mule.Status(c)}" : "Your stable is clean, with fresh straw and no mule. Tom Ashby at the sawmill has one to sell";
    }

    private void ShowStable(string message)
    {
        var c = _character!;
        void Back() { _scene = null; if (c.HasStable) _speech.LeadWith("stable-door"); ShowCabin(c.HasStable ? "You shut the half door" : "Your cabin"); }
        _scene = c.HasMule ? "mule" : "stable";
        var items = new List<(string, Action)>();
        if (!c.HasStable)
            items.Add(($"Build the stable, {Say.Count(Mule.StableLogs, "log")} and a sack of stable nails", () => Act(Mule.BuildStable, ShowStable, "build")));
        if (c.HasMule)
        {
            if (Mule.Hungry(c)) items.Add(($"Feed {Mule.Name(c)}", () => Act(x => { var said = FeedMule(x); return said.Length > 0 ? said : "Your stable"; }, ShowStable, MuleEating)));
            items.Add(($"Pet {Mule.Name(c)}", () => { _speech.LeadWith("mule"); ShowStable(Mule.Pet(c)); }));
            items.Add((c.MuleName.Length > 0 ? "Change your mule's name" : "Name your mule", () => NameMule("", ShowStable)));
        }
        items.Add(("Step back out", Back));
        var prompt = message.Length > 0 ? message : c.HasStable ? "Your stable"
            : $"A mule needs a stable. It takes {Say.Count(Mule.StableLogs, "log")} and a sack of stable nails, and you have {Say.Count(c.CabinLogs, "log")} stacked";
        Menu(prompt, items, Back);
    }

    private void NameMule(string before, Action<string> then)
    {
        var c = _character!;
        Go(new NameScreen(_speech, $"{before}What will you call your mule? Type a name, then press Enter. Escape to decide later.", _settings.KeyboardEcho,
            name =>
            {
                if (name.Length == 0) { then("You can name her another day, in the stable"); return; }
                c.MuleName = name;
                SaveStore.Save(c);
                then($"You name your mule {name}");
            },
            () => then("You can name her another day, in the stable")));
    }

    private void BuyMule()
    {
        var c = _character!;
        var said = Mule.Buy(c);
        if (!c.HasMule) { ShowSawmill(said); return; }
        var goal = Goals.Advance(c);
        _speech.LeadWith("coins", "mule");
        if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); said = $"{said} {goal}"; }
        SaveStore.Save(c);
        _scene = "mule";
        NameMule($"{said} ", text => { _scene = null; ShowSawmill(text); });
    }

    // ---- Courting, marriage and family

    private static string Him(Sweetheart.Person p) => p.Man ? "him" : "her";

    /// <summary>Someone new may cross their path out in town or by the creek, never at the claim or indoors at home.</summary>
    private bool CrossPaths(Street.Spot spot)
    {
        var c = _character!;
        string? where = spot.PlaceId switch
        {
            Place.GoldenGoose => "Outside the Golden Goose",
            Place.GeneralStore => "On the street by the general store",
            Place.BoardingHouse => "On the boarding house step",
            Place.Cabin when c.HasCabin => "On the road outside your cabin",
            Place.Creek when spot.Water != "Your claim" => "Down beside the creek",
            _ => null,
        };
        if (where == null || !Sweetheart.MayMeet(c) || Random.Shared.Next(3) != 0) return false;
        var p = Sweetheart.Meet(c, Random.Shared);
        _scene = p.Man ? "sweetheart-man" : "sweetheart-woman";
        void WalkOn()
        {
            _scene = null;
            Sweetheart.PassBy(c, p);
            SaveStore.Save(c);
            ShowGameMenu("You nod politely and go on your way");
        }
        var items = new List<(string, Action)>
        {
            ($"Stop and talk with {Him(p)}", () =>
            {
                Sweetheart.Befriend(c, p);
                SaveStore.Save(c);
                _scene = null;
                ShowGameMenu($"You talk a while. {p.First} is {p.About}. You may find {Him(p)} at the Golden Goose, once a day, from tomorrow");
            }),
            ("Nod politely and walk on", WalkOn),
            ("Say you are not looking for courting", () =>
            {
                _scene = null;
                c.CourtingOff = true;
                SaveStore.Save(c);
                ShowGameMenu($"{p.First} takes it kindly and wishes you well. Reverend Pike can change that, if you ever wish");
            }),
        };
        Menu($"{where}, someone new stops you. \"{p.Meet}\"", items, WalkOn);
        return true;
    }

    /// <summary>What the Golden Goose offers: the preacher, and a visit with a sweetheart.</summary>
    private void AddGooseItems(List<(string, Action)> items)
    {
        var c = _character!;
        void Add((string, Action) item) => items.Insert(items.Count - 1, item); // above "Back to the street"
        if (People.Worth(c, People.Reverend)) Add(("Talk to Reverend Pike", () => TalkTo(People.Reverend, ShowGoose)));
        if (c.CourtingOff)
            Add(("Tell the Reverend you are open to courting after all", () =>
            {
                c.CourtingOff = false;
                c.NextMeetDay = c.Day + 1;
                SaveStore.Save(c);
                ShowGoose("Reverend Pike beams and says he will not breathe a word, except to Henny");
            }));
        if (Sweetheart.Of(c) is not { } p || Sweetheart.Married(c)) return;
        if (Sweetheart.CanTalk(c)) Add(($"Visit with {p.First}", () => Visit(ShowGoose)));
        if (Sweetheart.ReadyToWalkOut(c))
        {
            // The question stays on the menu for a week, so one missed chance is not the end of it.
            Sweetheart.OpenWalkOut(c);
            Add(($"Ask {p.First} to walk out with you, {Say.Count(Sweetheart.WalkOutDaysLeft(c), "day")} left to ask", () => WalkOut(p, ShowGoose)));
        }
        if (c.Gender == Gender.Male && Sweetheart.ReadyToPropose(c))
            Add(($"Ask {p.First} to marry you", () => Wed($"You ask, and {p.First} answers before you have quite finished. \"Yes.\"", ShowGoose)));
    }

    /// <summary>Home is the cabin, or the boarding house until there is one.</summary>
    private void AddHomeItems(List<(string, Action)> items, Action<string> show)
    {
        var c = _character!;
        if (Sweetheart.Of(c) is not { } p || !Sweetheart.Married(c)) return;
        if (Sweetheart.CanTalk(c)) items.Add(($"Sit a while with {p.First}", () => Visit(show)));
        if (Sweetheart.MayPlanFamily(c) && c.FamilyAsked)
            items.Add(($"Talk with {p.First} about children", () => AskFamily(show)));
    }

    /// <summary>They agree to walk out together: courting begins.</summary>
    private void WalkOut(Sweetheart.Person p, Action<string> show)
    {
        var c = _character!;
        c.Courting = true;
        c.WalkOutDeadline = 0;
        var goal = Goals.Advance(c);
        SaveStore.Save(c);
        show($"You and {p.First} are courting now. {goal}".Trim());
    }

    private void Visit(Action<string> show)
    {
        var c = _character!;
        var p = Sweetheart.Of(c)!;
        var line = Sweetheart.Talk(c);
        var said = Sweetheart.Married(c) || Sweetheart.Engaged(c) ? line : $"{p.First} says, \"{line}\"";
        SaveStore.Save(c);
        if (c.Gender == Gender.Male && Sweetheart.ReadyToPropose(c))
            said = $"{said} {p.First} looks at you as if waiting for a question. You could ask {Him(p)} to marry you.";

        if (Sweetheart.ReadyToWalkOut(c))
        {
            Sweetheart.OpenWalkOut(c);
            void Friends()
            {
                // Not a no. The question stays on the Golden Goose menu until the week is up.
                SaveStore.Save(c);
                show($"You and {p.First} stay good friends. You have {Say.Count(Sweetheart.WalkOutDaysLeft(c), "day")} left to ask {Him(p)} to walk out with you, and the choice stays on this menu");
            }
            Menu($"{said} It seems {p.First} is fond of you, and you of {Him(p)}. Would you like to walk out together?",
                new List<(string, Action)>
                {
                    ("Yes, walk out together", () => WalkOut(p, show)),
                    ("Not just yet", Friends),
                }, Friends);
            return;
        }

        if (c.Gender == Gender.Female && Sweetheart.ReadyToPropose(c))
        {
            void Later()
            {
                c.ProposeAfterDay = c.Day + 3;
                SaveStore.Save(c);
                show($"{p.First} says there is no hurry, and will ask again another day");
            }
            Menu($"{said} Then {p.First} takes your hand. \"{p.Proposal}\"", new List<(string, Action)>
            {
                ("Yes, I will marry you", () => Wed("You say yes.", show)),
                ("Not yet", Later),
                ("No. Let us stay friends", () =>
                {
                    c.Courting = false;
                    c.CourtingOff = true; // never asked again, unless she tells the Reverend otherwise
                    SaveStore.Save(c);
                    show($"{p.First} is quiet for a moment, then says being your friend is worth a great deal");
                }),
            }, Later);
            return;
        }

        if (Sweetheart.Married(c) && !c.FamilyAsked && Sweetheart.MayPlanFamily(c))
        {
            AskFamily(show, said);
            return;
        }
        show(said);
    }

    private void Wed(string answer, Action<string> show)
    {
        var c = _character!;
        Sweetheart.Engage(c);
        var goal = Goals.Advance(c);
        _speech.LeadWith("goal-chime");
        SaveStore.Save(c);
        show($"{answer} You are engaged! Reverend Pike will marry you on day {c.WeddingDay}. {goal}".Trim());
    }

    private void AskFamily(Action<string> show, string before = "")
    {
        var c = _character!;
        var p = Sweetheart.Of(c)!;
        void Answer(bool hope)
        {
            c.FamilyAsked = true;
            c.WantsFamily = hope;
            SaveStore.Save(c);
            show(hope ? "You agree to hope for a family" : $"You agree there is no hurry. You can talk with {p.First} about children whenever you like");
        }
        var items = new List<(string, Action)>
        {
            ("Yes, we hope for children", () => Answer(true)),
            ("Not now", () => Answer(false)),
        };
        Menu($"{before} You and {p.First} talk about children. Do you hope for a family?".Trim(), items, () => Answer(false));
    }
}
