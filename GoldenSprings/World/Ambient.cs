namespace GoldenSprings.World;

/// <summary>
/// Small happenings that give the town its life: a heron at the creek, hammering from the sawmill, a mule complaining.
/// They are only flavor. The player chooses how often they come (Settings), and by default they are off.
/// Each place has its own list, and the time of day adds a few more. Nothing here changes anything in the game.
/// </summary>
public static class Ambient
{
    public const string Town = "town", Creek = "creek", Store = "store", Woodlot = "woodlot", Rock = "rock";

    private static readonly string[] TownLines =
    {
        "A mule brays somewhere down the road, long and loud, as if it has just heard the price of flour.",
        "Hammering rings out from the sawmill, steady as a slow clock.",
        "A dog trots down the middle of the road with a boot in its mouth, looking very pleased with itself.",
        "Two diggers argue loudly about whose turn it is at the pump, then laugh and shake hands.",
        "The smell of frying bacon drifts over from the boarding house.",
        "A wagon creaks past, piled high with barrels and one very bored child.",
        "A swallow skims low over the water and snatches a fly.",
        "Somewhere a fiddle starts up a tune, wanders off key, and gives up.",
        "A gust of wind rattles the shutters and carries the smell of pine.",
        "Someone down the creek whoops, then groans. Either a good pan or a bad one.",
        "A crow lands on a fence post, looks you over, and decides you are not worth the trouble.",
        "A boy runs past with a bucket, and most of the water has stayed behind in the road.",
        "A heron stalks the shallows and stares at you as if you owe it money. It leaves without a fish.",
        "A man walks by muttering to himself about a claim that was supposed to be rich.",
        "Widow Bell shakes a rug from her upstairs window and a small cloud of dust drifts down the road.",
        "A peddler's bell jingles at the edge of town, and then goes quiet again.",
        "Two women talk over a fence, and you catch the words missed the stage and never did pay.",
        "A horse stamps and snorts at the hitching rail, and a tail swishes at the flies.",
    };

    private static readonly string[] CreekLines =
    {
        "A heron stalks the shallows and stares at you as if you owe it money. It leaves without a fish.",
        "A trout flashes silver under the ripples and is gone before you can be sure you saw it.",
        "A dragonfly hovers over your pan as though it were inspecting your work.",
        "The water is so cold your fingers ache, and then they stop aching, which is worse.",
        "A beaver slaps its tail somewhere upstream, a flat crack that makes you jump.",
        "Sunlight glitters on the ripples, and for a moment you swear it is all gold.",
        "A frog plops off a rock and the circles spread slowly across the pool.",
        "Somewhere up the creek another digger sings a verse of a song badly and cheerfully.",
        "A cloud of gnats hangs over the water, and the swallows have a feast.",
        "A leaf spins slowly down the current, takes the bend, and vanishes.",
        "The creek chuckles over its stones as though it knows where all the gold went.",
        "A water bug skates across a still patch of water, drawing tiny lines on it.",
    };

    private static readonly string[] StoreLines =
    {
        "A bell above the door jingles, though no one has come in.",
        "Hattie Mercer counts nails into a paper twist, her lips moving silently.",
        "A barrel of pickles sends a sharp, salty smell across the room.",
        "A floorboard creaks as someone picks over the hats on the shelf.",
        "A cat sleeps in a basket of onions and refuses to be moved.",
        "In the back room a clock ticks that has never once told the right time.",
        "Somewhere between the coffee and the coal oil, a customer sneezes.",
        "A shaft of dusty sunlight falls across a row of tin pans, and they wink at you all at once.",
    };

    private static readonly string[] WoodlotLines =
    {
        "A woodpecker hammers away at a dead pine, quick and steady.",
        "Sap drips from a fresh cut and smells sharp and sweet.",
        "A squirrel scolds you from a high branch, then throws a pine cone to make the point.",
        "Wind moves through the treetops with a sound like the sea.",
        "A jay shrieks, and for a moment the whole woodlot goes quiet.",
        "Chips of fresh wood lie pale in the dirt around your boots.",
        "Far off, another axe rings out, answering yours.",
        "A fallen log lies green with moss, and a line of ants marches along it as if they had somewhere to be.",
        "A deer steps out between the trunks, looks at you, and melts back into the shade.",
    };

    private static readonly string[] RockLines =
    {
        "A pebble clatters down the slope and lands near your boots.",
        "The rock is cold under your hand, even in the sun.",
        "A hawk circles high above the ridge, in no hurry at all.",
        "Dust hangs in the air, glittering where the light hits it.",
        "Somewhere in the rock, water drips, slow and patient.",
        "A lizard sunbathes on a ledge and eyes your pick with suspicion.",
        "Far below, the creek is a thread of silver, and the town is a few small roofs.",
    };

    private static readonly string[][] ByDayPart =
    {
        new[]
        {
            "A rooster crows somewhere in town, a little late and very proud of it.",
            "Frost is melting off the fence rails, and the air smells of woodsmoke.",
            "The morning mist lifts off the creek in slow rags.",
        },
        new[]
        {
            "The sun beats down, and even the flies move slowly.",
            "The shade is the most valuable thing in Golden Springs just now.",
            "A bell rings for dinner somewhere, and every digger on the creek looks up.",
        },
        new[]
        {
            "Long shadows stretch across the road, and smoke curls up from the chimneys.",
            "The light turns gold on the hills, and not one flake of it can be panned.",
            "A tired mule is led home along the road, and its driver looks as tired as the mule.",
        },
    };

    // What people and critters do about the weather, out of doors.
    private static string[] SkyLines(Weather.Kind sky) => sky switch
    {
        Weather.Kind.Rain => new[]
        {
            "A digger splashes past with a grain sack over his head, grumbling that even his beans are wet.",
            "Widow Bell calls from her doorway for someone to wipe those muddy boots.",
            "Rain drums on the store roof and pours off the eaves in a silver sheet.",
            "A wagon sits stuck to its hubs in the mud while its driver tells the mule exactly what he thinks.",
        },
        Weather.Kind.Storm => new[]
        {
            "Thunder cracks over the ridge, and every dog in town has something to say about it.",
            "A hat goes tumbling down the road, with its owner running after it.",
            "Someone shouts to tie down that tent before it leaves for Oregon.",
        },
        Weather.Kind.Windy => new[]
        {
            "The wind snatches a shirt off a wash line and carries it up the road.",
            "A man holds his hat on with both hands and leans into the wind.",
            "Canvas snaps and cracks all along the row of tents.",
        },
        Weather.Kind.Cold => new[]
        {
            "Two diggers stamp their feet by a fire and argue over who stole the warm spot.",
            "Your breath clouds in front of you. Somebody nearby says it's cold enough to freeze the coffee.",
            "A woman hurries by wrapped in a quilt, muttering about kindling.",
        },
        Weather.Kind.Hot => new[]
        {
            "A dog lies flat under a wagon, panting, and will not be moved.",
            "A digger pours a whole bucket of creek water over his own head and sighs.",
            "Someone says it's hot enough to fry bacon on a shovel, and someone else wishes they had bacon.",
        },
        Weather.Kind.Snow => new[]
        {
            "Children shriek and try to catch snowflakes on their tongues.",
            "The snow hushes the road, until a mule complains about it.",
            "An old hand says he has seen worse snow, and nobody believes him.",
            "Somebody is splitting kindling in a hurry, and the chips fly dark against the snow.",
        },
        Weather.Kind.Melt => new[]
        {
            "The creek roars with snowmelt, carrying a whole branch past.",
            "A man stands on the bank shaking his head at where his favorite rock used to be.",
            "Someone says high water today means fresh gold tomorrow.",
        },
        _ => Array.Empty<string>(),
    };

    private static readonly string[] WetStoreLines =
    {
        "Rain patters on the roof, and Hattie sets a pot under the drip.",
        "A customer shakes off his hat by the stove, and Hattie gives him a look.",
    };

    /// <summary>False for a line that would be wrong under this sky or at this time of year.</summary>
    private static bool Fits(string line, Weather.Kind sky, Weather.Season season)
    {
        bool fair = sky is Weather.Kind.Clear or Weather.Kind.Hot;
        bool sunny = line.Contains("sun", StringComparison.OrdinalIgnoreCase) && !line.Contains("sunbathes") ||
                     line.Contains("Long shadows") || line.Contains("light turns gold");
        if (sunny && !fair) return false;
        if ((line.Contains("sun beats down") || line.Contains("shade is the most")) && season != Weather.Season.Summer) return false;
        if (line.Contains("Frost") && season is not (Weather.Season.Fall or Weather.Season.Winter)) return false;
        bool warmCritter = new[] { "dragonfly", "frog", "gnats", "swallow", "water bug", "lizard", "flies" }.Any(line.Contains);
        return !(warmCritter && (season == Weather.Season.Winter || sky is Weather.Kind.Rain or Weather.Kind.Storm or Weather.Kind.Snow or Weather.Kind.Cold));
    }

    /// <summary>Picks one message for the place, time of day and weather. It avoids anything said in the last several picks.</summary>
    public static string Pick(string place, int dayPart, Random rng, Queue<string> recent,
        Weather.Kind sky = Weather.Kind.Clear, Weather.Season season = Weather.Season.Spring)
    {
        var pool = new List<string>(place switch
        {
            Creek => CreekLines,
            Store => StoreLines,
            Woodlot => WoodlotLines,
            Rock => RockLines,
            _ => TownLines,
        });
        if (place is Town or Creek) pool.AddRange(ByDayPart[Math.Clamp(dayPart, 0, ByDayPart.Length - 1)]);
        pool.RemoveAll(m => !Fits(m, sky, season));
        // Weather talk is added twice, so it comes up often on a day worth talking about.
        var talk = place is Town or Creek ? SkyLines(sky)
            : place == Store && Weather.Wet(sky) && sky != Weather.Kind.Melt ? WetStoreLines
            : Array.Empty<string>();
        pool.AddRange(talk);
        pool.AddRange(talk);
        var fresh = pool.Where(m => !recent.Contains(m)).ToList();
        if (fresh.Count == 0) fresh = pool;
        var pick = fresh[rng.Next(fresh.Count)];
        recent.Enqueue(pick);
        while (recent.Count > 8) recent.Dequeue();
        return pick;
    }
}
