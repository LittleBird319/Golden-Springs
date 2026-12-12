using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>Sitting in the shade. Each real second she grows one step fresher, until she is fresh or gets up.</summary>
public sealed class RestScreen : IScreen
{
    private readonly Announcer _speech;
    private readonly Character _c;
    private readonly Func<bool> _frozen;
    private readonly Action<string> _onDone;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    public RestScreen(Announcer speech, Character character, Func<bool> frozen, Action<string> onDone)
    {
        _speech = speech;
        _c = character;
        _frozen = frozen;
        _onDone = onDone;
        _timer.Tick += (_, _) =>
        {
            if (_frozen()) return;
            var word = Rules.RestASecond(_c);
            if (_c.Fatigue < 20) Stop($"{word} You get up.");
            else _speech.Speak(word);
        };
    }

    public void Enter()
    {
        _speech.Speak($"You sit down in the shade. You are {Rules.FatigueWord(_c.Fatigue)}.");
        _timer.Start();
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key is not (Keys.Escape or Keys.Enter)) return false;
        Stop($"You get up. You are {Rules.FatigueWord(_c.Fatigue)}.");
        return true;
    }

    /// <summary>Stops the timer when the game takes her somewhere else.</summary>
    public void Halt() => _timer.Stop();

    private void Stop(string said)
    {
        _timer.Stop();
        _onDone(said);
    }
}
