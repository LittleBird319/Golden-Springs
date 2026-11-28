using GoldenSprings.Characters;

namespace GoldenSprings.World;

/// <summary>Small happenings at the creek while she pans.</summary>
public static class CreekEvents
{
    public sealed record Effect(string Text, int Grains = 0, int Pans = 0, int Cents = 0, int Thirst = 0);

    public const int ChancePercent = 10;
    public const int MaxPerSession = 2;

    public static Effect Roll(Character c, Random rng)
    {
        switch (rng.Next(7))
        {
            case 0:
                return new Effect("Something heavier than gravel clunks against the pan. It is a small nugget!", Grains: rng.Next(12, 26));
            case 1:
                return new Effect("A stranger on the bank watches you work and says your wrist is too stiff. You loosen up, and you feel steadier. You gain one more pan.", Pans: 1);
            case 2:
                return new Effect("A cold rain sweeps down the valley. You are soaked and it takes the heart out of you, but at least you can drink your fill. You lose one pan.", Pans: -1, Thirst: -100);
            case 3:
                return new Effect("A glint in the sand turns out to be a copper cent, lost by some earlier digger. You pocket it.", Cents: 1);
            case 4:
                return new Effect("A heron stalks the shallows and stares at you as if you owe it money. It leaves without a fish.");
            case 5:
                return Gear.Has(c, Gear.Boots)
                    ? new Effect("A slick stone turns under your foot, but your leather boots grip and you stay upright.")
                    : new Effect("A slick stone turns under your foot. You catch yourself, but you wrench your ankle and lose one pan.", Pans: -1);
            default:
                return new Effect("Mosquitoes find you in the still water. They bite, and the work makes you thirstier.", Thirst: 10);
        }
    }
}
