using GoldenSprings.Audio;
using GoldenSprings.Characters;
using GoldenSprings.Screens;
using GoldenSprings.Speech;

namespace GoldenSprings;

/// <summary>The single window. Keys go to the active screen; everything is spoken.</summary>
public sealed class GameWindow : Form
{
    private readonly GameAudio _audio = new();
    private readonly Announcer _speech;
    private IScreen _screen = null!;
    private CharacterCreationScreen? _creation;

    public GameWindow()
    {
        _speech = new Announcer(new SapiSpeech(), _audio);
        Text = "Golden Springs: From Gold to the Stars";
        KeyPreview = true;
        Width = 480;
        Height = 240;
        Shown += (_, _) => ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        _creation = null;
        Go(new MenuScreen(_speech, "Golden Springs: From Gold to the Stars", new()
        {
            ("New game", StartNewGame),
            ("Check for updates", CheckForUpdates),
            ("Quit", Close),
        }));
    }

    private void StartNewGame()
    {
        _creation = new CharacterCreationScreen(_speech, OnCharacterReady, ShowMainMenu);
        Go(_creation);
    }

    private void OnCharacterReady(Character character)
    {
        _creation = null;
        // The opening sequence comes next; for now return to the menu so the flow can be tested.
        Go(new MenuScreen(_speech, $"{character.Name} is ready. The opening is not built yet", new()
        {
            ("Back to the main menu", ShowMainMenu),
        }, ShowMainMenu));
    }

    private async void CheckForUpdates()
    {
        _speech.Speak("Checking for updates.");
        try
        {
            var update = await Updater.CheckAsync();
            if (update == null)
            {
                _speech.Speak($"You have the latest version, {Updater.Describe(Updater.CurrentVersion)}.");
                return;
            }
            await _speech.SpeakAndWaitAsync($"Version {Updater.Describe(update.Version)} is available. Downloading it now.");
            var installer = await Updater.DownloadAsync(update);
            await _speech.SpeakAndWaitAsync("The update is downloaded. The game will close now, install the update, and open again by itself. This takes a few seconds.");
            Updater.StartInstaller(installer);
            Close();
        }
        catch (Exception)
        {
            _speech.Speak("I couldn't reach GitHub to check for updates. Please try again later.");
        }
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
