namespace GoldenSprings.Audio;

/// <summary>Every sound the player should learn, with a plain-language description.</summary>
public static class SoundCatalog
{
    public sealed record Entry(string File, string Name, string Description, bool Music = false, bool Ambient = false);

    public static readonly IReadOnlyList<Entry> All = new List<Entry>
    {
        new("opening-music", "Opening music", "Gentle folk music with guitar, fiddle and banjo. It plays softly under the story when your adventure begins.", Music: true),
        new("dice-roll", "Dice roll", "Dice rattling and tumbling. You hear this each time you roll your character's stats."),
        new("scale-settle", "Even split", "A soft stack settling into place. You hear this when you choose an even split of your stats."),
        new("creek", "Creek", "Water bubbling over stones. It loops softly in the background while you pan for gold in Golden Springs creek.", Ambient: true),
        new("goal-chime", "Goal chime", "A bright rising chime, like a little bell. You hear this when you finish a goal."),
        new("test-scoop-0", "Test scoop, very poor", "Water swishing in the pan and nothing more. The T key plays this when a spot looks very poor."),
        new("test-scoop-2", "Test scoop, fair", "The swish, then two small glints like tiny bells. The more glints, the richer the spot."),
        new("test-scoop-4", "Test scoop, rich", "The swish, then four glints in a row. This means a rich spot."),
        new("pan-swirl", "Pan swirl", "Water and gravel swirling in your pan. You hear this each time you pan."),
        new("find-nugget", "Nugget", "A heavy clunk and ring of gold in the pan. A nugget is a find of twelve grains or more."),
        new("find-flake", "Flake", "A bright shower of tiny tinkles. This is a flake of gold in the pan."),
        new("find-sand", "Sand", "Wet sand and gravel sloshing out of the pan. This means no gold this time."),
        new("cheer-female", "Female cheer", "A happy cheer from a woman. It plays after a pan with gold in it, if your character is a woman."),
        new("sigh-female", "Woman disappointed", "A woman saying aw, shoot. It plays after a pan with no gold, if your character is a woman."),
        new("cheer-male", "Male cheer", "A happy cheer from a man. It plays after a pan with gold in it, if your character is a man."),
        new("sigh-male", "Man disappointed", "A man saying aw, shoot. It plays after a pan with no gold, if your character is a man."),
        new("eat", "Eating", "Chewing and swallowing. You hear this when you eat a meal or bread and bacon."),
        new("drink", "Drinking", "Gulping cold creek water. You hear this when you drink from the creek."),
        new("snore-female", "Sleeping, woman", "A slow, steady snore. It loops while a woman sleeps at night, with crickets.", Ambient: true),
        new("snore-male", "Sleeping, man", "A deep, slow snore. It loops while a man sleeps at night, with crickets.", Ambient: true),
        new("crickets", "Crickets", "A field cricket chirping in the dark. It sings along with the snore while your character sleeps.", Ambient: true),
        new("town", "Town", "Wind in the trees, birds and insects. It plays softly while you are in town, between trips to the creek.", Ambient: true),
        new("store-clock", "General store", "A tall clock ticking. You hear it inside Hattie Mercer's general store.", Ambient: true),
        new("store-fire", "Store stove", "A fire crackling in the stove. It plays softly under the clock in the general store.", Ambient: true),
        new("woodlot", "Woodlot", "Birdsong in the forest. It plays while you chop wood at the woodlot.", Ambient: true),
        new("rockface", "Rock face", "Wind sweeping over the hillside. It plays while you work the rock face with a pick.", Ambient: true),
        new("boarding-house", "Boarding house", "Folks talking over their plates. You hear it inside Widow Bell's boarding house.", Ambient: true),
        new("assayer", "Assayer's office", "Coins dropping into a clay pot. You hear it in Ezra Penny's office.", Ambient: true),
        new("sawmill", "Sawmill", "A small sawmill at work. You hear it at the sawmill, and as you walk near.", Ambient: true),
        new("cabin", "Cabin site", "Birds and wind in the trees. You hear it at your cabin, and as you walk near.", Ambient: true),
        new("goose", "Golden Goose", "A small room with people in it. You hear it inside the Golden Goose, and as you walk near.", Ambient: true),
        new("morning", "Morning", "A rooster crows and birds sing. You hear this when you wake up."),
        new("wade-in", "Wading in", "Boots splashing into the creek. You hear this when you start panning."),
        new("wade-out", "Climbing out", "Dripping boots climbing out of the creek. You hear this when you stop panning."),
        new("door-open", "Door opening", "A wooden door swinging open. You hear this when a door opens."),
        new("door-close", "Door closing", "A wooden door shutting. You hear this when a door closes."),
        new("log-stack", "Logs being stacked", "Heavy logs knocking down onto the pile. You hear this when you stack logs at your cabin site."),
        new("axe-hit", "Axe hit", "A sharp chop as the axe bites into wood. You hear this when your swing lands."),
        new("axe-miss", "Axe miss", "A deep whoosh of an axe swinging through the air. You hear this when your swing misses."),
        new("tree-shudder", "Tree shudder", "A deep thud and a low wooden shiver. You hear this when a heavy blow shakes the whole tree."),
        new("wood-groan", "Wood groaning", "A long, low groan of wood under strain. You hear this when the tree is weakening."),
        new("chips-fly", "Chips flying", "A quick scatter of wood chips. You hear this right after the groan."),
        new("tree-creak", "Tree creaking and leaning", "A slow creak as the trunk starts to lean. You hear this just before the tree comes down."),
        new("tree-fall", "Tree falling", "The crack and crash of a tree hitting the ground, after the shout of timber."),
        new("timber-female", "Timber, woman", "A woman shouting timber. You hear it when your tree falls, if your character is a woman."),
        new("timber-male", "Timber, man", "A man shouting timber. You hear it when your tree falls, if your character is a man."),
        new("goose-honk", "Goose honk", "A goose honking as you open the door of the Golden Goose."),
        new("footsteps", "Footsteps", "Boots walking on dirt and gravel. You hear this when you travel."),
    };
}
