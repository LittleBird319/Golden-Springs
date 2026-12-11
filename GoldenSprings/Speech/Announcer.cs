using GoldenSprings.Audio;

namespace GoldenSprings.Speech;

/// <summary>
/// Speech plus sound. A sound plays first and the words follow when it ends, so nothing talks over it.
/// Any newer speech cancels words still waiting for a sound to finish.
/// </summary>
public sealed class Announcer : ISpeech
{
    private readonly ISpeech _speech;
    private readonly GameAudio _audio;
    private CancellationTokenSource _pending = new();

    /// <summary>The last full sentence spoken (single letters from typing echo don't count). Ctrl+R shows it.</summary>
    public string LastSpoken { get; private set; } = "";

    private readonly List<string> _history = new();
    private const int HistoryLimit = 300;

    /// <summary>What the game has said this session, oldest first. Ctrl+H shows it.</summary>
    public IReadOnlyList<string> History => _history;

    private void Remember(string text)
    {
        if (text.Length <= 1) return;
        LastSpoken = text;
        if (_history.Count > 0 && _history[^1] == text) return;
        _history.Add(text);
        if (_history.Count > HistoryLimit) _history.RemoveAt(0);
    }

    /// <summary>Speaks a menu item while the player moves about a list. It is not kept in the history.</summary>
    public void Browse(string text)
    {
        if (_leadSounds != null && text.Length > 1)
        {
            var lead = _leadSounds;
            _leadSounds = null;
            SoundsThenSpeak(lead, text);
            return;
        }
        if (text.Length > 1) LastSpoken = text;
        CancelPending();
        _speech.Speak(text, true);
    }

    public Announcer(ISpeech speech, GameAudio audio)
    {
        _speech = speech;
        _audio = audio;
    }

    private string[]? _leadSounds;

    /// <summary>The next thing spoken waits for this sound to finish first. Used for the goal chime.</summary>
    public void LeadWith(params string[] sounds) => _leadSounds = sounds;

    /// <summary>Adds sounds after any already waiting to lead the next speech.</summary>
    public void AlsoLeadWith(params string[] sounds) => _leadSounds = (_leadSounds ?? Array.Empty<string>()).Concat(sounds).ToArray();

    public bool EffectsOn => _audio.EffectsOn;

    /// <summary>Where place sounds sit: -1 left, 0 centre, 1 right.</summary>
    public void SetScenePan(float pan) => _audio.SetScenePan(pan);

    /// <summary>Keeps a line in the history and for Ctrl+R without speaking it, for lines the player hears as a recording.</summary>
    public void Note(string text) => Remember(text);

    public bool HasSound(string name) => _audio.Exists(name);

    /// <summary>Plays a sound with no speech. The text is kept for Ctrl+R and the history.</summary>
    public void SoundOnly(string sound, string text)
    {
        Remember(text);
        CancelPending();
        _speech.Stop();
        _audio.Play(sound);
    }

    public void Speak(string text, bool interrupt = true)
    {
        if (_leadSounds != null && text.Length > 1)
        {
            var lead = _leadSounds;
            _leadSounds = null;
            SoundsThenSpeak(lead, text);
            return;
        }
        Remember(text);
        if (interrupt) CancelPending();
        _speech.Speak(text, interrupt);
    }

    public void Stop()
    {
        CancelPending();
        _speech.Stop();
    }

    public Task SpeakAndWaitAsync(string text)
    {
        Remember(text);
        CancelPending();
        return _speech.SpeakAndWaitAsync(text);
    }

    /// <summary>Plays the sound, then speaks the text once the sound has finished.</summary>
    public void SoundThenSpeak(string sound, string text)
    {
        Remember(text);
        CancelPending();
        _speech.Stop();
        var length = _audio.Play(sound);
        if (length == TimeSpan.Zero)
        {
            _speech.Speak(text);
            return;
        }
        var token = _pending.Token;
        Task.Delay(length).ContinueWith(_ =>
        {
            if (!token.IsCancellationRequested) _speech.Speak(text);
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// Speaks the first words, then starts something (usually a sound) once they are said, then speaks the rest.
    /// The start returns how long to wait before the rest: the sound's length, or zero to speak over it.
    /// Newer speech or sound cancels whatever is still waiting.
    /// </summary>
    public void SpeakThenStartThenSpeak(string first, Func<TimeSpan> start, string then)
    {
        Remember(first + " " + then);
        CancelPending();
        _speech.Stop();
        _audio.Stop();
        var token = _pending.Token;
        Task.Run(async () =>
        {
            try
            {
                await _speech.SpeakAndWaitAsync(first);
                if (token.IsCancellationRequested) return;
                var length = start();
                if (length > TimeSpan.Zero) await Task.Delay(length, token);
                if (!token.IsCancellationRequested) _speech.Speak(then);
            }
            catch (OperationCanceledException) { /* the player moved on */ }
        });
    }

    /// <summary>Plays several sounds one after another, then speaks. A newer sound or speech cancels what is left.</summary>
    public void SoundsThenSpeak(string[] sounds, string text)
    {
        Remember(text);
        CancelPending();
        _speech.Stop();
        _audio.Stop();
        var token = _pending.Token;
        Task.Run(async () =>
        {
            try
            {
                foreach (var sound in sounds)
                {
                    if (token.IsCancellationRequested) return;
                    var length = _audio.Play(sound);
                    if (length > TimeSpan.Zero) await Task.Delay(length, token);
                }
                if (!token.IsCancellationRequested) _speech.Speak(text);
            }
            catch (OperationCanceledException) { /* a newer sound took over */ }
        });
    }

    /// <summary>Plays a sound and speaks at the same time (for ambience under the words).</summary>
    public void SoundWithSpeech(string sound, string text)
    {
        Remember(text);
        CancelPending();
        _speech.Stop();
        _audio.Play(sound);
        _speech.Speak(text);
    }

    public void PlayMusic(string name) => _audio.PlayMusic(name);

    public void PlayAmbient(string name) => _audio.PlayAmbient(name);

    public void StopAmbient() => _audio.StopAmbient();

    public void PlayBackground(string main, string? layer = null) => _audio.PlayBackground(main, layer);

    public void PlayAmbientLayer(string name) => _audio.PlayAmbientLayer(name);

    public void StopAmbientLayer() => _audio.StopAmbientLayer();

    public void StopMusic() => _audio.StopMusic();

    private void CancelPending()
    {
        _pending.Cancel();
        _pending = new CancellationTokenSource();
    }
}

public static class SpeechBrowse
{
    /// <summary>Speaks list navigation without filling the history.</summary>
    public static void Browse(this ISpeech speech, string text)
    {
        if (speech is Announcer a) a.Browse(text);
        else speech.Speak(text);
    }
}
