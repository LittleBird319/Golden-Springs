using GoldenSprings.Characters;
using GoldenSprings.Saving;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>
/// Night: she lies down, a gentle snore and night sounds play for about thirty seconds, then morning comes with
/// the report of what she gained. Escape skips the scene and costs nothing. P pauses (the game window handles
/// that and tells this screen through isPaused, so the clock stops too).
/// </summary>
public sealed class SleepScreen : IScreen, IReadableScreen
{
    /// <summary>How long the scene lasts, not counting time paused. About ten times faster than the game clock.</summary>
    public const int SceneSeconds = 30;

    private readonly Announcer _speech;
    private readonly Character _character;
    private readonly string _before;
    private readonly Func<bool> _isPaused;
    private readonly Action<string> _onWake;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };
    private int _elapsedMs;
    private bool _done;
    private string _lastText = "";

    /// <param name="before">What to say first, such as the end of the panning session.</param>
    /// <param name="isPaused">True while the game is paused; the scene then stands still.</param>
    /// <param name="onWake">Called with the morning report once she wakes (already saved).</param>
    public SleepScreen(Announcer speech, Character character, string before, Func<bool> isPaused, Action<string> onWake)
    {
        _speech = speech;
        _character = character;
        _before = before;
        _isPaused = isPaused;
        _onWake = onWake;
        _timer.Tick += (_, _) => Tick();
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public void Enter()
    {
        _lastText = ((_before.Length > 0 ? _before + " " : "") + "You wrap yourself in your blanket and drift off to sleep. " +
                    "Press P to pause, or Escape to skip the sleep. Skipping costs you nothing.");
        _speech.Speak(_lastText);
        _speech.PlayBackground(_character.Gender == Gender.Female ? "snore-female" : "snore-male", "crickets");
        _elapsedMs = 0;
        _timer.Start();
    }

    private void Tick()
    {
        if (_done || _isPaused()) return;
        _elapsedMs += _timer.Interval;
        if (_elapsedMs >= SceneSeconds * 1000) Wake();
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Escape && modifiers == Keys.None)
        {
            Wake();
            return true;
        }
        return false;
    }

    private void Wake()
    {
        if (_done) return;
        _done = true;
        _timer.Stop();
        _timer.Dispose();
        _speech.StopAmbient();
        _speech.StopAmbientLayer();
        var report = Rules.WakeUp(_character);
        SaveStore.Save(_character);
        _lastText = report;
        _speech.LeadWith("morning");
        _onWake(report);
    }
}
