using GoldenSprings.Audio;
using GoldenSprings.Saving;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>Up/Down to move, Enter (or Space) to change a setting, Escape to go back.</summary>
public sealed class SettingsScreen : IScreen, ILetterList
{
    private readonly ISpeech _speech;
    private readonly Settings _settings;
    private readonly Action _onBack;
    private readonly List<(string Name, Func<string> Value, Action Change, Action<int>? Adjust)> _items;
    private readonly GameAudio _audio;
    private int _index;

    public SettingsScreen(ISpeech speech, Settings settings, SpeechRouter router, GameAudio audio, Action onBack)
    {
        _speech = speech;
        _settings = settings;
        _onBack = onBack;
        _audio = audio;
        _items = new()
        {
            ("Morning report",
                () => _settings.MorningReport ? "on, it is read to you every morning" : "off, you are told to press Shift+R to hear it",
                () => _settings.MorningReport = !_settings.MorningReport, null),
            ("Street coordinates",
                () => _settings.Coordinates ? "on, the question mark key and the map also give coordinates. The X key always does" : "off",
                () => _settings.Coordinates = !_settings.Coordinates, null),
            ("Keyboard echo when typing",
                () => _settings.KeyboardEcho ? "on" : "off",
                () => _settings.KeyboardEcho = !_settings.KeyboardEcho, null),
            ("Speech output",
                router.Describe,
                () => _settings.SpeechOutput = (SpeechOutput)(((int)_settings.SpeechOutput + 1) % 3), null),
            ("Check for updates when the game starts",
                () => _settings.AutoCheckUpdates ? "on, you are told when a new version is out" : "off",
                () => _settings.AutoCheckUpdates = !_settings.AutoCheckUpdates, null),
            ("Gather left-behind gold automatically after selling",
                () => _settings.AutoGatherGold ? "on, gold left at the creek or the rock face goes into your poke when you get back there" : "off, you gather it yourself where you left it",
                () => _settings.AutoGatherGold = !_settings.AutoGatherGold, null),
            ("Share with your partner automatically",
                () => _settings.AutoShare ? "on, a good cleanup gives your partner a dime, and you hear the coins" : "off, you choose whether to share",
                () => _settings.AutoShare = !_settings.AutoShare, null),
            ("Sound placement of finds",
                () => _settings.SoundPanning ? "on, each find lands to your left, centre or right" : "off, finds are centred",
                () => _settings.SoundPanning = !_settings.SoundPanning, null),
            ("Spoken words for eating and drinking",
                () => _settings.FoodWords ? "on, you hear what was eaten or drunk, for you and your animals" : "off, you hear just the sounds",
                () => _settings.FoodWords = !_settings.FoodWords, null),
            ("How you are, after eating and drinking",
                () => _settings.ConditionAfterFood ? "on, you hear everything the H key tells you" : "off, you hear one short line",
                () => _settings.ConditionAfterFood = !_settings.ConditionAfterFood, null),
            ("How-to hints",
                () => _settings.HintsOn ? "on, they fade out as you gain experience" : "off, no how-to hints are spoken",
                () => _settings.HintsOn = !_settings.HintsOn, null),
            ("Weather",
                () => _settings.Weather switch
                {
                    World.Weather.Level.Gentle => "gentle, you see and hear it but it costs you nothing",
                    World.Weather.Level.Off => "off, every day is clear",
                    _ => "true to life, bad weather makes things harder",
                },
                () => World.Weather.Setting = _settings.Weather = (World.Weather.Level)(((int)_settings.Weather + 1) % 3), null),
            ("Skimming at cleanup",
                () => _settings.Skimming ? "on, a light-fingered partner may keep some gold" : "off, every partner is honest",
                () => _settings.Skimming = !_settings.Skimming, null),
            ("Character voices",
                () => _settings.CharacterVoices ? "on, you hear the townspeople speak" : "off, their words are spoken by your screen reader or the Windows voice",
                () => _settings.CharacterVoices = !_settings.CharacterVoices, null),
            ("Test scoop, T",
                () => _settings.ScoopFeedback switch
                {
                    ScoopFeedback.SoundAndSpeech => "sound and speech",
                    ScoopFeedback.SoundOnly => "sound only, the more glints you hear, the richer the spot",
                    _ => "speech only",
                },
                () => _settings.ScoopFeedback = (ScoopFeedback)(((int)_settings.ScoopFeedback + 1) % 3), null),
            ("Ambient town messages",
                () => _settings.AmbientMinutes == 0 ? "off, no ambient messages" : $"on, about one every {_settings.AmbientMinutes} minutes of play",
                () => _settings.AmbientMinutes = _settings.AmbientMinutes switch { 0 => 5, 5 => 10, 10 => 15, 15 => 20, _ => 0 }, null),
            ("Speech and sounds",
                () => _settings.SpeechWithSounds ? "together, speech starts while the sound is still playing" : "one after the other, speech waits for the sound to finish",
                () => _settings.SpeechWithSounds = !_settings.SpeechWithSounds, null),
            ("Several sounds at once",
                () => _settings.LayerSounds ? "on, the sounds of one moment layer on top of each other" : "off, the sounds of one moment play one after another",
                () => _settings.LayerSounds = !_settings.LayerSounds, null),
            ("Sound effects, F5",
                () => _settings.SoundsOn ? "on" : "off",
                () => { _settings.SoundsOn = !_settings.SoundsOn; _audio.ApplyToggles(); }, null),
            ("Background sounds, F6",
                () => _settings.AmbienceOn ? "on" : "off",
                () => { _settings.AmbienceOn = !_settings.AmbienceOn; _audio.ApplyToggles(); }, null),
            ("Music, F7",
                () => _settings.MusicOn ? "on" : "off",
                () => { _settings.MusicOn = !_settings.MusicOn; _audio.ApplyToggles(); }, null),
            ("Sound effects volume",
                () => $"{_settings.EffectsVolume} percent",
                () => ChangeEffects(10, wrap: true),
                dir => ChangeEffects(dir * 10, wrap: false)),
            ("Background sound volume",
                () => $"{_settings.AmbienceVolume} percent",
                () => ChangeAmbience(10, wrap: true),
                dir => ChangeAmbience(dir * 10, wrap: false)),
            ("Music volume",
                () => $"{_settings.MusicVolume} percent",
                () => ChangeMusic(10, wrap: true),
                dir => ChangeMusic(dir * 10, wrap: false)),
        };
    }

    public void Enter()
    {
        _index = 0;
        _speech.Speak($"Settings. {Describe()}. Enter changes a setting. For volume, Left and Right lower and raise it. Escape goes back.");
    }

    public bool HasItemFor(Keys key) => ListNavigator.StartsAny(key, _items.Select(i => i.Name));

    public bool HandleKey(Keys key, Keys modifiers)
    {
        var moved = ListNavigator.Move(key, modifiers, _items.Select(i => i.Name).ToList(), _index);
        if (moved != null)
        {
            _index = moved.Value;
            _speech.Browse(Describe());
            return true;
        }

        if ((key == Keys.Left || key == Keys.Right) && _items[_index].Adjust != null)
        {
            _items[_index].Adjust!(key == Keys.Right ? 1 : -1);
            _settings.Save();
            _speech.Browse(Describe());
            return true;
        }

        switch (key)
        {
            case Keys.Enter:
            case Keys.Space:
                _items[_index].Change();
                _settings.Save();
                _speech.Browse(Describe());
                return true;
            case Keys.Escape:
                _onBack();
                return true;
        }
        return false;
    }

    private static int Step(int value, int delta, bool wrap)
    {
        var next = value + delta;
        if (next > 100) return wrap ? 0 : 100;
        if (next < 0) return 0;
        return next;
    }

    private void ChangeEffects(int delta, bool wrap)
    {
        _settings.EffectsVolume = Step(_settings.EffectsVolume, delta, wrap);
        _audio.ApplyVolumes();
        _audio.Play("dice-roll");
    }

    private void ChangeAmbience(int delta, bool wrap)
    {
        _settings.AmbienceVolume = Step(_settings.AmbienceVolume, delta, wrap);
        _audio.ApplyVolumes();
        _audio.PreviewAmbient("creek");
    }

    private void ChangeMusic(int delta, bool wrap)
    {
        _settings.MusicVolume = Step(_settings.MusicVolume, delta, wrap);
        _audio.ApplyVolumes();
        _audio.PreviewMusic("opening-music");
    }

    private string Describe() =>
        $"{_items[_index].Name}, {_items[_index].Value()}, {_index + 1} of {_items.Count}";
}
