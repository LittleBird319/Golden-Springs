namespace GoldenSprings.Screens;

/// <summary>
/// A screen with a list that can be searched by first letter. When an item starts with the letter pressed, the list gets it;
/// otherwise the letter keeps its shortcut. Shift with the letter is always the shortcut.
/// </summary>
public interface ILetterList
{
    bool HasItemFor(Keys key);
}
