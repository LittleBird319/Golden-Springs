using GoldenSprings.Saving;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GoldenSprings.Audio;

/// <summary>
/// Plays sound effects and background music from the Sounds folder next to the game.
/// Effects and music each have their own volume (0 to 100) so nothing drowns out speech.
/// </summary>
public sealed class GameAudio : IDisposable
{
    private readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Sounds");
    private readonly Settings _settings;
    private WaveOutEvent? _output;
    private AudioFileReader? _reader;
    private WaveOutEvent? _musicOutput;
    private AudioFileReader? _musicReader;
    private WaveOutEvent? _ambOutput;
    private AudioFileReader? _ambReader;
    private string? _ambName;
    private int _musicToken;
    private int _ambToken;

    public GameAudio(Settings settings) => _settings = settings;

    /// <summary>Where the scene is: -1 hard left, 0 centre, 1 hard right. Sounds that belong to a place in the scene use it.</summary>
    public float ScenePan { get; set; }

    /// <summary>Sets where the next finds sound: -1 left, 0 centre, 1 right.</summary>
    public void SetScenePan(float pan) => ScenePan = pan;

    private static bool IsPositional(string name) =>
        name is "find-nugget" or "find-flake" or "find-sand";

    /// <summary>Wraps a source so it sits left or right when panning is on; centre sounds are left alone.</summary>
    private ISampleProvider Place(ISampleProvider source, string name)
    {
        if (!_settings.SoundPanning || ScenePan == 0f || !IsPositional(name)) return source;
        var mono = source.WaveFormat.Channels == 1 ? source : new StereoToMonoSampleProvider(source);
        return new PanningSampleProvider(mono) { Pan = Math.Clamp(ScenePan, -1f, 1f) };
    }

    private string? Find(string name)
    {
        foreach (var ext in new[] { ".wav", ".mp3" })
        {
            var path = Path.Combine(_folder, name + ext);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public bool EffectsOn => _settings.SoundsOn;
    public bool AmbienceOn => _settings.AmbienceOn;
    public bool MusicOn => _settings.MusicOn;

    /// <summary>Stops anything that has just been switched off.</summary>
    public void ApplyToggles()
    {
        if (!_settings.SoundsOn) Stop();
        if (!_settings.AmbienceOn) StopAmbient(fade: false);
        if (!_settings.MusicOn) StopMusic(fade: false);
    }

    /// <summary>Notes a sound that could not play in Documents\Golden Springs\sound-problems.txt, so a silent sound can be tracked down.</summary>
    private static void LogProblem(string text)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Golden Springs");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "sound-problems.txt"), $"{DateTime.Now:g} {text}{Environment.NewLine}");
        }
        catch (Exception) { /* never stop the game over a log */ }
    }

    public bool Exists(string name) => Find(name) != null;

    /// <summary>Starts the sound effect and returns how long it lasts (zero if it can't be played).</summary>
    public TimeSpan Play(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.SoundsOn) return TimeSpan.Zero;
        try
        {
            Stop();
            _reader = new AudioFileReader(path) { Volume = _settings.EffectsVolume / 100f };
            _output = new WaveOutEvent();
            _output.Init(Place(_reader, name).ToWaveProvider());
            _output.Play();
            return _reader.TotalTime;
        }
        catch (Exception)
        {
            return TimeSpan.Zero; // no sound device or bad file: the game still works, just silent
        }
    }

    public void Stop()
    {
        _output?.Dispose();
        _reader?.Dispose();
        _output = null;
        _reader = null;
    }

    /// <summary>Starts background music at the music volume. It plays under speech and doesn't delay it.</summary>
    public void PlayMusic(string name)
    {
        var path = Find(name);
        if (path == null || !_settings.MusicOn) return;
        try
        {
            StopMusic(fade: false);
            _musicReader = new AudioFileReader(path) { Volume = _settings.MusicVolume / 100f };
            _musicOutput = new WaveOutEvent();
            _musicOutput.Init(_musicReader);
            _musicOutput.Play();
        }
        catch (Exception) { /* silent is fine */ }
    }

    /// <summary>Stops the music, fading it out over about a second and a half if asked.</summary>
    public void StopMusic(bool fade = true)
    {
        var token = ++_musicToken;
        var reader = _musicReader;
        var output = _musicOutput;
        _musicReader = null;
        _musicOutput = null;
        if (output == null || reader == null) return;

        if (!fade)
        {
            output.Dispose();
            reader.Dispose();
            return;
        }
        FadeAndDispose(output, reader);
    }

    /// <summary>Starts a looping background sound (like the creek) at the background volume. Does nothing if it is already playing.</summary>
    public void PlayAmbient(string name)
    {
        if (_ambName == name && _ambOutput != null) return;
        var path = Find(name);
        if (path == null || !_settings.AmbienceOn) return;
        try
        {
            StopAmbient(fade: false);
            _ambReader = new AudioFileReader(path) { Volume = _settings.AmbienceVolume / 100f };
            _ambOutput = new WaveOutEvent();
            _ambOutput.Init(Place(new LoopStream(_ambReader).ToSampleProvider(), name).ToWaveProvider());
            _ambOutput.Play();
            _ambName = name;
        }
        catch (Exception ex) { LogProblem($"Background sound {name}: {ex.Message}"); }
    }

    /// <summary>Stops the background sound, fading it out over about a second and a half if asked.</summary>
    public void StopAmbient(bool fade = true)
    {
        _ambToken++;
        var reader = _ambReader;
        var output = _ambOutput;
        _ambReader = null;
        _ambOutput = null;
        _ambName = null;
        if (output == null || reader == null) return;
        if (!fade) { output.Dispose(); reader.Dispose(); return; }
        FadeAndDispose(output, reader);
    }

    /// <summary>Plays the background sound for a few seconds so the player can judge its volume.</summary>
    public void PreviewAmbient(string name)
    {
        StopAmbient(fade: false);
        PlayAmbient(name);
        var token = _ambToken;
        Task.Delay(3000).ContinueWith(_ =>
        {
            if (token == _ambToken) StopAmbient();
        }, TaskScheduler.Default);
    }

    /// <summary>Pauses everything that is playing, so the player can step away.</summary>
    public void Pause()
    {
        foreach (var o in new[] { _output, _musicOutput, _ambOutput })
            if (o?.PlaybackState == PlaybackState.Playing) o.Pause();
    }

    public void Resume()
    {
        foreach (var o in new[] { _output, _musicOutput, _ambOutput })
            if (o?.PlaybackState == PlaybackState.Paused) o.Play();
    }

    private static void FadeAndDispose(WaveOutEvent output, AudioFileReader reader)
    {
        Task.Run(async () =>
        {
            try
            {
                var start = reader.Volume;
                for (var i = 1; i <= 15; i++)
                {
                    reader.Volume = start * (1 - i / 15f);
                    await Task.Delay(100);
                }
            }
            catch (Exception) { /* already disposed */ }
            finally
            {
                output.Dispose();
                reader.Dispose();
            }
        });
    }

    /// <summary>Applies the current volume settings to whatever is playing right now.</summary>
    public void ApplyVolumes()
    {
        try
        {
            if (_reader != null) _reader.Volume = _settings.EffectsVolume / 100f;
            if (_musicReader != null) _musicReader.Volume = _settings.MusicVolume / 100f;
            if (_ambReader != null) _ambReader.Volume = _settings.AmbienceVolume / 100f;
        }
        catch (Exception) { /* sound ended while we changed it */ }
    }

    /// <summary>Plays the music for a few seconds so the player can judge the volume.</summary>
    public void PreviewMusic(string name)
    {
        PlayMusic(name);
        var token = _musicToken;
        Task.Delay(3000).ContinueWith(_ =>
        {
            if (token == _musicToken) StopMusic();
        }, TaskScheduler.Default);
    }

    public void Dispose()
    {
        Stop();
        StopMusic(fade: false);
        StopAmbient(fade: false);
    }
}
