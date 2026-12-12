using GoldenSprings.Audio;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>Lets the player hear each game sound and read what it means. Enter replays; Escape goes back.</summary>
public sealed class LearnSoundsScreen : IScreen, IReadableScreen, ILetterList
{
    private readonly Announcer _speech;
    private readonly GameAudio _audio;
    private readonly Action _onBack;
    private readonly List<SoundCatalog.Entry> _sounds;
    private int _index;

    public LearnSoundsScreen(Announcer speech, GameAudio audio, Action onBack)
    {
        _speech = speech;
        _audio = audio;
        _onBack = onBack;
        _sounds = SoundCatalog.All.Where(e => audio.Exists(e.File)).ToList();
    }

    public bool HasItemFor(Keys key) => ListNavigator.StartsAny(key, _sounds.Select(s => s.Name));

    public void Enter()
    {
        _index = 0;
        if (_sounds.Count == 0)
        {
            _speech.Speak("Learn game sounds. There are no sounds to learn yet. Press Escape to go back.");
            return;
        }
        _speech.Speak("Learn game sounds. Use Up and Down to choose a sound. Press Enter to hear it again. Press Escape to go back. The first sound is " + _sounds[0].Name + ".");
    }

    public string? ReadableText =>
        "Learn game sounds\n\n" + string.Join("\n", _sounds.Select(s => $"{s.Name}: {s.Description}"));

    public bool HandleKey(Keys key, Keys modifiers)
    {
        if (key == Keys.Escape) { _audio.Stop(); _audio.StopMusic(fade: false); _audio.StopAmbient(fade: false); _onBack(); return true; }
        if (_sounds.Count == 0) return false;

        var moved = ListNavigator.Move(key, modifiers, _sounds.Select(s => s.Name).ToList(), _index);
        if (moved != null)
        {
            _index = moved.Value;
            Select();
            return true;
        }
        if (key == Keys.Enter)
        {
            Select();
            return true;
        }
        return false;
    }

    /// <summary>Says the sound's name, plays it, then describes it. Long sounds (music, loops) play softly under the description.</summary>
    private void Select()
    {
        var entry = _sounds[_index];
        var on = entry.Ambient ? _audio.AmbienceOn : entry.Music ? _audio.MusicOn : _audio.EffectsOn;
        var name = $"{entry.Name}, {_index + 1} of {_sounds.Count}.";
        _audio.StopMusic(fade: false);
        _audio.StopAmbient(fade: false);
        if (!on)
        {
            _audio.Stop();
            _speech.Speak($"{name} {entry.Description} This kind of sound is turned off right now, so you will not hear it. Turn it on in Settings.");
            return;
        }
        Func<TimeSpan> start = entry.Ambient ? () => { _audio.PlayNear(null, 0); _audio.StopAmbient(fade: false); _audio.PlayAmbient(entry.File); return TimeSpan.Zero; }
            : entry.Music ? () => { _audio.PlayMusic(entry.File); return TimeSpan.Zero; }
            : () => _audio.Play(entry.File);
        _speech.SpeakThenStartThenSpeak(name, start, entry.Description);
    }
}
