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

    private void Remember(string text)
    {
        if (text.Length > 1) LastSpoken = text;
    }

    public Announcer(ISpeech speech, GameAudio audio)
    {
        _speech = speech;
        _audio = audio;
    }

    public void Speak(string text, bool interrupt = true)
    {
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

    public void StopMusic() => _audio.StopMusic();

    private void CancelPending()
    {
        _pending.Cancel();
        _pending = new CancellationTokenSource();
    }
}
