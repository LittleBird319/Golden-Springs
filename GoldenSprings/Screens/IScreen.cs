namespace GoldenSprings.Screens;

public interface IScreen
{
    /// <summary>Called when the screen becomes active. Speak the introduction here.</summary>
    void Enter();

    /// <summary>Handles a key. Return true if the key was used.</summary>
    bool HandleKey(Keys key, Keys modifiers);
}
