using GoldenSprings.Audio;
using GoldenSprings.Saving;

namespace GoldenSprings.Speech;

/// <summary>
/// Speech plus sound. A sound plays first and the words follow when it ends, so nothing talks over it.
/// Any newer speech cancels words still waiting for a sound to finish.
/// </summary>
public sealed class Announcer : ISpeech
{
    private readonly ISpeech _speech;
    private readonly GameAudio _audio;
    private readonly Settings _settings;
    private CancellationTokenSource _pending = new();

    /// <summary>Raised with each full sentence the game speaks, so the window can keep the current text where a screen reader can read it.</summary>
    public event Action<string>? Said;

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
        Said?.Invoke(text);
        if (_history.Count > 0 && _history[^1] == text) return;
        _history.Add(text);
        if (_history.Count > HistoryLimit) _history.RemoveAt(0);
    }

    /// <summary>Speaks a menu item while the player moves about a list. It is not kept in the history.</summary>
    public void Browse(string text)
    {
        if (WaitForAmbient(() => Browse(text))) return;
        if (_leadSounds != null && text.Length > 1)
        {
            var lead = _leadSounds;
            _leadSounds = null;
            SoundsThenSpeak(lead, text);
            return;
        }
        if (text.Length > 1) { LastSpoken = text; Said?.Invoke(text); }
        CancelPending();
        _speech.Speak(text, true);
    }

    /// <summary>
    /// A small ambient message. It waits its turn behind whatever is being said, goes into the history so it can be copied,
    /// and leaves the "last said" text alone so Ctrl+R still shows what the player was working on.
    /// </summary>
    public void Ambient(string text)
    {
        if (_history.Count == 0 || _history[^1] != text) _history.Add(text);
        if (_history.Count > HistoryLimit) _history.RemoveAt(0);
        // A guess at how long it takes to say, so a meal or a drink can wait for it instead of cutting it off.
        var now = DateTime.UtcNow;
        _ambientUntil = (_ambientUntil > now ? _ambientUntil : now).AddMilliseconds(500 + text.Length * 65);
        _speech.Speak(text, false);
    }

    private DateTime _ambientUntil = DateTime.MinValue;
    private bool _letAmbientFinish;
    private readonly SynchronizationContext? _ui = SynchronizationContext.Current;

    /// <summary>
    /// Eating and drinking words wait for an ambient message that is still being said, so it isn't cut off. Returns true when
    /// the speech has been put off, and it will run again once the message is done.
    /// </summary>
    private bool WaitForAmbient(Action again)
    {
        if (!_letAmbientFinish) return false;
        _letAmbientFinish = false;
        var wait = _ambientUntil - DateTime.UtcNow;
        if (wait <= TimeSpan.Zero || wait > TimeSpan.FromSeconds(15)) return false;
        var token = _pending.Token;
        var lead = _leadSounds;
        Task.Delay(wait, token).ContinueWith(t =>
        {
            if (t.IsCanceled) return;
            void Run() { if (lead != null && _leadSounds == null) _leadSounds = lead; again(); }
            if (_ui != null) _ui.Post(_ => Run(), null); else Run();
        }, TaskScheduler.Default);
        return true;
    }

    public Announcer(ISpeech speech, GameAudio audio, Settings settings)
    {
        _speech = speech;
        _audio = audio;
        _settings = settings;
    }

    private string[]? _leadSounds;

    /// <summary>The next thing spoken waits for this sound to finish first. Used for the goal chime.</summary>
    public void LeadWith(params string[] sounds)
    {
        _leadSounds = sounds;
        NoteFood(sounds);
    }

    private void NoteFood(string[] sounds)
    {
        if (sounds.Any(s => s is "eat" or "drink" or "coffee")) _letAmbientFinish = true;
    }

    /// <summary>Adds sounds after any already waiting to lead the next speech.</summary>
    public void AlsoLeadWith(params string[] sounds)
    {
        _leadSounds = (_leadSounds ?? Array.Empty<string>()).Concat(sounds).ToArray();
        NoteFood(sounds);
    }

    public bool EffectsOn => _audio.EffectsOn;

    /// <summary>Where place sounds sit: -1 left, 0 centre, 1 right.</summary>
    public void SetScenePan(float pan) => _audio.SetScenePan(pan);

    /// <summary>Keeps a line in the history and for Ctrl+R without speaking it, for lines the player hears as a recording.</summary>
    public void Note(string text) => Remember(text);

    public bool HasSound(string name) => _audio.Exists(name);

    public TimeSpan LengthOf(string name) => _audio.LengthOf(name);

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
        if (interrupt && WaitForAmbient(() => Speak(text, interrupt))) return;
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

    /// <summary>Plays the sound, then speaks the text once the sound has finished (or together with it, if the player chose that).</summary>
    public void SoundThenSpeak(string sound, string text) => SoundsThenSpeak(new[] { sound }, text);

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
    /// Plays several sounds, then speaks. The player's settings decide two things: whether speech waits for the sounds or talks
    /// with them, and whether the sounds play one after another or layered on top of each other.
    /// A newer sound or speech cancels what is left.
    /// </summary>
    public void SoundsThenSpeak(string[] sounds, string text)
    {
        Remember(text);
        CancelPending();
        _speech.Stop();
        _audio.Stop();
        var token = _pending.Token;
        bool together = _settings.SpeechWithSounds;
        if (together) _speech.Speak(text);

        if (_settings.LayerSounds && sounds.Count(World.VoiceLines.IsVoice) < 2)
        {
            var longest = TimeSpan.Zero;
            foreach (var sound in sounds)
            {
                var length = _audio.PlayLayer(sound);
                if (length > longest) longest = length;
            }
            if (!together)
            {
                if (longest == TimeSpan.Zero) _speech.Speak(text);
                else Task.Delay(longest).ContinueWith(_ =>
                {
                    if (!token.IsCancellationRequested) _speech.Speak(text);
                }, TaskScheduler.Default);
            }
            return;
        }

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
                if (!together && !token.IsCancellationRequested) _speech.Speak(text);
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

    /// <summary>Plays a sound after a short wait, on its own, so words and other sounds starting meanwhile can't cut it off.</summary>
    public void PlayKeptAfter(string sound, int delayMs) =>
        Task.Delay(delayMs).ContinueWith(_ => _audio.PlayKeep(sound), TaskScheduler.Default);

    public void PlayMusic(string name) => _audio.PlayMusic(name);

    public void PlayAmbient(string name) => _audio.PlayAmbient(name);

    public void StopAmbient() => _audio.StopAmbient();

    /// <summary>Plays a sound effect without touching speech. For footsteps.</summary>
    public void PlayEffect(string sound) => _audio.Play(sound);

    public void PlayBackground(string main, string? layer = null) => _audio.PlayBackground(main, layer);

    public void PlayNear(string? place, float nearness, float creek = 0f) => _audio.PlayNear(place, nearness, creek);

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
