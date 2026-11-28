using GoldenSprings.Saving;
using NAudio.Wave;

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
    private int _musicToken;

    public GameAudio(Settings settings) => _settings = settings;

    private string? Find(string name)
    {
        foreach (var ext in new[] { ".wav", ".mp3" })
        {
            var path = Path.Combine(_folder, name + ext);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public bool Exists(string name) => Find(name) != null;

    /// <summary>Starts the sound effect and returns how long it lasts (zero if it can't be played).</summary>
    public TimeSpan Play(string name)
    {
        var path = Find(name);
        if (path == null) return TimeSpan.Zero;
        try
        {
            Stop();
            _reader = new AudioFileReader(path) { Volume = _settings.EffectsVolume / 100f };
            _output = new WaveOutEvent();
            _output.Init(_reader);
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
        if (path == null) return;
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
    }
}
