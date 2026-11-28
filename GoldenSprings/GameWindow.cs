using GoldenSprings.Characters;
using GoldenSprings.Screens;
using GoldenSprings.Speech;

namespace GoldenSprings;

/// <summary>The single window. Keys go to the active screen; everything is spoken.</summary>
public sealed class GameWindow : Form
{
    private readonly ISpeech _speech = new SapiSpeech();
    private IScreen _screen = null!;
    private CharacterCreationScreen? _creation;

    public GameWindow()
    {
        Text = "Golden Springs: From Gold to the Stars";
        KeyPreview = true;
        Width = 480;
        Height = 240;
        Shown += (_, _) => ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        Go(new MenuScreen(_speech, "Golden Springs: From Gold to the Stars", new()
        {
            ("New game", StartNewGame),
            ("Quit", Close),
        }));
    }

    private void StartNewGame()
    {
        _creation = new CharacterCreationScreen(_speech, OnCharacterReady);
        Go(_creation);
    }

    private void OnCharacterReady(Character character)
    {
        _creation = null;
        // The opening sequence comes next; for now return to the menu so the flow can be tested.
        _speech.Speak($"{character.Name} is ready. The opening is not built yet.", interrupt: false);
        ShowMainMenu();
    }

    private void Go(IScreen screen)
    {
        _screen = screen;
        _screen.Enter();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_screen.HandleKey(e.KeyCode, e.Modifiers))
        {
            e.Handled = true;
            e.SuppressKeyPress = _creation == null || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Back;
        }
        base.OnKeyDown(e);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (_creation != null)
        {
            _creation.TypeCharacter(e.KeyChar);
            e.Handled = true;
        }
        base.OnKeyPress(e);
    }
}
