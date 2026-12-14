using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>What Dusty says when Becky talks to him. These lines are fixed, so they can be voiced later.</summary>
public static class Dusty
{
    public sealed record Talk(string Text, string? LearnedPlace);

    private const string Boarding =
        "Belly rumbling like a dry creek bed, eh? Widow Bell keeps a table at the boarding house, just up the road. Plain food, hot and cheap. Tell her Dusty sent you, and she'll still charge you.";

    private const string Assayer =
        "That dust won't spend itself, kid. Ezra Penny weighs gold at the assayer's office. He weighs it twice and trusts nobody, but he pays fair.";

    private const string Store =
        "Need a pan of your own, or boots that don't leak? Hattie Mercer runs the general store. She'll call you sugar and sell you the moon if you let her.";

    private static readonly string[] Grumbles =
    {
        "I've told you all I know, kid. Creek was better in my day.",
        "Hm. Gold's heavy. It stays put till you stop paying attention.",
        "Fill your belly, empty your poke, and keep your eyes on the pan.",
    };

    /// <summary>Dusty points her to whatever she needs most: food when she's hungry, the assayer when she has gold, then anything else.</summary>
    /// <summary>Whether Dusty still has a place to tell her about.</summary>
    public static bool HasPlace(Character c) => PlaceToTell(c) != null;

    private static string? PlaceToTell(Character c)
    {
        string? id = null;
        if (!c.Knows(Place.BoardingHouse) && c.Hunger >= 40) id = Place.BoardingHouse;
        else if (!c.Knows(Place.Assayer) && c.GoldGrains > 0) id = Place.Assayer;
        else if (!c.Knows(Place.BoardingHouse)) id = Place.BoardingHouse;
        else if (!c.Knows(Place.Assayer)) id = Place.Assayer;
        else if (!c.Knows(Place.GeneralStore)) id = Place.GeneralStore;
        else if (!c.Knows(Place.Sawmill) && c.Skills.Contains(Rules.WoodcuttingSkill)) id = Place.Sawmill;
        else if (!c.Knows(Place.GoldenGoose) && c.Knows(Place.GeneralStore)) id = Place.GoldenGoose;
        return id;
    }

    public static Talk Next(Character c)
    {
        var id = PlaceToTell(c);

        if (id == null)
        {
            var extra = People.Next(c, People.Dusty);
            if (extra != null) return new Talk(extra, null);
            c.DustyTalks++;
            return new Talk(Grumbles[c.DustyTalks % Grumbles.Length], null);
        }
        c.KnownPlaces.Add(id);
        var text = id == Place.BoardingHouse ? Boarding : id == Place.Assayer ? Assayer : id == Place.Sawmill ? VoiceLines.DustySawmill : id == Place.GoldenGoose ? VoiceLines.DustyGoose : Store;
        return new Talk($"{text} You have learned where to find the {Place.Get(id).Name.ToLowerInvariant()}. Press M to see the places you know.", id);
    }
}
