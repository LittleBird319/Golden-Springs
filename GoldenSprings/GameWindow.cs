using System.Runtime.InteropServices;
using GoldenSprings.Audio;
using GoldenSprings.Characters;
using GoldenSprings.Saving;
using GoldenSprings.Screens;
using GoldenSprings.Opening;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings;

/// <summary>The single window. Keys go to the active screen; everything is spoken.</summary>
public sealed partial class GameWindow : Form
{
    private readonly SpeechRouter _router;
    private readonly Announcer _speech;
    private readonly Settings _settings = Settings.Load();
    private readonly GameAudio _audio;
    private Character? _character;
    private IScreen _screen = null!;
    private CharacterCreationScreen? _creation;
    private bool _inWorld;
    private bool _inOpening;
    private bool _paused;
    private readonly TextBox _focusBox;
    private MenuScreen? _storeScreen;
    private readonly Dictionary<string, int> _haggleFailures = new(); // by merchant, until she is back out on the street
    private readonly System.Windows.Forms.Timer _ambientTimer = new() { Interval = 1000 };
    private readonly Queue<string> _recentAmbient = new();
    private readonly Random _ambientRng = new();
    private int _ambientElapsed, _ambientTarget, _ambientMinutes;

    /// <summary>Keeps the current text in the window's one line, where a screen reader can read it on request.</summary>
    private void ShowCurrent(string text)
    {
        if (_focusBox.IsDisposed) return;
        _focusBox.Text = text.Replace("\r", " ").Replace("\n", " ");
        _focusBox.Select(0, 0);
        FocusForScreen();
    }

    /// <summary>
    /// On the street the keyboard sits on an empty pad: in the text box, a screen reader reads the box's line again at every
    /// arrow step. Everywhere else it sits on the box, so "say line" has something to read.
    /// </summary>
    private void FocusForScreen()
    {
        Control wanted = _screen is WalkScreen ? _walkPad : _focusBox;
        if (ActiveControl != wanted && _dialogsOpen == 0) ActiveControl = wanted;
    }

    /// <summary>Holds the keyboard while she walks. It has no text, so arrows have nothing to read.</summary>
    private sealed class WalkPad : Control
    {
        public WalkPad()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = false;
            AccessibleName = "Main Street";
            Size = new Size(1, 1);
        }

        protected override bool IsInputKey(Keys keyData) => true;
    }

    private readonly WalkPad _walkPad = new() { Location = new Point(0, 60) };

    /// <summary>
    /// A picture of where she is, for people who can see. It can't take the keyboard and has nothing for a screen reader.
    /// </summary>
    private readonly PictureBox _picture = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.FromArgb(43, 29, 18),
        TabStop = false,
        AccessibleRole = AccessibleRole.None,
    };

    private readonly Dictionary<string, Image?> _pictures = new();

    private string PictureName()
    {
        if (_screen is SleepScreen) return "night";
        if (_scene != null && _screen is MenuScreen or NameScreen) return _scene;
        if (!_inWorld || _inOpening || _character == null) return "title";
        return _screen switch
        {
            PanningScreen or RockerScreen => CreekPicture(),
            ChoppingScreen => "woodlot",
            MiningScreen => "rock-face",
            _ => _placeId switch
            {
                null => "street",
                Place.Cabin => _character.HasCabin ? "cabin" : "cabin-site",
                Place.Creek => CreekPicture(),
                var id => id, // the other pictures are named after their places
            },
        };
    }

    private string CreekPicture() => _water.Water switch
    {
        "Bend" => "creek-bend",
        "Rocky gravel bar" => "gravel-bar",
        "Your claim" => "claim-ground",
        _ => "creek",
    };

    private void ShowPicture()
    {
        var name = PictureName();
        if (!_pictures.TryGetValue(name, out var image))
        {
            try { image = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "Pictures", name + ".png")); }
            catch (Exception) { image = null; /* a picture is a nicety; never stop the game over it */ }
            _pictures[name] = image;
        }
        if (!ReferenceEquals(_picture.Image, image)) _picture.Image = image;
    }

    /// <summary>Where she is, for the ambient messages.</summary>
    private string AmbientPlace() => _screen switch
    {
        PanningScreen or RockerScreen => Ambient.Creek,
        ChoppingScreen => Ambient.Woodlot,
        MiningScreen => Ambient.Rock,
        _ when ReferenceEquals(_screen, _storeScreen) => Ambient.Store,
        _ => Ambient.Town,
    };

    /// <summary>
    /// The day moves while she is walking or working. Menus, pause and open windows stop it. If night falls in the
    /// middle of a session, she finishes it first.
    /// </summary>
    private void ClockTick()
    {
        if (_screen is not (WalkScreen or RestScreen or PanningScreen or ChoppingScreen or MiningScreen or RockerScreen)
            || _paused || _dialogsOpen > 0 || _character is not { } c) return;
        var said = Rules.PassASecond(c);
        if (said.Length == 0) return;
        SaveStore.Save(c);
        if (!c.SleepPending || _screen is not (WalkScreen or RestScreen))
        {
            // Queued, so it follows what is being said instead of cutting it off.
            _speech.Speak(said, interrupt: false);
            return;
        }
        (_screen as WalkScreen)?.Halt();
        (_screen as RestScreen)?.Halt();
        StartSleep(said);
    }

    /// <summary>Counts seconds of play (never while paused, in a window, asleep or in the opening) and says an ambient message when the player's chosen time is up.</summary>
    private void AmbientTick()
    {
        int minutes = _settings.AmbientMinutes;
        if (minutes != _ambientMinutes) { _ambientMinutes = minutes; _ambientElapsed = 0; _ambientTarget = 0; }
        if (minutes <= 0 || !_inWorld || _inOpening || _paused || _dialogsOpen > 0 || _character == null
            || _character.SleepPending || _screen is SleepScreen) return;
        if (_ambientTarget == 0) _ambientTarget = (int)(minutes * 60 * (0.75 + _ambientRng.NextDouble() * 0.5));
        if (++_ambientElapsed < _ambientTarget) return;
        _ambientElapsed = 0;
        _ambientTarget = (int)(minutes * 60 * (0.75 + _ambientRng.NextDouble() * 0.5));
        _speech.Ambient(Ambient.Pick(AmbientPlace(), _character.DayPart, _ambientRng, _recentAmbient,
            Weather.Today(_character), Weather.SeasonNow(_character)));
    }

    /// <summary>How many windows (history, help, read) are open. The game clock stands still while any is.</summary>
    private int _dialogsOpen;

    public GameWindow()
    {
        Weather.Setting = _settings.Weather;
        SaveStore.SealOldSaves(_settings);
        _audio = new GameAudio(_settings);
        _router = new SpeechRouter(_settings, this);
        _speech = new Announcer(_router, _audio, _settings);
        Text = "Golden Springs: From Gold to the Stars";
        KeyPreview = true;
        ClientSize = new Size(960, 624);

        // The window holds one read-only line that always has the current text in it. A screen reader's "say line" key
        // (JAWS Key plus Up Arrow) reads whatever has focus, and with nothing in the window it used to say "blank".
        _focusBox = new TextBox
        {
            ReadOnly = true,
            Dock = DockStyle.Top,
            BorderStyle = BorderStyle.FixedSingle,
            AccessibleName = "Current text",
            TabStop = true,
        };
        Controls.Add(_focusBox);
        Controls.Add(_walkPad);
        Controls.Add(_picture);
        _picture.BringToFront();
        ActiveControl = _focusBox;
        _speech.Said += text =>
        {
            if (!IsHandleCreated || IsDisposed) return;
            try { BeginInvoke(() => ShowCurrent(text)); } catch (Exception) { /* closing */ }
        };
        _ambientTimer.Tick += (_, _) => { ClockTick(); AmbientTick(); };
        _ambientTimer.Start();
        Shown += (_, _) =>
        {
            ShowMainMenu();
            if (_settings.AutoCheckUpdates) _ = QuietUpdateCheck();
            // After an update the installer is still closing when the game starts, and Windows won't hand
            // focus to a window that starts in the background. Keep asking until it works (or for 15 seconds).
            var retry = new System.Windows.Forms.Timer { Interval = 300 };
            var tries = 0;
            var held = 0;
            retry.Tick += (_, _) =>
            {
                tries++;
                // The Windows notification area can pop up over the game after an update, and takes the
                // keyboard with it. Close it, then take focus back. Stop once the game has held focus for a
                // second, or as soon as the player starts using the game, or after 20 seconds.
                if (_keyUsed || tries >= 100) { retry.Stop(); retry.Dispose(); return; }
                DismissShellPopups();
                held = ForceForeground() ? held + 1 : 0;
                // Holding focus for a second isn't enough: the installer's last steps can take it back.
                // Stop only after the game has held it for about six seconds in a row.
                if (held >= 20) { retry.Stop(); retry.Dispose(); }
            };
            retry.Start();
        };
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr SetFocus(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] private static extern uint GetWindowThread(IntPtr hWnd, IntPtr pid);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    private bool _keyUsed;

    /// <summary>If the notification centre (or similar shell pop-up) has the foreground, closes it with Escape.</summary>
    private static void DismissShellPopups()
    {
        try
        {
            var front = GetForegroundWindow();
            if (front == IntPtr.Zero) return;
            GetWindowThreadProcessId(front, out var pid);
            using var process = System.Diagnostics.Process.GetProcessById((int)pid);
            if (process.ProcessName is "ShellExperienceHost" or "StartMenuExperienceHost" or "SearchHost" or "SearchApp")
            {
                keybd_event(0x1B, 0, 0, UIntPtr.Zero);
                keybd_event(0x1B, 0, 2, UIntPtr.Zero);
            }
        }
        catch (Exception) { /* nothing to dismiss */ }
    }

    /// <summary>Brings the game to the front and gives it the keyboard. Returns true once it has the foreground.</summary>
    private bool ForceForeground()
    {
        try
        {
            if (GetForegroundWindow() == Handle) return true;
            if (WindowState == FormWindowState.Minimized) ShowWindow(Handle, 9);
            var front = GetForegroundWindow();
            uint frontThread = front == IntPtr.Zero ? 0 : GetWindowThread(front, IntPtr.Zero);
            uint ourThread = GetCurrentThreadId();
            bool attached = frontThread != 0 && frontThread != ourThread && AttachThreadInput(frontThread, ourThread, true);
            // A tap of Alt tells Windows a person is at the keyboard, which lets the focus change through.
            keybd_event(0x12, 0, 0, UIntPtr.Zero);
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
            TopMost = true;
            TopMost = false;
            BringWindowToTop(Handle);
            SetForegroundWindow(Handle);
            SetFocus(Handle);
            Activate();
            if (attached) AttachThreadInput(frontThread, ourThread, false);
            return GetForegroundWindow() == Handle;
        }
        catch (Exception) { return true; /* focus is a convenience; never stop the game over it */ }
    }

    private void ShowMainMenu() => ShowMainMenu(null);

    private void ShowMainMenu(string? message)
    {
        _scene = null;
        _inWorld = false;
        _inOpening = false;
        _paused = false;
        _audio.StopAmbient(fade: false);
        _audio.StopMusic(fade: false);
        _creation = null;
        _character = null;
        var saves = SaveStore.List();
        if (SaveStore.Refused > 0)
        {
            var refused = SaveStore.Refused == 1
                ? "1 character file has been changed or damaged and can't be loaded"
                : $"{SaveStore.Refused} character files have been changed or damaged and can't be loaded";
            message = message == null ? refused : message + ". " + refused;
        }
        var items = new List<(string, Action)>();
        if (saves.Count > 0)
        {
            items.Add(($"Continue as {saves[0].Save.Character.Name}, {SaveSummary(saves[0].Save.Character)}", () => LoadGame(saves[0].Save)));
            items.Add(("Load game", () => ShowLoadMenu(saves)));
        }
        items.Add(("New game", StartNewGame));
        if (saves.Count > 0)
            items.Add(("Delete a character", () => ShowDeleteMenu(saves)));
        if (saves.Count > 0)
            items.Add(("Reset a character to the beginning", () => ShowResetMenu(saves)));
        items.Add(("Settings", () => Go(new SettingsScreen(_speech, _settings, _router, _audio, ShowMainMenu))));
        items.Add(("Help", ShowHelpMenu));
        items.Add(("Learn game sounds", () => Go(new LearnSoundsScreen(_speech, _audio, ShowMainMenu))));
        items.Add(("Check for updates", CheckForUpdates));
        items.Add(("Quit", Close));
        Go(new MenuScreen(_speech, (message == null ? "" : message + ". ") + "Golden Springs: From Gold to the Stars", items));
    }

    private void ShowDeleteMenu(List<SaveStore.Entry> saves)
    {
        var items = saves.Select(e => (
            $"{e.Save.Character.Name}, {SaveSummary(e.Save.Character)}, saved {e.Save.SavedAt:MMMM d} at {e.Save.SavedAt:h:mm tt}",
            (Action)(() => ConfirmDelete(e)))).ToList();
        Go(new MenuScreen(_speech, "Delete a character. Choose who to delete, or press Escape to go back", items, () => ShowMainMenu()));
    }

    private void ShowResetMenu(List<SaveStore.Entry> saves)
    {
        var items = saves.Select(e => (
            $"{e.Save.Character.Name}, saved {e.Save.SavedAt:MMMM d} at {e.Save.SavedAt:h:mm tt}",
            (Action)(() => ConfirmReset(e)))).ToList();
        Go(new MenuScreen(_speech, "Reset a character to the beginning. Choose who to reset, or press Escape to go back", items,
            () => ShowMainMenu(), instantLetters: false));
    }

    private void ConfirmReset(SaveStore.Entry entry)
    {
        var old = entry.Save.Character;
        var name = old.Name;
        bool female = old.Gender == Gender.Female;
        var items = new List<(string, Action)>
        {
            ($"No, keep {name} as {(female ? "she" : "he")} is", () => ShowMainMenu()),
            ($"Yes, start {name} over", () =>
            {
                // The same person starts again: name and gender stay, stats go back to zero and are rolled again.
                _creation = new CharacterCreationScreen(_speech, _settings, OnCharacterReady, () => ShowMainMenu(),
                    new Character { Name = old.Name, Gender = old.Gender });
                Go(_creation);
            }),
        };
        Go(new MenuScreen(_speech,
            $"Start {name} over? {(female ? "Her" : "His")} name and gender stay. {(female ? "Her" : "His")} stats go back to zero and you roll them again or pick an even split, and {(female ? "her" : "his")} money, gold, points, tools, places, days and everything else go. The opening story plays again. This cannot be undone",
            items, () => ShowMainMenu(), instantLetters: false));
    }

    private void ConfirmDelete(SaveStore.Entry entry)
    {
        var name = entry.Save.Character.Name;
        var items = new List<(string, Action)>
        {
            ($"No, keep {name}", () => ShowMainMenu()),
            ($"Yes, delete {name} for good", () =>
            {
                var problem = SaveStore.Delete(entry.Path);
                ShowMainMenu(problem == null ? $"{name} has been deleted" : $"{name} could not be deleted. {problem}");
            }),
        };
        Go(new MenuScreen(_speech, $"Delete {name}? This cannot be undone", items, () => ShowMainMenu(), instantLetters: false));
    }

    /// <summary>A character in the load list: the day, the cash and the gold, so she can tell them apart.</summary>
    private static string SaveSummary(Character c) =>
        $"day {c.Day}, {OpeningContent.SpokenMoney(c.MoneyCents)}, {(c.GoldGrains > 0 ? Rules.SpokenGold(c.GoldGrains) : "no gold")}";

    private void ShowLoadMenu(List<SaveStore.Entry> saves)
    {
        var items = saves.Select(e => (
            $"{e.Save.Character.Name}, saved {e.Save.SavedAt:MMMM d} at {e.Save.SavedAt:h:mm tt}",
            (Action)(() => LoadGame(e.Save)))).ToList();
        Go(new MenuScreen(_speech, "Load game", items, ShowMainMenu));
    }

    private void LoadGame(SaveGame save)
    {
        _character = save.Character;
        if (!_character.PlacesMigrated && _character.OpeningDone)
        {
            foreach (var place in Place.All)
                if (!_character.Knows(place.Id)) _character.KnownPlaces.Add(place.Id);
            _character.PlacesMigrated = true;
        }
        Rules.EnsurePieces(_character);
        Rules.FixEquipped(_character);
        if (!_character.StreetMoved) PutAtCreek(_character);
        // The roomier poke used to add only 100 grains. Anyone who already bought it gets the full size.
        if (Gear.Has(_character, Gear.Poke) && _character.PokeCapacityGrains < 300) _character.PokeCapacityGrains = 300;
        if (!_character.PointsMigrated)
        {
            _character.PanningPoints *= 3;
            _character.PointsMigrated = true;
        }
        if (!_character.OpeningDone)
        {
            StartOpening(_character);
            return;
        }
        if (_character.SleepPending)
        {
            StartSleep($"Welcome back, {Sweetheart.DisplayName(_character)}.");
            return;
        }
        ShowGameMenu($"Welcome back, {Sweetheart.DisplayName(_character)}");
    }

    /// <summary>F8 (settings) or F9 (game sounds) from anywhere in the world: opens it, and Escape returns to exactly where she was.</summary>
    private void OpenFromGame(bool settings)
    {
        var back = _screen;
        var background = _audio.Background;
        var scales = _audio.Scales; // learn game sounds plays loops of its own, so remember where she was
        void Return()
        {
            _screen = back;
            _audio.StopMusic(fade: false);
            if (background is { } b) _audio.Restore(b, scales);
            else _audio.PlayBackground("town");
            _speech.Speak("Back to the game.");
        }
        Go(settings
            ? new SettingsScreen(_speech, _settings, _router, _audio, Return)
            : new LearnSoundsScreen(_speech, _audio, Return));
    }

    private void StartSleep(string before)
    {
        _inWorld = true;
        var c = _character!;
        if (c.SleepPlace == "" && _placeId == Place.Cabin && c.HasCabin && c.HasBunk)
        {
            // Bedtime came while she was already indoors at her own cabin: she lies down in her own bed.
            GoToOwnBed();
            return;
        }
        if (c.SleepPlace == "")
        {
            // Bedtime came and she had not found a bed.
            SleepRough(before);
            return;
        }
        BeginSleepScene(before);
    }

    private void SleepRough(string before)
    {
        var c = _character!;
        c.SleepPlace = "rough";
        c.SleptRough = true;
        c.SleepPending = true;
        c.StreetX = 0; // she wakes by the creek
        c.StreetY = 0;
        SaveStore.Save(c);
        BeginSleepScene($"{before} You lie down by the creek. {Rules.RoughWarning}".Trim());
    }

    private void GoToBed()
    {
        var c = _character!;
        if (c.MoneyCents < News.Cost(_character!, Rules.BedCents))
        {
            Stay("Widow Bell is sorry, but you do not have enough money for a bed");
            return;
        }
        c.MoneyCents -= News.Cost(_character!, Rules.BedCents);
        _speech.LeadWith("coins");
        c.SleepPlace = "bed";
        c.SleepPending = true;
        c.StreetX = Street.At(Place.BoardingHouse).X; // outside the boarding house
        c.StreetY = 0;
        SaveStore.Save(c);
        BeginSleepScene($"You pay {OpeningContent.SpokenMoney(News.Cost(_character!, Rules.BedCents))} and Widow Bell shows you to a bed.");
    }

    private (string, Action) BedItem() =>
        ($"Rent a bed and go to sleep, {OpeningContent.SpokenMoney(News.Cost(_character!, Rules.BedCents))}", GoToBed);

    private void GoToOwnBed()
    {
        var c = _character!;
        c.SleepPlace = "bunk";
        c.SleepPending = true;
        SaveStore.Save(c);
        _speech.LeadWith("door-close");
        BeginSleepScene("You close your own door and lie down on your own bed.");
    }

    private void BeginSleepScene(string before)
    {
        var place = _character!.SleepPlace; // waking clears it
        Go(new SleepScreen(_speech, _character!, before, () => _paused || _dialogsOpen > 0, report => WakeWhereSheSlept(place, MorningReportFor(report))));
    }

    /// <summary>
    /// Keeps the morning report for Shift+R. With the setting on, it is read as it always was. With it off, she hears the time
    /// and is told which key reads it.
    /// </summary>
    private string MorningReportFor(string report)
    {
        var c = _character!;
        c.MorningReportText = report;
        SaveStore.Save(c);
        if (_settings.MorningReport) return report;
        return $"It is 6 o'clock in the morning on day {c.Day}. Press Shift R to hear your morning report.";
    }

    /// <summary>A rented bed or her own leaves her indoors in the morning; sleeping rough leaves her out by the creek.</summary>
    private void WakeWhereSheSlept(string place, string report)
    {
        var c = _character!;
        if (c.BabyBorn && c.BabyName.Length == 0 && !c.BabyNameAsked)
        {
            c.BabyNameAsked = true;
            _scene = "baby-rock";
            NameBaby($"{report.TrimEnd('.')}. ", said => { _scene = null; WakeWhereSheSlept(place, said); }, report);
            return;
        }
        if (c.MarriedDay == c.Day && c.Day > 0)
        {
            _scene = "wedding";
            _speech.AlsoLeadWith("wedding-bells");
        }
        if (place == "bed")
        {
            _placeId = Place.BoardingHouse;
            _place = ShowBoardingHouse;
            ShowBoardingHouse($"{report.TrimEnd('.')}. You are inside Widow Bell's boarding house. {Rules.Clock(c)}");
        }
        else if (place == "bunk")
        {
            _placeId = Place.Cabin;
            _place = ShowCabin;
            ShowCabin($"{report.TrimEnd('.')}. You are inside your cabin. {Rules.Clock(c)}");
        }
        else if (c.ThiefDay == c.Day)
        {
            // A thief came in the night: a picture of it, and a moment to hear what happened.
            if (c.ThiefTook > 0) _speech.LeadWith("coins");
            else _speech.LeadWith("guard-dog");
            _scene = c.ThiefTook > 0 ? "thief" : "thief-chased";
            Menu(report, new List<(string, Action)> { ("Get up", () => ShowGameMenu("You shake out your blankets")) },
                () => ShowGameMenu("You shake out your blankets"));
        }
        else ShowGameMenu(report);
    }

    private void RestAwhile()
    {
        var c = _character!;
        if (c.Fatigue < 20) { Stay("You are fresh already"); return; }
        RestScreen? rest = null;
        rest = new RestScreen(_speech, c, () => _paused || _dialogsOpen > 0 || !ReferenceEquals(_screen, rest), said =>
        {
            SaveStore.Save(c);
            Stay(said.TrimEnd('.'));
        });
        Go(rest);
    }

    private void StartOpening(Character character)
    {
        _inOpening = true;
        _character = character;
        Go(new OpeningScreen(_speech, character, OnOpeningFinished));
    }

    private void OnOpeningFinished(Character character)
    {
        _character = character;
        PutAtCreek(character);
        character.PlacesMigrated = true;
        character.PointsMigrated = true;
        var problem = SaveStore.Save(character);
        ShowGameMenu(problem == null
            ? $"{character.Name} has arrived in Golden Springs, and the game is saved"
            : $"{character.Name} has arrived in Golden Springs, but the game could not be saved");
    }

    /// <summary>
    /// Back out into the world. The town is walked, not picked from a list: everything she does happens at a place on
    /// Main Street, and this puts her back where she stands.
    /// </summary>
    private void ShowGameMenu(string message)
    {
        _scene = null;
        _inWorld = true;
        _inOpening = false;
        if (_character!.SleepPending)
        {
            // Night fell while she was at work.
            StartSleep(message.TrimEnd('.') + ".");
            return;
        }
        if (News.Traveler(_character))
        {
            SaveStore.Save(_character);
            message = $"{message.TrimEnd('.')}. {Told("A traveler leading a tired horse stops you on the road", "He says", VoiceLines.TravelerNews)}";
        }
        ShowStreet($"{message.TrimEnd('.')}. {Rules.Clock(_character)}");
    }

    /// <summary>
    /// The game menu: the things she can do anywhere. Escape opens it on the street, and every place has a "Game menu" choice
    /// too, so she needn't go back to the street first. Whatever she does there, she is returned to where she was.
    /// </summary>
    private void ShowPackMenu()
    {
        var c = _character!;
        bool here = _place != null;
        void Back() => Stay(here ? "You close the game menu" : "Back on the street");
        var items = new List<(string, Action)> { (here ? "Back" : "Back to the street", Back) };
        if (c.Provisions > 0)
            items.Add(($"Eat bread and bacon from your pack, {c.Provisions} left", EatProvisions));
        if (Mule.Hungry(c) && c.MuleOats > 0)
            items.Add(($"Feed {Mule.Name(c)} from your oats", () => { var said = FeedMule(c); _speech.LeadWith(MuleEating); SaveStore.Save(c); Stay(said.Length > 0 ? said : "Back on the street"); }));
        if (Jumpers.DogHungry(c) && c.HasScraps) items.Add(FeedDogItem(Stay, "Back on the street"));
        items.Add(("Sit in the shade and rest", RestAwhile));
        items.Add(("Places you know", ShowMap));
        items.Add(($"Change the tool in your hands. You are holding {Rules.EquippedName(c)}", ShowEquipMenu));
        items.Add(("Review how you are doing", ShowReview));
        items.Add(("Save game", () => SaveCurrentGame()));
        items.Add(("Back to the main menu", ShowMainMenu));
        Go(new MenuScreen(_speech, "Game menu", items, Back, instantLetters: false));
    }

    private void ShowMap()
    {
        (_screen as WalkScreen)?.Halt();
        Homestead.LearnPlaces(_character!);
        Go(new MapScreen(_speech, _character!,
            spot => ShowStreet("You set off", spot), () => ShowGameMenu("Back on the street")) { Coordinates = () => _settings.Coordinates });
    }

    /// <summary>"Review how you are doing": one fact to a line, so Up and Down read them one at a time.</summary>
    private void ShowReview()
    {
        var c = _character!;
        void Back() => ShowGameMenu("Back on the street");
        var items = Rules.StatusLines(c).Select(line => (line, (Action)(() => { }))).ToList();
        items.Add(("Back to the street", Back));
        Go(new MenuScreen(_speech, "How you are doing. Up and Down read one line at a time. Escape goes back",
            items, Back, instantLetters: false));
    }

    // ---- Walking Main Street

    private static void PutAtCreek(Character c)
    {
        c.StreetX = 0;
        c.StreetY = 0;
        c.Facing = "east";
        c.StreetMoved = true;
    }

    private void ShowStreet(string message, Street.Spot? goal = null, bool autoOnArrival = false)
    {
        _inWorld = true;
        _scene = null;
        _storeScreen = null;
        _place = null;
        _placeId = null;
        _haggleFailures.Clear();
        var c = _character!;
        Homestead.LearnPlaces(c);
        Go(new WalkScreen(_speech, c, message.TrimEnd('.'), _settings.HintsOn && Rules.PanningLevel(c) < 3,
            screen => _paused || _dialogsOpen > 0 || !ReferenceEquals(_screen, screen),
            EnterSpot,
            RestAwhile,
            DrinkFromCreek,
            () => { SaveStore.Save(c); ShowPackMenu(); },
            goal)
        {
            Coordinates = () => _settings.Coordinates,
            OnArrived = autoOnArrival ? (spot => { _autoNext = true; EnterSpot(spot); }) : null,
        });
    }

    /// <summary>Enter at a door, the creek or the sawmill.</summary>
    private void EnterSpot(Street.Spot spot)
    {
        var c = _character!;
        _cashSaid = false;
        bool auto = _autoNext;
        _autoNext = false;
        SaveStore.Save(c);
        Rules.FixEquipped(c);
        if (CrossPaths(spot)) return;
        _placeId = spot.PlaceId;
        if (spot.Water.Length > 0) _water = spot;
        _place = spot.PlaceId switch
        {
            Place.Creek => ShowCreek,
            Place.BoardingHouse => ShowBoardingHouse,
            Place.Assayer => ShowAssayer,
            Place.GeneralStore => ShowStore,
            Place.Sawmill => ShowSawmill,
            Place.Cabin => ShowCabin,
            Place.Woodlot => ShowWoodlot,
            Place.RockFace => ShowRockFace,
            Place.GoldenGoose => ShowGoose,
            _ => null,
        };
        if (auto && TryAutoWork(spot)) return;
        // Her dog goes where she goes, and waits outside while she is indoors.
        var pal = Jumpers.HasDog(c) ? $". {Jumpers.DogBeside(c)}" : "";
        switch (spot.PlaceId)
        {
            case Place.Creek:
                if (spot.Water == "Your claim" && Jumpers.Waiting(c))
                {
                    ShowJumper("A claim jumper is digging in your gravel and won't budge");
                    break;
                }
                var found = "";
                if (_settings.AutoGatherGold && _character!.LeftInCreek > 0 && Rules.PokeRoom(_character) > 0)
                {
                    found = ". " + Rules.Gather(_character);
                    SaveStore.Save(_character);
                }
                ShowCreek(("At the creek" + found).TrimEnd('.') + pal);
                break;
            case Place.RockFace:
                var dug = "";
                if (_settings.AutoGatherGold && _character!.LeftInRock > 0 && Rules.PokeRoom(_character) > 0)
                {
                    dug = ". " + Rules.GatherRock(_character);
                    SaveStore.Save(_character);
                }
                ShowRockFace(("At the rock face" + dug).TrimEnd('.') + pal);
                break;
            case Place.BoardingHouse:
                _speech.LeadWith("door-open");
                ShowBoardingHouse("Widow Bell's boarding house");
                break;
            case Place.Assayer:
                _speech.LeadWith("door-open");
                ShowAssayer("The assayer's office");
                break;
            case Place.GeneralStore:
                _speech.LeadWith("door-open");
                ShowStore("You step into Hattie Mercer's general store");
                break;
            case Place.GoldenGoose: EnterGoose(); break;
            case Place.Cabin: ShowCabin("Your own ground" + pal); break;
            case Place.Woodlot: ShowWoodlot("At the woodlot" + pal); break;
            default: ShowSawmill("The sawmill"); break;
        }
    }

    private bool _autoNext;

    /// <summary>A on the street: take the work in her hands to its place and do all of it at once, once auto is unlocked.</summary>
    private void AutoWorkFromStreet()
    {
        var c = _character!;
        Rules.FixEquipped(c);
        string place, work;
        bool unlocked;
        switch (c.Equipped)
        {
            case "pan" or "shovel": place = Place.Creek; work = "panning"; unlocked = Rules.AutoPanUnlocked(c); break;
            case "axe": place = Place.Woodlot; work = "chopping"; unlocked = Rules.AutoChopUnlocked(c); break;
            case "pick": place = Place.RockFace; work = "mining"; unlocked = Rules.AutoMineUnlocked(c); break;
            default:
                _speech.Speak("A does all your work at once. Take up your pan, axe or pick first, with 1, 3 or 4.");
                return;
        }
        if (!unlocked)
        {
            _speech.Speak($"Auto {work} is not unlocked yet. It opens when your {work} boost reaches 25 percent.");
            return;
        }
        (_screen as WalkScreen)?.Halt();
        var here = Street.Here(c.StreetX, c.StreetY, c.Facing, c);
        var spot = here != null && here.PlaceId == place ? here : place == Place.Creek ? _water : Street.At(place);
        if (here != null && here == spot) { _autoNext = true; EnterSpot(spot); }
        else ShowStreet("You set off", spot, autoOnArrival: true);
    }

    /// <summary>At the place, with auto unlocked: straight to the work, with no menu in between.</summary>
    private bool TryAutoWork(Street.Spot spot)
    {
        var c = _character!;
        switch (spot.PlaceId)
        {
            case Place.Creek when c.Equipped is "pan" or "shovel" && Rules.AutoPanUnlocked(c) && !(spot.Water == "Your claim" && Jumpers.Waiting(c)):
                StartPanning(true);
                return true;
            case Place.Woodlot when c.Equipped == "axe" && Rules.AutoChopUnlocked(c) && Gear.Has(c, Gear.Axe):
                StartChopping(true);
                return true;
            case Place.RockFace when c.Equipped == "pick" && Rules.AutoMineUnlocked(c):
                StartMining(true);
                return true;
        }
        return false;
    }

    /// <summary>"Where am I?": the place, or the street with her position and what is around.</summary>
    private string WhereAmI()
    {
        var c = _character!;
        if (_placeId != null)
        {
            var name = _placeId == Place.Creek ? Street.NameFor(c, _water)
                : _placeId == Place.Cabin && c.HasCabin ? "your cabin"
                : Place.All.FirstOrDefault(p => p.Id == _placeId)?.Name ?? "a place in town";
            return _settings.Coordinates ? $"You are at {name}, {Street.Coordinate(c.StreetX, c.StreetY)}." : $"You are at {name}.";
        }
        return (_screen as WalkScreen)?.WhereText() ?? "You are in Golden Springs.";
    }

    private Action<string>? _place; // the menu of the place she is in, or null out on the street

    /// <summary>Whether the cash has been said since she came in. A shop says it once, not at every menu.</summary>
    private bool _cashSaid;

    private string WithCash(string message)
    {
        var said = message.Trim().TrimEnd('.');
        if (_cashSaid) return said;
        _cashSaid = true;
        var cash = $"You have {OpeningContent.SpokenMoney(_character!.MoneyCents)}";
        return said.Length > 0 ? $"{said}. {cash}" : cash;
    }
    private string? _placeId;
    private Street.Spot _water = Street.At(Place.Creek); // which part of the creek she is at

    /// <summary>After doing something indoors she stays there, with that place's choices, until she chooses to leave.</summary>
    private void Stay(string message)
    {
        if (_place == null || _character!.SleepPending) ShowGameMenu(message);
        else _place(message.TrimEnd('.'));
    }

    private void PlaceMenu(string title, List<(string, Action)> items, Dictionary<Keys, Action>? hotkeys = null)
    {
        void Back() => ShowGameMenu("Back on the street");
        var id = _placeId;
        if (id != null && _character!.LeftAt.TryGetValue(id, out var pile) && !Storage.IsEmpty(pile))
            items.Add(("Pick up things you left here", () => ShowPickUp(pile, "Things you left here")));
        items.Add(("Open the game menu", ShowPackMenu));
        items.Add(("Back to the street", Back));
        Go(new MenuScreen(_speech, title, items, Back, instantLetters: false) { Hotkeys = hotkeys });
    }

    /// <summary>Work that needs a tool: if she holds something else, choosing it takes the right one up first.</summary>
    private (string, Action) Work(string label, string tool, Action start, Action<string>? here = null) =>
        (label, () =>
        {
            var c = _character!;
            Rules.FixEquipped(c);
            bool right = tool == "pan" ? c.Equipped is "pan" or "shovel" : c.Equipped == tool;
            if (right) { start(); return; }
            // The tool in her hands decides the work, so she has to take up the right one herself.
            int key = Array.FindIndex(ToolKeys, t => t.Id == tool) + 1;
            var name = ToolKeys[key - 1].Name;
            (here ?? Stay)($"You are holding {Rules.EquippedName(c)}. Take up your {name} first: press {key}, or Shift+E on the street");
        });

    private void ShowCreek(string message)
    {
        _scene = null;
        var c = _character!;
        message = message.Replace("At the creek", $"At {Street.NameFor(c, _water)}");
        if (!c.PanReturned && Gear.Has(c, Gear.TinPan))
        {
            // The first time at the creek with a pan of her own, the borrowed one goes home.
            c.PanReturned = true;
            c.Items.Remove("Borrowed pan (Silas Gray)");
            SaveStore.Save(c);
            var thanks = PlayVoice(VoiceLines.DustyPanBack);
            message = $"{message.TrimEnd('.')}. You hand Dusty back his spare pan{(thanks.Length > 0 ? ". Dusty says, \"" + thanks + "\"" : "")}";
        }
        if (_settings.HintsOn && !c.Heard.Contains("creek-way"))
        {
            c.Heard.Add("creek-way");
            SaveStore.Save(c);
            message = $"{message.TrimEnd('.')}. A tip for finding your way: you are at the shallows, and the creek has more places along its bank. " +
                      "The bend is 8 steps north and the gravel bar is 8 steps south. To walk there yourself, choose Back to the street, " +
                      "turn with Control plus Left or Right until you hear north or south, step with Up until you hear the place on your left or right, " +
                      "then turn to face west and press Enter. Or press M on the street and choose the place to be walked there";
        }
        var items = new List<(string, Action)>
        {
            Work(Rules.ShovelOn(c) ? "Pan for gold, with your shovel" : "Pan for gold", "pan", StartPanning),
            ("Test the gravel with a scoop from the bank, free. You stay dry", () => TestFromBank(_water)),
        };
        // Dusty is at the creek whichever part of it she stands at, so he sits near the top of the menu everywhere.
        if (People.Worth(c, People.Dusty)) items.Add(("Talk to Dusty", () => TalkTo(People.Dusty)));

        if (c.LeftInCreek > 0 && Rules.PokeRoom(c) > 0)
            items.Add((Rules.GatherText(c), () =>
            {
                var said = Rules.Gather(c);
                SaveStore.Save(c);
                Stay(said);
            }));
        if (Workers.HasRocker(c))
        {
            var partner = Workers.Hired(c);
            items.Add((partner == null ? "Work your rocker box alone" : $"Work your rocker box with {partner.Name}", StartRocker));
            if (partner == null) items.Add(("Hire a partner for the day", ShowHire));
            else
            {
                items.Add(($"Talk with {partner.Name}", () => { var said = Workers.TalkWith(c, partner); var rest = VoiceWorkers(said); if (Workers.IsTopNews(said)) _speech.AlsoLeadWith("goal-chime"); SaveStore.Save(c); ShowCreek(rest); }));
                if (c.CanShare) items.Add(($"Give {partner.Name} a dime for the good cleanup", () =>
                {
                    int before = c.MoneyCents;
                    var said = Workers.Share(c, partner);
                    if (c.MoneyCents < before) _speech.LeadWith("coins");
                    var rest = VoiceWorkers(said);
                    if (Workers.IsTopNews(said)) _speech.AlsoLeadWith("goal-chime");
                    SaveStore.Save(c);
                    ShowCreek(rest);
                }));
            }
        }
        if (_settings.Skimming && Skimming.Open(c))
        {
            void Said(string said) { var rest = VoiceWorkers(said); SaveStore.Save(c); ShowCreek(rest); }
            if (!c.SkimProof)
            {
                if (!c.SkimCounted) items.Add(("Count the cleanup again yourself", () => Said(Skimming.CountAgain(c))));
                items.Add(($"Pay Mabel to count it twice, {OpeningContent.SpokenMoney(News.Cost(_character!, Skimming.MabelCountCents))}", () =>
                {
                    int before = c.MoneyCents;
                    var said = Skimming.AskMabel(c);
                    if (c.MoneyCents < before) _speech.LeadWith("coins");
                    Said(said);
                }));
            }
            items.Add((c.SkimProof ? "Show Corbin the count" : "Accuse Corbin of skimming, without proof", () => Said(Skimming.Accuse(c))));
        }
        if (c.HasCabin && !c.WaterByHearth)
            items.Add(("Fill a bucket to keep by your hearth", () =>
            {
                c.WaterByHearth = true;
                SaveStore.Save(c);
                _speech.LeadWith("wade-in");
                ShowCreek("You fill a bucket and set it by your hearth");
            }));
        if (Jumpers.HasDog(c)) items.Add(($"Pet {Jumpers.DogName(c)}", () => PetDog(ShowCreek)));
        items.Add(("Kneel and drink from the creek", DrinkFromCreek));
        if (Gear.Has(c, Gear.Axe) && !c.Skills.Contains(Rules.WoodcuttingSkill))
            items.Add(("Ask Dusty to show you how to swing your axe", AxeLesson));
        if (c.Fatigue >= 20) items.Add(("Sit in the shade and rest", RestAwhile));
        if (Rules.CanGoToBed(c)) items.Add(("Sleep rough here, free", () => SleepRough("")));
        PlaceMenu(message, items, new Dictionary<Keys, Action> { [Keys.T] = () => TestFromBank(_water) });
    }

    /// <summary>
    /// A free test scoop of the water in front of her, taken from the bank. She stays dry, so a poor spot costs her nothing,
    /// and the words are the same ones the T key gives once she has waded in.
    /// </summary>
    private void TestFromBank(Street.Spot water)
    {
        var c = _character!;
        var spot = Rules.SpotsFor(c).FirstOrDefault(s => s.Name == water.Water) ?? Rules.Spots[0];
        if (Rules.SpotClosed(c, spot))
        {
            _speech.Speak("The snowmelt has the gravel bar under water today. There is nothing to scoop.");
            return;
        }
        var (text, level) = Rules.TestPan(c, spot, Random.Shared);
        var mode = _settings.ScoopFeedback;
        if (mode == ScoopFeedback.SpeechOnly || !_speech.EffectsOn) _speech.Speak(text);
        else if (mode == ScoopFeedback.SoundOnly) _speech.SoundOnly($"test-scoop-{level}", text);
        else _speech.SoundThenSpeak($"test-scoop-{level}", text);
    }

    private void ShowHire()
    {
        var c = _character!;
        var items = new List<(string, Action)>();
        foreach (var w in Workers.All)
        {
            var picked = w;
            if (Workers.Record(c, w.Id).Fired) continue;
            items.Add(($"{w.Name}, {OpeningContent.SpokenMoney(News.Cost(c, w.WageCents))} a day. {w.About} {Workers.Standing(c, w)}", () =>
            {
                int before = c.MoneyCents;
                var said = Workers.Hire(c, picked);
                if (c.MoneyCents < before) _speech.LeadWith("coins");
                var rest = VoiceWorkers(said);
                if (Workers.IsTopNews(said)) _speech.AlsoLeadWith("goal-chime");
                SaveStore.Save(c);
                ShowCreek(rest);
            }));
        }
        items.Add(("Back to the creek", () => ShowCreek("At the creek")));
        Go(new MenuScreen(_speech, $"Who will you hire? You have {OpeningContent.SpokenMoney(c.MoneyCents)}", items,
            () => ShowCreek("At the creek"), instantLetters: false));
    }

    private void StartRocker()
    {
        var c = _character!;
        if (Rules.PokeRoom(c) == 0)
        {
            Stay("Your poke is full. Sell your gold first");
            return;
        }
        Go(new RockerScreen(_speech, c, _settings.AutoShare, _settings.Skimming, CanVoice, summary =>
        {
            SaveStore.Save(c);
            if (c.SleepPending) StartSleep(summary);
            else Stay(summary.TrimEnd('.'));
        }));
    }

    private void ShowRockFace(string message)
    {
        _speech.PlayBackground("rockface");
        var c = _character!;
        var items = new List<(string, Action)>();
        var blocker = Rules.MiningBlocker(c);
        if (blocker == "") items.Add(Work("Work the rock face with your pick", "pick", StartMining));
        if (c.LeftInRock > 0 && Rules.PokeRoom(c) > 0)
            items.Add((Rules.GatherRockText(c), () =>
            {
                var said = Rules.GatherRock(c);
                SaveStore.Save(c);
                Stay(said);
            }));
        if (Hearth.NeedsStone(c))
            items.Add(($"Haul a load of stone for your chimney, {c.StoneStacked} of {Hearth.StoneLoads} hauled", () =>
            {
                var said = Hearth.HaulStone(c);
                SaveStore.Save(c);
                Stay(said.TrimEnd('.'));
            }));
        PlaceMenu(blocker == "" ? message : $"{message.TrimEnd('.')}. {blocker}", items);
    }

    private string? _scene; // a picture for what she is doing, when the place's own picture won't do

    /// <summary>
    /// Does one thing from a menu: sounds if anything changed, the goal news, a save, and back to the menu (or to bed,
    /// if night fell while she was at it).
    /// </summary>
    private void Act(Func<Character, string> act, Action<string> show, params string[] sounds)
    {
        var c = _character!;
        var before = Snapshot(c);
        var said = act(c);
        bool did = before != Snapshot(c);
        var goal = Goals.Advance(c);
        if (did && sounds.Length > 0) _speech.LeadWith(sounds);
        if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); said = $"{said.TrimEnd('.')}. {goal}"; }
        SaveStore.Save(c);
        if (c.SleepPending) { _scene = null; ShowGameMenu(said); return; }
        show(said);
    }

    private static string Snapshot(Character c) => string.Join(",", c.MoneyCents, c.BoxCents, c.BoxGold, c.GoldGrains, c.SewingPoints, c.PiecesSewn, c.GardenDug, c.PlantedDay, c.ClothYards, c.Flannel,
        c.WateredDay, c.Produce, c.BerryDay, c.Hunger, c.HasOldClaim, c.SharePartner, c.HasLongTom, c.HasStrongbox, c.HasPen, c.DogDay,
        c.HasStable, c.HasMule, c.MuleFedDay);

    private void Menu(string message, List<(string, Action)> items, Action back) =>
        Go(new MenuScreen(_speech, message.TrimEnd('.'), items, back, instantLetters: false));

    private void ShowSewing(string message, Action<string> back)
    {
        var c = _character!;
        _scene = "sewing";
        void Back() { _scene = null; back("You put your sewing away"); }
        void Again(string said) => ShowSewing(said, back);
        var items = new List<(string, Action)>();
        foreach (var job in Sewing.Jobs.Where(j => Sewing.Level(c) >= j.Level))
        {
            var picked = job;
            items.Add(($"{job.Name(c)}, pays {Chores.Money(Sewing.Pay(c, job))}{(job.ClothYards > 0 ? $", uses {Say.Count(job.ClothYards, "yard")} of cloth" : "")}, {Say.Count(job.Minutes / 60, "hour")}{(job.Minutes % 60 > 0 ? " and a half" : "")}",
                () => Act(x => Sewing.Do(x, picked), Again, "sew")));
        }
        if (Sewing.AutoUnlocked(c)) items.Add(("Auto sew until you are tired or it gets late", () => Act(Sewing.Auto, Again, "sew", "coins")));
        if (Baby.Applies(c) && !c.HasBabyClothes)
            items.Add((c.Flannel > 0 ? "Sew a gown for the baby, from your flannel" : "Sew a gown for the baby. You need flannel from the general store", () => Act(Sewing.Gown, Again, "sew")));
        items.Add(("Put your sewing away", Back));
        Menu($"{message.TrimEnd('.')}. {Sewing.Status(c)}", items, Back);
    }

    private string GardenPicture(Character c) =>
        Weather.SeasonNow(c) == Weather.Season.Winter ? "garden-winter" : Garden.Ripe(c) || Garden.BerriesRipe(c) ? "garden-ripe"
        : Garden.Growing(c) ? "garden-growing" : "garden-dug";

    private void ShowGarden(string message)
    {
        var c = _character!;
        _scene = c.GardenDug ? GardenPicture(c) : null;
        void Back() { _scene = null; ShowCabin("You leave the garden"); }
        var items = new List<(string, Action)>();
        if (!c.GardenDug)
        {
            void Dig() => Act(Garden.Dig, ShowGarden, "dig", "dig");
            // With no hoe at all, choosing it says where to get one.
            items.Add(Storage.Owns(c, Gear.Hoe)
                ? Work("Dig a plot, three hours", "hoe", Dig, ShowGarden)
                : ("Dig a plot, three hours", (Action)Dig));
        }
        else
        {
            if (!Garden.Growing(c)) items.Add(($"Plant seed, you have {Say.Count(c.SeedPapers, "paper")}", () => Act(Garden.Plant, ShowGarden, "dig")));
            else items.Add(("Water the rows", () => Act(Garden.Water, ShowGarden, "wash")));
            if (c.BerryDay == 0) items.Add(("Set out berry bushes", () => Act(Garden.PlantBerries, ShowGarden, "dig")));
            if (Garden.Ripe(c) || Garden.BerriesRipe(c)) items.Add(("Pick what is ripe", () => Act(Garden.Harvest, ShowGarden, "pick-crop")));
        }
        if (Garden.AutoUnlocked(c) && c.GardenDug) items.Add(("Auto tend, everything the garden needs today", () => Act(Garden.Auto, ShowGarden, "dig", "wash")));
        if (c.Produce > 0 && Rules.WantsFood(c)) items.Add(($"Eat from your baskets, {c.Produce} put by", () => Act(x => { var had = x.Produce; var said = Garden.Eat(x); return x.Produce < had ? Food(AfterFood(said), "Your garden") : said; }, ShowGarden, "eat")));
        items.Add(("Leave the garden", Back));
        Menu(message, items, Back);
    }

    private void ShowStrongbox(string message)
    {
        var c = _character!;
        _scene = "strongbox";
        void Back() { _scene = null; ShowCabin("You lock the strongbox"); }
        var items = new List<(string, Action)>();
        if (c.MoneyCents > 0) items.Add(($"Put money in, you have {Chores.Money(c.MoneyCents)}", () => ShowBoxMoney(true)));
        if (c.GoldGrains > 0) items.Add(($"Put gold in, your poke has {Rules.SpokenGold(c.GoldGrains)}", () => ShowBoxGold(true)));
        if (c.BoxCents > 0) items.Add(($"Take money out, {Chores.Money(c.BoxCents)} inside", () => ShowBoxMoney(false)));
        if (c.BoxGold > 0) items.Add(($"Take gold out, {Rules.SpokenGold(c.BoxGold)} inside", () => ShowBoxGold(false)));
        items.Add(("Close the strongbox", Back));
        var said = message.TrimEnd('.');
        // After putting in or taking out, the news already says what is inside.
        if (!said.Contains(Jumpers.Holds(c))) said = $"{said}. {Jumpers.Holds(c)}";
        if (message == "Your strongbox") said = $"{said}. {Jumpers.Capacity}";
        said = $"{said.TrimEnd('.')}. {Jumpers.RoomLeft(c)}";
        Menu(said, items, Back);
    }

    /// <summary>How much money to put in or take out: all of it, half, or a round sum.</summary>
    private void ShowBoxMoney(bool putting)
    {
        var c = _character!;
        int have = putting ? c.MoneyCents : c.BoxCents;
        if (putting) have = Math.Min(have, Jumpers.MoneyRoom(c));
        if (have <= 0) { ShowStrongbox(Jumpers.PutMoney(c, 1)); return; }
        var sums = new List<int> { have };
        if (have / 2 > 0) sums.Add(have / 2);
        foreach (var s in new[] { 2000, 1000, 500, 100, 25, 5 }) if (s < have && !sums.Contains(s)) sums.Add(s);
        var items = sums.Select(s => (s == have ? (putting && have < c.MoneyCents ? $"As much as fits, {Chores.Money(s)}" : $"All of it, {Chores.Money(s)}") : Chores.Money(s), (Action)(() =>
            Act(x => putting ? Jumpers.PutMoney(x, s) : Jumpers.TakeMoney(x, s), ShowStrongbox, "strongbox")))).ToList();
        void Back() => ShowStrongbox(putting ? "You keep your money" : "You leave it locked away");
        items.Add(("Never mind", Back));
        Menu(putting ? "How much will you lock away?" : "How much will you take out?", items, Back);
    }

    /// <summary>How much gold to put in or take out: all of it, half, or a round number of grains.</summary>
    private void ShowBoxGold(bool putting)
    {
        var c = _character!;
        int owned = putting ? c.GoldGrains : c.BoxGold;
        int have = Math.Min(owned, putting ? Jumpers.GoldRoom(c) : Rules.PokeRoom(c));
        if (have <= 0) { ShowStrongbox(putting ? Jumpers.PutGold(c) : Jumpers.TakeGold(c)); return; }
        var sums = new List<int> { have };
        if (have / 2 > 0) sums.Add(have / 2);
        foreach (var s in new[] { 500, 100, 50, 10, 1 }) if (s < have && !sums.Contains(s)) sums.Add(s);
        var items = sums.Select(s => (s == have ? $"{(have < owned ? "As much as fits" : "All of it")}, {Rules.SpokenGold(s)}" : Rules.SpokenGold(s), (Action)(() =>
            Act(x => putting ? Jumpers.PutGold(x, s) : Jumpers.TakeGold(x, s), ShowStrongbox, "strongbox")))).ToList();
        void Back() => ShowStrongbox(putting ? "You keep your gold" : "You leave it locked away");
        items.Add(("Never mind", Back));
        Menu(putting ? "How much gold will you lock away?" : "How much gold will you take out?", items, Back);
    }

    private void PetDog(Action<string> back)
    {
        var c = _character!;
        _speech.LeadWith(Jumpers.DogGrown(c) ? "guard-dog" : "puppy");
        back($"{char.ToUpperInvariant(Jumpers.DogName(c)[0])}{Jumpers.DogName(c)[1..]} leans into your hand, tail thumping");
    }

    private string PenText()
    {
        var c = _character!;
        if (!Jumpers.HasDog(c)) return "The pen is empty. Hen at the Golden Goose has pups";
        return Jumpers.DogGrown(c) ? $"{Jumpers.DogName(c)} is grown and keeping watch" : $"{Jumpers.DogName(c)} is still a pup, tumbling in the straw";
    }

    private void ShowPen(string message)
    {
        var c = _character!;
        _scene = c.HasPen ? "dog-pen" : null;
        void Back() { _scene = null; ShowCabin("You leave the pen"); }
        var items = new List<(string, Action)>();
        if (!c.HasPen) items.Add(($"Build the pen, {Say.Count(Jumpers.PenLogs, "log")} and three hours", () => Act(Jumpers.BuildPen, ShowPen, "build")));
        if (Jumpers.HasDog(c))
        {
            items.Add(("Pet your dog", () => { _speech.LeadWith(Jumpers.DogGrown(c) ? "guard-dog" : "puppy"); ShowPen($"{Jumpers.DogName(c)} leans into your hand, tail thumping"); }));
            if (Jumpers.DogHungry(c) && c.HasScraps) items.Add(FeedDogItem(ShowPen, "Your dog pen"));
            items.Add(("Name your dog", () => Go(new NameScreen(_speech, "Type a name for your dog, then press Enter. Escape leaves it as it was.", _settings.KeyboardEcho,
                name => { if (name.Length > 0) c.DogName = name; SaveStore.Save(c); ShowPen($"Your dog is {Jumpers.DogName(c)}"); },
                () => ShowPen("The name stays")))));
        }
        items.Add(("Leave the pen", Back));
        Menu(message.Length > 0 ? message : "Where the dog pen will go", items, Back);
    }

    private void SellClaim()
    {
        var deal = NewDeal(Haggle.Buyer, selling: true, OldClaim.SaleCents);
        ShowDeal(deal, "A miner at Ezra Penny's desk will take your old claim.", "your old claim", true,
            price => Act(c => OldClaim.Sell(c, price), ShowAssayer, "coins"), () => Stay("You keep your old claim"));
    }

    private void ShowShares()
    {
        var c = _character!;
        var items = Workers.All.Select(w => ($"{w.Name}{(c.SharePartner == w.Id ? ", working it now" : "")}. {w.About}",
            (Action)(() => Act(x => OldClaim.SetPartner(x, w), ShowAssayer, "coins")))).ToList();
        void Back() => Stay("You leave the old claim as it is");
        items.Add(("Never mind", Back));
        Menu("Who will work your old claim for half the gold?", items, Back);
    }

    // ---- A claim jumper

    private void ShowJumper(string message)
    {
        var c = _character!;
        _scene = "jumper";
        var items = new List<(string, Action)> { ("Stand and fight", () => FightJumper(false)) };
        if (Jumpers.DogGrown(c)) items.Insert(0, ($"Set {Jumpers.DogName(c)} on {Jumpers.Them(c)}", () => FightJumper(true)));
        items.Add(("Back away and let them take what they will", () =>
        {
            var said = Jumpers.GiveUp(c);
            SaveStore.Save(c);
            ShowGameMenu(said);
        }));
        Menu(message, items, () => ShowGameMenu("You slip away. The claim jumper is still there"));
    }

    private void FightJumper(bool withDog)
    {
        var c = _character!;
        var (won, said) = Jumpers.Fight(c, withDog, _ambientRng);
        SaveStore.Save(c);
        _speech.LeadWith(withDog ? new[] { "guard-dog", "punch" } : new[] { "punch" });
        if (won)
        {
            _scene = "jumper-beaten";
            Menu(said, new List<(string, Action)> { ("Get back to work", () => ShowCreek("At the creek")) }, () => ShowCreek("At the creek"));
            return;
        }
        _speech.AlsoLeadWith("morning");
        _scene = "knocked-out";
        void Wake()
        {
            _scene = null;
            if (c.SleepPending) { ShowGameMenu("You come to as night falls"); return; }
            var home = Street.At(c.HasCabin ? Place.Cabin : Place.BoardingHouse);
            (c.StreetX, c.StreetY, c.Facing) = (home.X, home.Y, home.Facing);
            _placeId = home.PlaceId;
            _place = c.HasCabin ? ShowCabin : ShowBoardingHouse;
            SaveStore.Save(c);
            _place(c.HasCabin ? "You wake up in your own cabin with a sore head" : "You wake up at Widow Bell's with a sore head");
        }
        Menu(said, new List<(string, Action)> { ("Wake up", Wake) }, Wake);
    }

    /// <summary>She types her baby's name. Escape leaves it for later.</summary>
    private void NameBaby(string before, Action<string> then, string unchanged)
    {
        var c = _character!;
        var child = c.BabyIsGirl ? "daughter" : "son";
        Go(new NameScreen(_speech, $"{before}What will you name your {child}? Type a name, then press Enter. Escape to decide later.", _settings.KeyboardEcho,
            name =>
            {
                if (name.Length == 0) { then(unchanged); return; }
                c.BabyName = name;
                c.BabyNameAsked = true;
                SaveStore.Save(c);
                then($"You name your {child} {name}.");
            },
            () => then(unchanged)));
    }

    private void ShowBaby(string message, Action<string> back)
    {
        var c = _character!;
        var items = new List<(string, Action)>();
        void Back() { _scene = null; back($"You leave {Baby.Name(c)} to rest"); }
        void Do(Func<string> act, string scene, params string[] sounds)
        {
            var before = (c.BabyFedAt, c.BabyChangedAt, c.BabyBathDay, c.DirtyDiapers, c.HasCradle);
            var said = act();
            bool did = before != (c.BabyFedAt, c.BabyChangedAt, c.BabyBathDay, c.DirtyDiapers, c.HasCradle) || scene == "baby-rock";
            var goal = Goals.Advance(c);
            if (did && sounds.Length > 0) _speech.LeadWith(sounds);
            if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); said = $"{said.TrimEnd('.')}. {goal}"; }
            SaveStore.Save(c);
            if (c.SleepPending) { _scene = null; ShowGameMenu(said); return; }
            _scene = did ? scene : null;
            ShowBaby(said, back);
        }
        items.Add(($"Check on {Baby.Name(c)}", () => { _scene = null; if (Baby.Crying(c)) _speech.LeadWith("baby-cry"); ShowBaby(Baby.Check(c), back); }));
        items.Add((c.BabyName.Length > 0 ? "Change the baby's name" : "Name your baby", () => NameBaby("", said => ShowBaby(said, back), "The name stays as it is")));
        items.Add((c.Gender == Gender.Female ? "Nurse the baby" : "Feed the baby", () => Do(() => Baby.Nurse(c), "baby-nurse")));
        items.Add(("Change the diaper", () => Do(() => Baby.Change(c), "baby-change", "put-away")));
        items.Add((c.HasCradle ? "Rock the cradle" : "Walk and soothe the baby", () => Do(() => Baby.Rock(c), "baby-rock")));
        items.Add(("Give the baby a bath", () => Do(() => Baby.Bathe(c), "baby-bath", "wash")));
        if (c.DirtyDiapers > 0) items.Add(($"Wash diapers, {c.DirtyDiapers} waiting", () => Do(() => Baby.Wash(c), "baby-wash", "wash")));
        if (!c.HasCradle && _placeId == Place.Cabin)
            items.Add(($"Build a cradle, {Say.Count(Baby.CradleLogs, "log")}", () => Do(() =>
            {
                var said = Baby.BuildCradle(c);
                if (c.HasCradle) _speech.LeadWith("build");
                return said;
            }, "cradle")));
        items.Add(("Leave the baby to rest", Back));
        Go(new MenuScreen(_speech, message.TrimEnd('.'), items, Back, instantLetters: false));
    }

    private (string, Action) TendItem(Action<string> back) => ($"Tend {Baby.Name(_character!)}", () =>
    {
        if (Baby.Crying(_character!)) _speech.LeadWith("baby-cry");
        ShowBaby($"{Baby.Name(_character!)}. {Baby.Check(_character!)}", back);
    });

    private void ShowBoardingHouse(string title)
    {
        _speech.PlayBackground("boarding-house");
        var c = _character!;
        var items = new List<(string, Action)>
        {
            ($"Eat a plain meal, {OpeningContent.SpokenMoney(News.Cost(_character!, Rules.MealCents))}", EatMeal),
            ($"Buy a cup of coffee, {OpeningContent.SpokenMoney(News.Cost(_character!, Homestead.CoffeeCents))}", () =>
            {
                var said = Homestead.Coffee(c, goose: false);
                if (said != null) _speech.LeadWith("coins", "coffee");
                SaveStore.Save(c);
                ShowBoardingHouse(said == null ? "You can't afford coffee" : Food(AfterFood(said), "Widow Bell's boarding house"));
            }),
        };
        if (!Rules.WantsCoffee(c)) items.RemoveAt(1);
        if (!Rules.WantsFood(c)) items.RemoveAt(0);
        if (Workers.CanFeed(c)) items.Add(PartnerMeal(false, ShowBoardingHouse));
        if (Rules.CanGoToBed(c)) items.Add(BedItem());
        if (c.BabyBorn && !c.HasCabin) items.Add(TendItem(ShowBoardingHouse));
        if (Sewing.HasKit(c) && !c.HasCabin) items.Add(Work("Sit down and sew", "sewing", () => ShowSewing("Your sewing", ShowBoardingHouse)));
        if (People.Worth(c, People.WidowBell)) items.Add(("Talk to Widow Bell", () => TalkTo(People.WidowBell)));
        if (People.Worth(c, People.Doc)) items.Add(("Talk to Doc Whitfield", () => TalkTo(People.Doc)));
        if (c.TonicDay < c.Day && c.Fatigue >= 30)
            items.Add(($"Buy Doc Whitfield's tonic for weariness, {OpeningContent.SpokenMoney(News.Cost(c, TonicCents))}", BuyTonic));
        if (!c.HasCabin) AddHomeItems(items, ShowBoardingHouse);
        PlaceMenu(title, items);
    }

    /// <summary>"Buy your partner a meal", at either table, while she has one who hasn't been fed today.</summary>
    private (string, Action) PartnerMeal(bool goose, Action<string> show)
    {
        var c = _character!;
        var name = Workers.Hired(c)!.Name;
        return ($"Buy {name} a meal, {OpeningContent.SpokenMoney(News.Cost(_character!, goose ? Rules.GooseMealCents : Rules.MealCents))}", () =>
        {
            int before = c.MoneyCents;
            var said = Workers.Feed(c, goose);
            if (c.MoneyCents < before) _speech.LeadWith("coins");
            var rest = VoiceWorkers(said);
            if (Workers.IsTopNews(said)) _speech.AlsoLeadWith("goal-chime");
            SaveStore.Save(c);
            show(rest);
        });
    }

    private void ShowAssayer(string message)
    {
        _speech.PlayBackground("assayer");
        var c = _character!;
        var items = new List<(string, Action)>();
        if (c.GoldGrains > 0) items.Add(($"Sell your gold, {Rules.SpokenGold(c.GoldGrains)}", SellGold));
        if (Gear.Has(c, Gear.Claim) && OldClaim.Thin(c) && !c.HasOldClaim)
            items.Add(($"Stake a new claim up the creek, {Chores.Money(Gear.ClaimCents)}", () => Act(OldClaim.StakeNew, ShowAssayer, "coins")));
        if (c.HasOldClaim)
        {
            items.Add(("Sell your old claim", SellClaim));
            items.Add(("Put a partner on your old claim on shares", ShowShares));
        }
        if (c.Heard.Contains("ezra-claim") && !Gear.Has(c, Gear.Claim))
            items.Add(($"Stake a claim with Ezra Penny, {OpeningContent.SpokenMoney(Gear.ClaimCents)}", BuyClaim));
        if (People.Worth(c, People.EzraPenny)) items.Add(("Talk to Ezra Penny", () => TalkTo(People.EzraPenny)));
        PlaceMenu(message, items);
    }

    private void ShowWoodlot(string message)
    {
        _speech.PlayBackground("woodlot");
        var c = _character!;
        var items = new List<(string, Action)>();
        string title = message.TrimEnd('.');
        if (!Gear.Has(c, Gear.Axe) && Storage.Owns(c, Gear.Axe)) title += ". You aren't carrying your felling axe. It is where you put it";
        else if (!Gear.Has(c, Gear.Axe)) title += ". You need a felling axe. Hattie Mercer's general store sells one";
        else if (!c.Skills.Contains(Rules.WoodcuttingSkill)) title += ". Ask Dusty at the creek to show you how to swing your axe";
        else items.Add(Work("Chop wood", "axe", StartChopping));
        PlaceMenu(title, items);
    }

    private void ShowSawmill(string message)
    {
        _speech.PlayBackground("sawmill");
        var c = _character!;
        var items = new List<(string, Action)>();
        if (c.Logs > 0) items.Add(($"Sell your logs, {Say.Count(c.Logs, "log")}", SellLogs));
        if (c.HasOldClaim && !c.HasLongTom)
            items.Add(($"Buy lumber and build a long tom on your old claim, {Chores.Money(News.Cost(c, OldClaim.LongTomCents))}", () => Act(OldClaim.BuildLongTom, ShowSawmill, "build")));
        if (c.HasStable && !c.HasMule)
            items.Add(($"Buy Tom Ashby's mule, {Chores.Money(News.Cost(c, Mule.PriceCents))}", BuyMule));
        if (People.Worth(c, People.TomAshby)) items.Add(("Talk to Tom Ashby", () => TalkTo(People.TomAshby)));
        PlaceMenu(message, items);
    }

    private void ShowCabin(string message)
    {
        var c = _character!;
        if (c.ChimneyAblaze) { ShowChimneyFire(message); return; }
        _speech.PlayBackground("cabin", Hearth.Burning(c) ? "store-fire" : null);
        var items = new List<(string, Action)>();
        void Do(string said)
        {
            var goal = Goals.Advance(c);
            if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); said = $"{said.TrimEnd('.')}. {goal}"; }
            SaveStore.Save(c);
            ShowCabin(said);
        }
        message = message.TrimEnd('.');
        if (c.BabyBorn) items.Add(TendItem(ShowCabin));
        else if (Family.Expecting(c) && c.HasCabin && !c.HasCradle)
            items.Add(($"Build a cradle, {Say.Count(Baby.CradleLogs, "log")}", () =>
            {
                var said = Baby.BuildCradle(c);
                if (c.HasCradle) _speech.LeadWith("build");
                if (c.SleepPending) { SaveStore.Save(c); ShowGameMenu(said); }
                else Do(said);
            }));
        if (c.HasCabin)
        {
            if (Sewing.HasKit(c)) items.Add(Work("Sit down and sew", "sewing", () => ShowSewing("Your sewing", ShowCabin)));
            if (Jumpers.HasDog(c)) items.Add(($"Pet {Jumpers.DogName(c)}", () => PetDog(ShowCabin)));
            if (Jumpers.DogHungry(c) && c.HasScraps) items.Add(FeedDogItem(ShowCabin, "Your own ground"));
            AddHomeItems(items, ShowCabin);
            items.Add((c.HasStable ? "Visit the stable" : $"Build a stable, {Say.Count(Mule.StableLogs, "log")}", () => ShowStable(c.HasStable ? StableText() : "")));
            items.Add(("Tend your garden", () => ShowGarden(Garden.Check(c))));
            if (c.HasStrongbox) items.Add(("Open your strongbox", () => ShowStrongbox("Your strongbox")));
            items.Add((c.HasPen ? "Visit the dog pen" : $"Build a dog pen, {Say.Count(Jumpers.PenLogs, "log")}", () => ShowPen(c.HasPen ? PenText() : "")));
        }
        if (c.Logs > 0) items.Add(($"Stack your logs here, {Say.Count(c.Logs, "log")}", () =>
        {
            _speech.LeadWith("log-stack");
            Do(Homestead.Stack(c));
        }));
        if (!c.HasCabin)
        {
            var blocker = Homestead.CabinBlocker(c);
            if (blocker == "")
                items.Add(($"Raise your cabin. It takes {Homestead.CabinLogsNeeded} logs, your sack of nails and eight hours", () =>
                {
                    var said = Homestead.Raise(c);
                    if (c.HasCabin) _speech.LeadWith("build");
                    Do(said);
                }));
            else
            {
                var progress = Homestead.Progress(c);
                if (!message.Contains(progress.TrimEnd('.'))) message = $"{message}. {progress}".TrimEnd('.');
                if (blocker != progress) message = $"{message}. {blocker}";
            }
        }
        else
        {
            if (!c.HasBunk)
            {
                if (c.CabinLogs >= Homestead.BunkLogs && !Gear.Has(c, Gear.BedNails) && Storage.Owns(c, Gear.BedNails))
                    message = $"{message}. To build a bed, carry your paper of bed nails here. It is where you put it";
                else if (c.CabinLogs >= Homestead.BunkLogs && !Gear.Has(c, Gear.BedNails))
                    message = $"{message}. To build a bed you need a paper of nails from Hattie's general store, {News.Price(c, 20)} cents";
                else if (c.CabinLogs >= Homestead.BunkLogs)
                    items.Add(($"Build a bed, {Say.Count(Homestead.BunkLogs, "log")}", () =>
                    {
                        var said = Homestead.BuildBunk(c);
                        if (c.HasBunk) _speech.LeadWith("build");
                        Do(said);
                    }));
                else message = $"{message}. A bed takes {Say.Count(Homestead.BunkLogs, "log")}, and you have {c.CabinLogs} stacked";
            }
            else if (Rules.CanGoToBed(c)) items.Add(("Sleep in your own bed, free", GoToOwnBed));
            if (c.CabinLogs > 0) items.Add(($"Take logs from your stack, {c.CabinLogs} stacked", () => Do(Homestead.TakeLogs(c))));
            foreach (var chest in c.Chests)
            {
                var picked = chest;
                items.Add(($"{Storage.Label(c, chest)}, open it", () => ShowChest(picked, "")));
            }
            if (c.Chests.Count < Storage.MaxChests)
                items.Add(($"Build a chest, {Say.Count(Storage.ChestLogs, "log")} and a paper of nails", () =>
                {
                    var blocker = Storage.ChestBlocker(c);
                    if (blocker != "") { ShowCabin(blocker); return; }
                    _speech.LeadWith("build", "goal-chime");
                    Do(Storage.BuildChest(c));
                }));
            if (c.Chimney == "")
                items.Add(($"Build a stick and clay chimney, {Say.Count(Hearth.StickLogs, "log")}", () =>
                {
                    var was = c.Chimney;
                    var said = Hearth.Build(c, Hearth.Stick);
                    if (c.Chimney != was) _speech.LeadWith("log-stack", "build");
                    Do(said);
                }));
            if (c.Chimney != Hearth.Stone)
                items.Add(($"Build a stone chimney, {Say.Count(Hearth.StoneLoads, "load")} of stone and {Say.Count(Hearth.StoneLogs, "log")}", () =>
                {
                    var was = c.Chimney;
                    var said = Hearth.Build(c, Hearth.Stone);
                    if (c.Chimney != was) _speech.LeadWith("build-stone");
                    Do(said);
                }));
            if (c.Chimney != "")
            {
                if (Hearth.Burning(c)) items.Add(("Put out the fire", () => Do(Hearth.PutOut(c))));
                else items.Add(("Light a fire, 1 log", () => Do(Hearth.Light(c))));
            }
            if (Homestead.PotAtHome(c) && c.CoffeeCups > 0 && Rules.WantsCoffee(c))
                items.Add(($"Make a cup of coffee, beans for {Say.Count(c.CoffeeCups, "cup")}", () =>
                {
                    int had = c.CoffeeCups;
                    var said = Homestead.HomeCoffee(c);
                    if (c.CoffeeCups == had) { ShowCabin(said); return; }
                    _speech.LeadWith("coffee");
                    var goal = Goals.Advance(c);
                    var words = Food(AfterFood(said), c.CoffeeCups == 0 ? "That was the last of your beans" : "Your cabin");
                    if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); words = $"{words.TrimEnd('.')}. {goal}"; }
                    SaveStore.Save(c);
                    _scene = "coffee"; // the picture of the pot on the fire, until she does something else
                    ShowCabin(words);
                    _scene = null;
                }));
            if (c.Fatigue >= 20) items.Add(("Sit on your step and rest", RestAwhile));
        }
        PlaceMenu(c.HasCabin && message == "Your own ground" ? "Your cabin" : message, items);
    }

    /// <summary>A stick chimney is alight. Leaving pushes it over, which always saves the cabin.</summary>
    private void ShowChimneyFire(string message)
    {
        var c = _character!;
        _speech.PlayBackground("cabin", "store-fire");
        void Do(string said) { SaveStore.Save(c); ShowCabin(said); }
        void Push() => Do(Hearth.PushAway(c));
        var items = new List<(string, Action)>();
        if (c.WaterByHearth)
            items.Add(("Throw your bucket of water on it", () => { _speech.LeadWith("wade-in"); Do(Hearth.DouseWithBucket(c)); }));
        items.Add(("Run to the creek for water", () => { _speech.LeadWith("wade-in"); Do(Hearth.DouseFromCreek(c)); }));
        items.Add(("Push the chimney away from the cabin", Push));
        Go(new MenuScreen(_speech, message, items, Push, instantLetters: false));
    }

    // ---- Chests, and things set down

    private void ShowChest(Chest chest, string said)
    {
        var c = _character!;
        var title = $"{Storage.Label(c, chest)}. It holds {Math.Round(Storage.Weight(chest), 1):0.#} of {Storage.ChestLimitLb:0} pounds";
        void Back() { _speech.LeadWith("chest-close"); ShowCabin("Your cabin"); }
        var items = new List<(string, Action)>
        {
            ("Put things in", () => ShowPutIn(chest, "")),
            ("Take things out", () => ShowPickUp(chest, "Take things out", chest)),
            ("View what is inside", () => ShowContents(chest)),
            ("Name this chest", () => Go(new NameScreen(_speech,
                "Type a name for this chest, then press Enter. Escape leaves it as it was.", _settings.KeyboardEcho,
                name =>
                {
                    if (name.Length > 0) chest.Name = name;
                    SaveStore.Save(c);
                    ShowChest(chest, "");
                },
                () => ShowChest(chest, "")))),
            ("Color this chest", () => ShowChestColors(chest)),
            ("Back to the cabin", Back),
        };
        Go(new MenuScreen(_speech, said.Length > 0 ? $"{said.TrimEnd('.')}. {title}" : title, items, Back) { KeepsP = true });
    }

    private void ShowPutIn(Chest chest, string said)
    {
        var c = _character!;
        void Back() => ShowChest(chest, "");
        var items = new List<(string, Action)>();
        foreach (var (name, lb, id) in Rules.CarriedItems(c))
        {
            if (id == null) continue;
            var picked = id;
            items.Add(($"{name}, {Rules.SpokenPounds(lb)}", () =>
            {
                _speech.LeadWith("put-away");
                var result = Storage.PutInChest(c, chest, picked);
                SaveStore.Save(c);
                ShowPutIn(chest, result);
            }));
        }
        if (items.Count == 0) { ShowChest(chest, $"{said} You have nothing to put in".Trim()); return; }
        items.Add(("Back to the chest", Back));
        Go(new MenuScreen(_speech, $"{said} Put things in. Enter puts one in".Trim(), items, Back, instantLetters: false));
    }

    /// <summary>Takes things from a chest, or picks up what she set down when no chest is given.</summary>
    private void ShowPickUp(Pile pile, string heading, Chest? chest = null, string said = "")
    {
        var c = _character!;
        void Back()
        {
            if (chest != null) ShowChest(chest, "");
            else Stay(said.Length > 0 ? said : "You leave them where they are");
        }
        var items = new List<(string, Action)>();
        foreach (var (id, label) in Storage.Contents(pile))
        {
            var picked = id;
            items.Add((label, () =>
            {
                _speech.LeadWith("pick-up");
                var result = Storage.Take(c, pile, picked);
                SaveStore.Save(c);
                ShowPickUp(pile, heading, chest, result);
            }));
        }
        if (items.Count == 0)
        {
            if (chest != null) ShowChest(chest, $"{said} It is empty".Trim());
            else Stay($"{said} Nothing is left here".Trim());
            return;
        }
        items.Add(("Back", Back));
        Go(new MenuScreen(_speech, $"{said} {heading}. Enter takes one".Trim(), items, Back, instantLetters: false));
    }

    private void ShowContents(Chest chest)
    {
        void Back() => ShowChest(chest, "");
        var items = Storage.Contents(chest).Select(x => (x.Label, (Action)(() => { }))).ToList();
        if (items.Count == 0) { ShowChest(chest, "It is empty"); return; }
        items.Add(("Back to the chest", Back));
        Go(new MenuScreen(_speech, "Inside the chest", items, Back, instantLetters: false));
    }

    private void ShowChestColors(Chest chest)
    {
        var c = _character!;
        var items = new List<(string, Action)>();
        foreach (var color in Storage.Colors.Append(""))
        {
            var picked = color;
            items.Add((color.Length == 0 ? "No paint" : char.ToUpperInvariant(color[0]) + color[1..], () =>
            {
                chest.Color = picked;
                SaveStore.Save(c);
                ShowChest(chest, "");
            }));
        }
        Go(new MenuScreen(_speech, "Choose a color", items, () => ShowChest(chest, ""), instantLetters: false));
    }

    /// <summary>Enter on a thing in the inventory: put it in a chest here, or set it down.</summary>
    private void ShowPutAway(string id, IScreen back)
    {
        var c = _character!;
        void Return() { _screen = back; _speech.Speak("Back to the game."); }
        void Done(string said)
        {
            SaveStore.Save(c);
            Stay(said.TrimEnd('.'));
        }
        var items = new List<(string, Action)>();
        var place = _place != null ? _placeId : null;
        if (place == Place.Cabin)
            foreach (var chest in c.Chests)
            {
                var picked = chest;
                items.Add(($"Put it in {Storage.Label(c, chest)}", () =>
                {
                    _speech.LeadWith("put-away");
                    Done(Storage.PutInChest(c, picked, id));
                }));
            }
        if (Storage.CanSetDown(place))
            items.Add(("Set it down here", () =>
            {
                _speech.LeadWith("set-down");
                Done(Storage.SetDown(c, place!, id));
            }));
        var title = items.Count > 0
            ? $"The {Storage.Name(id)}"
            : "You can't leave things here. Set them down at the creek, the woodlot, the rock face or your cabin";
        items.Add(("Keep it", Return));
        Go(new MenuScreen(_speech, title, items, Return, instantLetters: false));
    }

    // ---- The tool in her hands

    private static readonly (string Id, string? Gear, string Name)[] ToolKeys =
    {
        ("pan", null, "gold pan"), ("shovel", Gear.Shovel, "shovel"), ("axe", Gear.Axe, "felling axe"), ("pick", Gear.Pick, "miner's pick"),
        ("hoe", Gear.Hoe, "garden hoe"), ("sewing", Gear.SewingKit, "needle and thread"),
    };

    /// <summary>The number keys: 1 pan, 2 shovel and pan, 3 axe, 4 pick, 5 hoe, 6 needle and thread.</summary>
    private void QuickEquip(int slot)
    {
        var c = _character!;
        var tool = ToolKeys[slot];
        if (tool.Gear != null && !Gear.Has(c, tool.Gear))
        {
            _speech.Speak(Storage.Owns(c, tool.Gear)
                ? $"You aren't carrying your {tool.Name}. It is where you put it."
                : $"You don't have a {tool.Name} yet.");
            return;
        }
        if (c.Equipped == tool.Id)
        {
            _speech.Speak($"You are already holding {Rules.EquippedName(c)}.");
            return;
        }
        c.Equipped = tool.Id;
        SaveStore.Save(c);
        var said = $"You take up {Rules.EquippedName(c)}.";
        // The creek's menu names the tool, so it is read out afresh.
        if (_screen is MenuScreen && _place != null && _placeId == Place.Creek) Stay(said);
        else _speech.Speak(said);
    }


    /// <summary>Shift+E on the street: choose the tool she holds. Whatever she holds decides the work: pan or shovel pans, axe chops, pick mines.</summary>
    private void ShowEquipMenu()
    {
        (_screen as WalkScreen)?.Halt();
        var c = _character!;
        Rules.FixEquipped(c);
        var items = new List<(string, Action)>();
        void Add(string id, string label) =>
            items.Add(($"{(c.Equipped == id ? label + ", in your hands now" : label)}. Key {Array.FindIndex(ToolKeys, t => t.Id == id) + 1}", () => Equip(id)));
        Add("pan", (Gear.Has(c, Gear.TinPan) ? "Tin gold pan" : "Borrowed gold pan") + ", for panning");
        if (Gear.Has(c, Gear.Shovel))
            Add("shovel", "Shovel and pan together. You dig the gravel and wash it, so every find is " +
                          $"{Say.Count(Rules.ShovelGrainsBonus, "grain")} bigger, but each pan tires you more");
        if (Gear.Has(c, Gear.Axe)) Add("axe", "Felling axe, for chopping wood");
        if (Gear.Has(c, Gear.Pick)) Add("pick", "Miner's pick, for the rock face");
        if (Gear.Has(c, Gear.Hoe)) Add("hoe", "Garden hoe, for digging your garden plot");
        if (Gear.Has(c, Gear.SewingKit)) Add("sewing", "Needle, thread and thimble, for sewing");
        Go(new MenuScreen(_speech, $"What will you take in hand? You are holding {Rules.EquippedName(c)}", items,
            () => Stay("Back on the street"), instantLetters: false));
    }

    private void Equip(string id)
    {
        var c = _character!;
        if (c.Equipped == id)
        {
            Stay($"You are already holding {Rules.EquippedName(c)}");
            return;
        }
        c.Equipped = id;
        SaveStore.Save(c);
        Stay($"You take up {Rules.EquippedName(c)}. Your work is now {Rules.EquippedWork(c)}");
    }

    private void TalkTo(string personId, Action<string>? show = null)
    {
        var c = _character!;
        int knownBefore = c.Heard.Count + c.KnownPlaces.Count;
        var text = People.Talk(c, personId);
        if (c.Heard.Count + c.KnownPlaces.Count > knownBefore)
        {
            Rules.AddEffort(c, 2, 3); // learning something new sharpens her Wits
            Rules.AddEffort(c, 3, 5); // and talking with people is practice for her Charm
        }
        var friends = People.Befriend(c, personId);
        SaveStore.Save(c);
        var spoken = PlayVoice(text);
        if (friends.Length > 0) spoken = $"{spoken} {friends}".Trim();
        (show ?? Stay)(spoken.Length > 0 ? spoken : "You finish talking");
    }

    /// <summary>
    /// If the text starts with a line Dusty or Tom has a recording for, queues the recording to play first and returns
    /// what is still left to say. With character voices off, or no sound, the whole text comes back to be spoken.
    /// </summary>
    private string PlayVoice(string text)
    {
        var (file, rest) = VoiceLines.Split(text);
        if (file == null || !CanVoice(file)) return text;
        _speech.Note(text);
        _speech.AlsoLeadWith(file);
        return rest;
    }

    private bool CanVoice(string file) => _settings.CharacterVoices && _audio.EffectsOn && _audio.Exists(file);

    /// <summary>
    /// Plays a partner's lines in their own voice and leaves the rest for the screen reader. With voices off or missing,
    /// the text comes back whole, so the reader says who spoke and what they said.
    /// </summary>
    private string VoiceWorkers(string said)
    {
        var rest = said;
        foreach (var w in Workers.All)
            foreach (var (line, file) in w.Lines)
            {
                var quoted = w.Says(line);
                if (!rest.Contains(quoted) || !CanVoice(file)) continue;
                _speech.AlsoLeadWith(file);
                rest = rest.Replace(quoted, "").Replace("  ", " ").Trim();
            }
        if (rest != said) _speech.Note(said);
        return rest;
    }

    private void AxeLesson()
    {
        var c = _character!;
        c.Skills.Add(Rules.WoodcuttingSkill);
        c.Heard.Add("axe-lesson");
        Rules.AddEffort(c, 2, 3);
        var goal = Goals.Advance(c);
        SaveStore.Save(c);
        var spoken = PlayVoice(VoiceLines.DustyAxeLesson +
            " Dusty walks you through your first swings, and you learn woodcutting. At the woodlot, press Enter to swing and listen to the tree. A log is heavy, so mind how much you can carry.");
        if (goal.Length > 0) { _speech.AlsoLeadWith("goal-chime"); spoken = $"{spoken} {goal}".Trim(); }
        Stay(spoken);
    }

    private void StartChopping() => StartChopping(false);

    private void StartChopping(bool auto)
    {
        var c = _character!;
        if (Rules.CarriedLb(c) + Rules.LogWeightLb > Rules.CarryLimitLb(c))
        {
            Stay("You can't carry another log right now. Sell them, or stack them at your cabin site, first");
            return;
        }
        Go(new ChoppingScreen(_speech, _settings, c, summary =>
        {
            SaveStore.Save(c);
            if (c.SleepPending) StartSleep(summary);
            else ShowGameMenu(summary);
        }) { AutoAtStart = auto });
    }

    private void SellLogs()
    {
        var c = _character!;
        var count = c.Logs;
        var deal = NewDeal(Haggle.Tom, selling: true, count * News.Cost(_character!, Rules.LogCents));
        // Tom greets the timber as she brings it in, before any price is named.
        ShowDeal(deal, PlayVoice($"{VoiceLines.TomLogs} At the sawmill, Tom Ashby looks over your {Say.Count(count, "log")}."), $"your {Say.Count(count, "log")}", true,
            cents => CompleteLogSale(count, cents), () => Stay("You decide to hold on to your logs for now"));
    }

    private void CompleteLogSale(int count, int cents)
    {
        var c = _character!;
        c.Logs = 0;
        c.MoneyCents += cents;
        _speech.LeadWith("coins");
        Rules.AddEffort(c, 3, 2); // dealing fairly with a sawyer is practice for her Charm
        SaveStore.Save(c);
        var spoken = $"Tom Ashby counts {Say.Count(count, "log")} twice and pays you {OpeningContent.SpokenMoney(cents)}. You now have {OpeningContent.SpokenMoney(c.MoneyCents)}.";
        Stay(spoken);
    }

    private void ShowStore(string message)
    {
        _audio.PlayBackground("store-clock", "store-fire");
        var c = _character!;
        if (News.Hattie(c))
        {
            SaveStore.Save(c);
            message = $"{message.TrimEnd('.')}. {Told("Hattie Mercer wipes her hands on her apron", "She says", VoiceLines.HattieGold)}. Word is that meals, beds and wages are going up all over town";
        }
        var items = new List<(string, Action)>();
        foreach (var item in Gear.ForSale)
        {
            if (Storage.Owns(c, item.Id)) continue;
            if (Gear.ForBaby.Contains(item.Id) && !Baby.Applies(c)) continue;
            if (item.Id == Gear.Soap && c.SoapWashes > 0) continue;
            if (item.Id is Gear.Hoe or Gear.Seeds && !c.HasCabin) continue;
            if (item.Id == Gear.Seeds && c.SeedPapers > 0) continue;
            if (item.Id == Gear.StableNails && (!c.HasCabin || c.HasStable)) continue;
            if (item.Id == Gear.Saddlebags && !c.HasMule) continue;
            if (item.Id == Gear.CoffeePot && !c.HasCabin) continue;
            if (item.Id == Gear.CoffeeBeans && (!c.HasCabin || c.CoffeeCups > 2)) continue;
            if (item.Id == Gear.Oats && (!c.HasStable || c.MuleOats > 2)) continue;
            // Thread and needles only matter once she sews, and only when she is running short.
            if (item.Id == Gear.Thread && (!Sewing.HasKit(c) || c.ThreadYards >= Sewing.SpoolYards)) continue;
            if (item.Id == Gear.Needles && (!Sewing.HasKit(c) || c.Needles >= Sewing.PaperNeedles)) continue;
            if (item.Id == Gear.Cloth && (!Sewing.HasKit(c) || c.ClothYards >= Sewing.BoltYards)) continue;
            if (item.Id == Gear.Flannel && (!Baby.Applies(c) || c.HasBabyClothes || c.Flannel > 0)) continue;
            if (item.Id == Gear.Pick && !Rules.MiningUnlocked(c)) continue; // the pick appears once she is ready for the rock face
            if (item.Id == Gear.Satchel && Rules.PanningLevel(c) < Gear.SatchelLevel) continue;
            if (item.Id == Gear.RockerBox && Rules.PanningLevel(c) < Workers.RockerLevel) continue;
            if (item.Id == Gear.CabinNails && (c.HasCabin || Rules.PanningLevel(c) < Homestead.CabinLevel)) continue;
            if (item.Id == Gear.BedNails && (!c.HasCabin || c.HasBunk)) continue;
            if (item.Id == Gear.ChestNails && (!c.HasCabin || c.Chests.Count >= Storage.MaxChests)) continue;
            var picked = item;
            items.Add(($"{item.Name}, {OpeningContent.SpokenMoney(News.Price(c, item.Cents))}{(item.WeightLb > 0 ? ", " + Rules.SpokenPounds(item.WeightLb) : "")}. {item.Description}", () => BuyGear(picked)));
        }
        if (c.Provisions < Gear.MaxProvisions)
            items.Add(($"Bread and bacon for the road, {OpeningContent.SpokenMoney(News.Price(c, Gear.ProvisionCents))}. Eases hunger wherever you are. It weighs {Rules.SpokenPounds(Gear.ProvisionWeightLb)}. You carry {c.Provisions}.", BuyProvisions));
        if (c.HasCabin && !c.HasStrongbox)
            items.Add(($"Iron strongbox, {Chores.Money(News.Cost(c, Jumpers.StrongboxCents))}. Money locked in it can't be stolen. {Jumpers.Capacity}.", () =>
                Act(Jumpers.BuyStrongbox, ShowStore, "strongbox")));
        if (c.Produce > 0)
            items.Add(($"Sell your garden baskets, {c.Produce} for {Chores.Money(Garden.SellPrice(c))}", () => Act(Garden.Sell, ShowStore, "coins")));
        if (People.Worth(c, People.HattieMercer)) items.Add(("Talk to Hattie Mercer", () => TalkTo(People.HattieMercer)));
        items.Add(("Open the game menu", ShowPackMenu));
        items.Add(("Walk out of the store", () => { _speech.LeadWith("door-close"); ShowGameMenu("You step back out onto the road"); }));
        _storeScreen = new MenuScreen(_speech, WithCash(message), items,
            () => { _speech.LeadWith("door-close"); ShowGameMenu("You step back out onto the road"); }, instantLetters: false);
        Go(_storeScreen);
    }

    private void BuyGear(Gear.Item item)
    {
        var c = _character!;
        int asking = News.Price(c, item.Cents);
        if (c.MoneyCents < asking * 85 / 100)
        {
            ShowStore($"Hattie shakes her head. You can't afford the {item.Name.ToLowerInvariant()} yet");
            return;
        }
        if (Rules.CarriedLb(c) + item.WeightLb > Rules.CarryLimitLb(c))
        {
            ShowStore($"That is too heavy for you to carry right now. You carry {Rules.CarriedLb(c):0.#} of {Rules.CarryLimitLb(c):0.#} pounds, and the {item.Name.ToLowerInvariant()} weighs {Rules.SpokenPounds(item.WeightLb)}");
            return;
        }
        var deal = NewDeal(Haggle.Hattie, selling: false, asking);
        ShowDeal(deal, $"Hattie Mercer sets the {item.Name.ToLowerInvariant()} on the counter.", $"the {item.Name.ToLowerInvariant()}", false,
            price => CompletePurchase(item, price), () => ShowStore("You leave it on the counter for now"));
    }

    private Haggle NewDeal(Haggle.Merchant merchant, bool selling, int cents) =>
        new(merchant, selling, cents, failures: _haggleFailures.GetValueOrDefault(merchant.Name));

    /// <summary>
    /// The price is named and she can take it, haggle, or walk away. Selling, the price rises when she haggles well; buying, it falls.
    /// Two failed tries and the merchant is done talking price for this visit.
    /// </summary>
    private void ShowDeal(Haggle deal, string intro, string what, bool selling, Action<int> onAccept, Action onLeave)
    {
        var c = _character!;
        var items = new List<(string, Action)>();
        var price = OpeningContent.SpokenMoney(deal.PriceCents);
        items.Add((selling ? $"Take {price} for {what}" : $"Pay {price} for {what}", () => onAccept(deal.PriceCents)));
        if (deal.CanTry)
        {
            var chance = deal.Chance(c);
            var odds = chance < 35 ? "a slim chance" : chance < 55 ? "a fair chance" : "a good chance";
            items.Add(($"Haggle for a better price. You have {odds}", () =>
            {
                var said = deal.Try(c);
                _haggleFailures[deal.Who.Name] = deal.Failures;
                ShowDeal(deal, HagglingReply(deal.Who.Name, said), what, selling, onAccept, onLeave);
            }));
        }
        items.Add(("Walk away", onLeave));
        string offer = selling ? $"{deal.Who.Name} offers {price}" : $"{deal.Who.Name} asks {price}";
        Go(new MenuScreen(_speech, $"{intro} {offer}".Trim(), items, onLeave, instantLetters: false));
    }

    /// <summary>
    /// Plays the merchant's answer in their own voice, leaving only the price for the screen reader. Without the
    /// recordings, the reader says who is speaking and what they said. A last refusal is two lines, one after the other.
    /// </summary>
    private string HagglingReply(string who, string said)
    {
        var rest = said;
        while (rest.Length > 0)
        {
            var next = PlayVoice(rest);
            if (next == rest) return $"{who} says, \"{rest}\"";
            rest = next;
        }
        return rest;
    }

    private void CompletePurchase(Gear.Item item, int cents)
    {
        var c = _character!;
        if (c.MoneyCents < cents)
        {
            ShowStore($"Hattie shakes her head. You can't afford the {item.Name.ToLowerInvariant()} at {OpeningContent.SpokenMoney(cents)}. You have {OpeningContent.SpokenMoney(c.MoneyCents)}");
            return;
        }
        c.MoneyCents -= cents;
        if (item.Id == Gear.Soap) c.SoapWashes += Baby.WashesPerCake; // soap gets used up, so it isn't carried as an item
        else if (item.Id == Gear.Seeds) c.SeedPapers++;
        else if (item.Id == Gear.Thread) c.ThreadYards += Sewing.SpoolYards;
        else if (item.Id == Gear.Needles) c.Needles += Sewing.PaperNeedles;
        else if (item.Id == Gear.Cloth) c.ClothYards += Sewing.BoltYards;
        else if (item.Id == Gear.Flannel) c.Flannel++;
        else if (item.Id == Gear.Oats) c.MuleOats += Mule.OatsFeeds;
        else if (item.Id == Gear.CoffeeBeans) c.CoffeeCups += Homestead.BeanCups;
        else c.Items.Add(item.Id);
        if (item.Id == Gear.Saddlebags) c.PokeCapacityGrains += Mule.SaddlebagGrains;
        if (Baby.HasSupplies(c)) c.HadBabySupplies = true;
        string hold = item.Id is Gear.Shovel or Gear.Axe or Gear.Pick ? " Press Shift+E on the street to take it in your hands." : "";
        if (item.Id == Gear.Poke) c.PokeCapacityGrains += 200;
        if (item.Id == Gear.Satchel) c.PokeCapacityGrains += Gear.SatchelGrains;
        // The first purchase comes threaded: a spool and a few needles with the thimble.
        if (item.Id == Gear.SewingKit) (c.ThreadYards, c.Needles) = (Sewing.SpoolYards, Sewing.KitNeedles);
        var goal = Goals.Advance(c);
        if (item.Id is Gear.Satchel or Gear.Saddlebags) _speech.LeadWith("coins", "satchel");
        else _speech.LeadWith("coins");
        if (goal.Length > 0) _speech.AlsoLeadWith("goal-chime");
        SaveStore.Save(c);
        ShowStore($"You buy the {item.Name.ToLowerInvariant()} for {OpeningContent.SpokenMoney(cents)}.{hold} {goal}".Trim());
    }

    private void BuyProvisions()
    {
        var c = _character!;
        // A cent short is fine here: a good haggle takes that cent off.
        if (c.MoneyCents < News.Price(c, Gear.ProvisionCents) - 1)
        {
            ShowStore("You can't afford that yet");
            return;
        }
        if (Rules.CarriedLb(c) + Gear.ProvisionWeightLb > Rules.CarryLimitLb(c))
        {
            ShowStore("You can't carry any more right now");
            return;
        }
        var deal = NewDeal(Haggle.Hattie, selling: false, News.Price(c, Gear.ProvisionCents));
        ShowDeal(deal, "Hattie Mercer reaches for the bread and bacon.", "the bread and bacon", false,
            CompleteProvisionPurchase, () => ShowStore("You leave it on the counter for now"));
    }

    private void CompleteProvisionPurchase(int cents)
    {
        var c = _character!;
        if (c.MoneyCents < cents)
        {
            ShowStore($"Hattie shakes her head. You can't afford the bread and bacon at {OpeningContent.SpokenMoney(cents)}. You have {OpeningContent.SpokenMoney(c.MoneyCents)}");
            return;
        }
        c.MoneyCents -= cents;
        c.Provisions++;
        _speech.LeadWith("coins");
        SaveStore.Save(c);
        ShowStore($"Hattie wraps bread and bacon in paper for you, for {OpeningContent.SpokenMoney(cents)}");
    }

    /// <summary>After food or drink she hears how she is. The setting chooses the full H key report or just one line.</summary>
    private string AfterFood(string said) => $"{said} {(_settings.ConditionAfterFood ? Rules.Condition(_character!) : Rules.ShortCondition(_character!))}";

    /// <summary>Words about a meal or a drink, or only where she is when she would rather just hear it.
    /// With sound effects off the words are always said, so something tells her it happened.</summary>
    private string Food(string said, string quiet) => QuietFood ? quiet : said;

    private bool QuietFood => !_settings.FoodWords && _speech.EffectsOn;

    private void EatProvisions()
    {
        var said = EatOne();
        _speech.LeadWith("eat");
        Stay(Food(said, "Back on the street").TrimEnd('.'));
    }

    /// <summary>E: eat without leaving the menu or the spot she is in.</summary>
    private void EatFromPack()
    {
        if (_character!.Provisions <= 0) _speech.Speak("You have no bread and bacon. Hattie Mercer's general store sells it.");
        else
        {
            var said = EatOne();
            if (QuietFood) _speech.SoundOnly("eat", said);
            else { _speech.LeadWith("eat"); _speech.Speak(said); }
        }
    }

    private string EatOne()
    {
        var c = _character!;
        c.Provisions--;
        c.HasScraps = true;
        c.Hunger = Math.Max(0, c.Hunger - Gear.ProvisionRelief);
        c.Fatigue = Math.Max(0, c.Fatigue - Rules.ProvisionFatigueRelief);
        SaveStore.Save(c);
        return AfterFood($"You eat bread and bacon from your pack. {Say.Count(c.Provisions, "portion")} left.");
    }

    private void BuyClaim()
    {
        var c = _character!;
        if (c.MoneyCents < Gear.ClaimCents)
        {
            Stay($"Ezra Penny shakes his head. A claim costs {OpeningContent.SpokenMoney(Gear.ClaimCents)}, and you have {OpeningContent.SpokenMoney(c.MoneyCents)}");
            return;
        }
        c.MoneyCents -= Gear.ClaimCents;
        c.Items.Add(Gear.Claim);
        var goal = Goals.Advance(c);
        _speech.LeadWith("coins");
        if (goal.Length > 0) _speech.AlsoLeadWith("goal-chime");
        SaveStore.Save(c);
        Stay($"Ezra Penny writes your name in his book. The claim is yours. It lies north up the creek bank, past the bend. {goal}".Trim());
    }

    private void StartPanning() => StartPanning(false);

    private void StartPanning(bool auto)
    {
        if (Rules.PokeRoom(_character!) == 0)
        {
            Stay("Your poke is full. Sell your gold first");
            return;
        }
        Go(new PanningScreen(_speech, _settings, _character!, _water.Water,
            summary =>
            {
                SaveStore.Save(_character!);
                if (_character!.SleepPending) StartSleep(summary);
                else ShowGameMenu(summary);
            },
            () => Stay("You decide not to pan just yet")) { AutoAtStart = auto });
    }

    /// <summary>Ctrl+I: everything she carries and wears, with weights. Escape returns to where she was.</summary>
    private void ShowInventory()
    {
        var c = _character!;
        var back = _screen;
        var items = new List<(string, Action)>();
        // Things can be put away from the street or a menu, not in the middle of a piece of work.
        bool canPutAway = back is WalkScreen or MenuScreen;
        foreach (var (name, lb, id) in Rules.CarriedItems(c))
        {
            var picked = id;
            items.Add(($"{name}, {Rules.SpokenPounds(lb)}", () =>
            {
                if (picked != null && canPutAway) ShowPutAway(picked, back);
            }));
        }
        items.Add((Rules.WearingText(c), () => { }));
        items.Add(("Back to the game", () => { _screen = back; _speech.Speak("Back to the game."); }));
        Go(new MenuScreen(_speech,
            $"Inventory. You carry {Math.Round(Rules.CarriedLb(c), 1):0.#} of {Rules.CarryLimitLb(c):0.#} pounds. Enter on a thing puts it away. Escape goes back",
            items, () => { _screen = back; _speech.Speak("Back to the game."); }, instantLetters: false));
    }

    private void StartMining() => StartMining(false);

    private void StartMining(bool auto)
    {
        var c = _character!;
        var blocker = Rules.MiningBlocker(c);
        if (blocker != "") { ShowGameMenu(blocker); return; }
        if (Rules.PokeRoom(c) == 0) { Stay("Your poke is full. Sell your gold first"); return; }
        Go(new MiningScreen(_speech, c, summary =>
        {
            SaveStore.Save(c);
            if (c.SleepPending) StartSleep(summary);
            else ShowGameMenu(summary);
        }) { AutoAtStart = auto });
    }

    private void EatMeal()
    {
        var c = _character!;
        if (c.MoneyCents < News.Cost(c, Rules.MealCents))
        {
            Stay("You can't afford a meal. Sell some gold first");
            return;
        }
        c.MoneyCents -= News.Cost(c, Rules.MealCents);
        c.Hunger = Math.Max(0, c.Hunger - Rules.MealRelief);
        c.HasScraps = true;
        c.Fatigue = Math.Max(0, c.Fatigue - Rules.MealFatigueRelief);
        _speech.LeadWith("coins", "eat");
        SaveStore.Save(c);
        Stay(Food(AfterFood($"You eat a plain, hot meal at the boarding house and feel better. You have {OpeningContent.SpokenMoney(c.MoneyCents)} left."), "Widow Bell's boarding house"));
    }

    private void DrinkFromCreek()
    {
        var c = _character!;
        c.Thirst = 0;
        c.Fatigue = Math.Max(0, c.Fatigue - Rules.DrinkFatigueRelief);
        _speech.LeadWith("drink");
        SaveStore.Save(c);
        Stay(Food(AfterFood("You kneel at the creek and drink the cold water."), "At the creek"));
    }

    // ---- The Golden Goose

    private void EnterGoose()
    {
        var c = _character!;
        _speech.LeadWith("door-open");
        // The honk plays on its own a moment later, so Hen's voice and the menu can't cut it off.
        _speech.PlayKeptAfter("goose-honk", 450);
        var text = PlayVoice(Goose.Welcome(c));
        if (News.Hen(c))
            text = $"{text.TrimEnd('.')}. {Told("Hen leans in close", "She says", VoiceLines.HenGold)}".TrimStart('.', ' ');
        SaveStore.Save(c);
        ShowGoose(text);
    }

    /// <summary>News someone brings her: their own voice when it is recorded, or the words with who said them.</summary>
    private string Told(string lead, string who, string line)
    {
        var rest = PlayVoice(line);
        return rest.Length > 0 ? $"{lead}. {who}, \"{rest}\"" : lead;
    }

    private void ShowGoose(string message)
    {
        _storeScreen = null;
        _audio.PlayBackground("goose", "store-fire");
        var c = _character!;
        void Leave()
        {
            _speech.LeadWith("door-close");
            ShowGameMenu("You step back out under the golden goose");
        }
        var items = new List<(string, Action)>
        {
            ($"Buy a hearty meal, {OpeningContent.SpokenMoney(News.Cost(_character!, Rules.GooseMealCents))}", EatAtGoose),
            ($"Buy a cup of good coffee, {OpeningContent.SpokenMoney(News.Cost(_character!, Homestead.GooseCoffeeCents))}", () =>
            {
                var said = Homestead.Coffee(c, goose: true);
                if (said != null) _speech.LeadWith("coins", "coffee");
                SaveStore.Save(c);
                ShowGoose(said == null ? "You can't afford coffee." : Food(AfterFood(said), "At the Golden Goose"));
            }),
            ("Talk to Hen", () =>
            {
                int knownBefore = c.Heard.Count;
                var said = Goose.Gossip(c);
                if (c.Heard.Count > knownBefore) Rules.AddEffort(c, 3, 5);
                var friends = People.Befriend(c, People.Hen);
                SaveStore.Save(c);
                ShowGoose($"{PlayVoice(said)} {friends}".Trim());
            }),
            ("Back to the street", Leave),
        };
        bool henTalks = People.Worth(c, People.Hen);
        if (!Rules.WantsCoffee(c)) items.RemoveAt(1);
        if (!Rules.WantsFood(c)) items.RemoveAt(0);
        AddGooseItems(items);
        if (c.HasPen && !Jumpers.HasDog(c))
            items.Insert(items.Count - 1, ($"Buy Hen's pup, {Chores.Money(News.Cost(c, Jumpers.PuppyCents))}", () => Act(Jumpers.BuyPuppy, ShowGoose, "puppy")));
        if (Workers.CanFeed(c)) items.Insert(items.Count - 1, PartnerMeal(true, ShowGoose));
        if (!henTalks) items.RemoveAll(i => i.Item1 == "Talk to Hen");
        items.Insert(items.Count - 1, ("Open the game menu", ShowPackMenu));
        // The place is said once, on the way in; later menus only say what just happened.
        var prompt = message.TrimEnd('.') == "At the Golden Goose" ? "" : message;
        Go(new MenuScreen(_speech, WithCash(prompt), items, Leave, instantLetters: false));
    }

    private void EatAtGoose()
    {
        var c = _character!;
        if (c.MoneyCents < News.Cost(c, Rules.GooseMealCents))
        {
            ShowGoose(PlayVoice(VoiceLines.HenBroke));
            return;
        }
        c.MoneyCents -= News.Cost(c, Rules.GooseMealCents);
        c.Hunger = Math.Max(0, c.Hunger - Rules.GooseMealRelief);
        c.HasScraps = true;
        c.Fatigue = Math.Max(0, c.Fatigue - Rules.MealFatigueRelief);
        _speech.LeadWith("coins", "eat");
        SaveStore.Save(c);
        ShowGoose(QuietFood ? "At the Golden Goose" : PlayVoice(AfterFood($"{VoiceLines.HenMeal} You eat a hearty hot meal and feel much better.")));
    }

    private void SellGold()
    {
        var c = _character!;
        Rules.EnsurePieces(c);
        var deal = NewDeal(Haggle.Ezra, selling: true, Rules.SellValueCents(c));
        ShowDeal(deal, $"At the assayer's office, Ezra Penny weighs your gold twice. You have {Rules.PokeContents(c)}, {Rules.SpokenGold(c.GoldGrains)} in all.",
            "your gold", true, CompleteGoldSale, () => Stay("You decide to keep your gold for now"));
    }

    private void CompleteGoldSale(int cents)
    {
        var c = _character!;
        var contents = Rules.PokeContents(c);
        var sold = c.GoldGrains;
        Rules.EmptyPoke(c);
        c.MoneyCents += cents;
        c.EarnedCents += cents;
        Rules.AddEffort(c, 3, 4); // haggling over the weight and price is practice at dealing with people
        var goal = Goals.Advance(c);
        _speech.LeadWith("coins");
        if (goal.Length > 0) _speech.AlsoLeadWith("goal-chime");
        SaveStore.Save(c);
        Stay($"Ezra Penny buys {contents}, {Rules.SpokenGold(sold)} in all, for {OpeningContent.SpokenMoney(cents)}. You now have {OpeningContent.SpokenMoney(c.MoneyCents)}. {goal}".Trim());
    }

    /// <summary>Saves the current character. Ctrl+S does the same from anywhere in the game.</summary>
    private void SaveCurrentGame()
    {
        if (_character == null)
        {
            _speech.Speak("There is no game to save yet.");
            return;
        }
        var problem = SaveStore.Save(_character);
        _speech.Speak(problem == null
            ? $"Game saved, {_character.Name}."
            : $"The game could not be saved. {problem}");
    }

    private void StartNewGame()
    {
        _creation = new CharacterCreationScreen(_speech, _settings, OnCharacterReady, ShowMainMenu);
        Go(_creation);
    }

    private void OnCharacterReady(Character character)
    {
        _creation = null;
        // The opening sequence comes next; for now return to the menu so the flow can be tested.
        _character = character;
        SaveStore.Save(character); // saved now, so closing during the opening never loses the character
        StartOpening(character);
    }

    /// <summary>Runs at start-up when the player has turned on automatic checking. It only tells them; installing stays their choice.</summary>
    private async Task QuietUpdateCheck()
    {
        try
        {
            await Task.Delay(4000);
            var update = await Updater.CheckAsync();
            if (update != null && !_inWorld && !_inOpening)
                _speech.Speak($"Version {Updater.Describe(update.Version)} is available. Choose Check for updates in the main menu to install it.");
        }
        catch (Exception) { /* offline or GitHub is busy: stay quiet */ }
    }

    private bool _updating;

    private async void CheckForUpdates()
    {
        if (_updating) { _speech.Speak("The update is already on its way."); return; }
        _updating = true;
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
            if (_character is { OpeningDone: true } playing) SaveStore.Save(playing);
            Updater.StartInstaller(installer);
            Close();
        }
        catch (Exception)
        {
            _speech.Speak("I couldn't reach GitHub to check for updates. Please try again later.");
        }
        finally { _updating = false; }
    }

    private void Go(IScreen screen)
    {
        _screen = screen;
        ShowPicture();
        _audio.WeatherSound = _inWorld && _character != null ? Weather.Sound(_character) : null;
        FocusForScreen();
        _screen.Enter();
    }

    /// <summary>Ctrl+R: shows what the screen is saying in a window, so it can be read with navigation keys.</summary>
    private void ShowReadWindow()
    {
        var text = (_screen as IReadableScreen)?.ReadableText;
        if (string.IsNullOrWhiteSpace(text)) text = _speech.LastSpoken;
        if (string.IsNullOrWhiteSpace(text))
        {
            _speech.Speak("There is nothing to read yet.");
            return;
        }
        _speech.Stop();
        using var window = new TextWindow("Read", text);
        ShowModal(window);
        _speech.Speak("Back to the game.");
    }

    /// <summary>Opens a window over the game. Anything running on the clock waits until it closes.</summary>
    private void ShowModal(Form form)
    {
        _dialogsOpen++;
        // The game stands still while a window is open: the clock, the ambient messages and every sound wait.
        bool pausedHere = !_paused;
        if (pausedHere) _audio.Pause();
        try { form.ShowDialog(this); }
        finally
        {
            _dialogsOpen--;
            if (pausedHere && !_paused) _audio.Resume();
        }
    }

    private void ShowHelpMenu()
    {
        _speech.Stop();
        _speech.Speak("Help. Up and Down choose a topic, Enter opens it in your web browser, Escape closes.");
        using var dialog = new HelpDialog();
        ShowModal(dialog);
        if (dialog.Chosen != null) OpenHelpPage(dialog.Chosen.Length == 0 ? null : dialog.Chosen);
        else _speech.Speak("Back to the game.");
    }

    /// <summary>F2 how to play, F3 read me, F4 what's new: the help page, at that heading.</summary>
    private void ShowHelpFile(int topic) => OpenHelpPage(HelpDialog.Topics[topic + 1].Anchor);

    private bool _helpOpen, _helpAway, _helpPausedHere;
    private System.Windows.Forms.Timer? _helpTimer;

    /// <summary>Opens the help page (with headings to move between) in the web browser. The game waits until you switch back to it.</summary>
    private void OpenHelpPage(string? anchor)
    {
        var page = Path.Combine(AppContext.BaseDirectory, "Help", "help.html");
        if (!File.Exists(page))
        {
            _speech.Speak("The help page could not be found.");
            return;
        }
        _speech.Stop();
        try
        {
            var address = new Uri(page).AbsoluteUri + (anchor == null ? "" : "#" + anchor);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(address) { UseShellExecute = true });
        }
        catch (Exception)
        {
            _speech.Speak("The help page could not be opened.");
            return;
        }
        if (_helpOpen) return;
        _helpOpen = true;
        _helpAway = false;
        _dialogsOpen++;
        _helpPausedHere = !_paused;
        if (_helpPausedHere) _audio.Pause();
        _speech.Speak("Help is open in your web browser. The game waits. Switch back to the game when you are done.");
        // If the browser never takes over, don't leave the game waiting for ever.
        _helpTimer?.Dispose();
        _helpTimer = new System.Windows.Forms.Timer { Interval = 20000 };
        _helpTimer.Tick += (_, _) =>
        {
            _helpTimer?.Stop();
            if (_helpOpen && !_helpAway) EndHelpPage();
        };
        _helpTimer.Start();
    }

    private void EndHelpPage()
    {
        if (!_helpOpen) return;
        _helpOpen = false;
        _helpTimer?.Stop();
        _dialogsOpen--;
        if (_helpPausedHere && !_paused) _audio.Resume();
        _speech.Speak("Back to the game.");
    }

    /// <summary>Ctrl+Q: saves and closes the game from anywhere, saying goodbye first.</summary>
    private async void QuitGame()
    {
        try
        {
            (_screen as WalkScreen)?.Halt();
            if (_character is { OpeningDone: true } playing) SaveStore.Save(playing);
            await _speech.SpeakAndWaitAsync(_character is { OpeningDone: true } ? "Your game is saved. Goodbye." : "Goodbye.");
        }
        catch (Exception)
        {
            // Quit anyway.
        }
        Close();
    }

    /// <summary>Closing the window (Alt+F4, or Quit) saves where she is.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_character is { OpeningDone: true } playing) SaveStore.Save(playing);
        base.OnFormClosing(e);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_helpOpen) _helpAway = true;
        // Leaving the window (Alt+Tab, a click elsewhere, a notification) pauses the game until she comes back.
        // The game's own windows, like help and the history, already hold the clock.
        else if ((_inWorld || _inOpening) && !_paused && _dialogsOpen == 0)
        {
            _autoPaused = _paused = true;
            _speech.Stop();
            _audio.Pause();
        }
    }

    private bool _autoPaused; // paused because she left the window, not by P

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (_helpOpen && _helpAway) EndHelpPage();
        if (_autoPaused)
        {
            _autoPaused = _paused = false;
            _audio.Resume();
            _speech.Speak("Back to the game.");
        }
    }

    /// <summary>Ctrl+H: everything the game has said this session, newest first.</summary>
    private void ShowHistory()
    {
        var items = _speech.History;
        if (items.Count == 0)
        {
            _speech.Speak("Nothing has happened yet.");
            return;
        }
        _speech.Stop();
        using var window = new HistoryWindow(items, text => _speech.Speak(text));
        _speech.Speak("History, newest first. Enter copies a message to the clipboard. Escape closes.");
        ShowModal(window);
        _speech.Speak("Back to the game.");
    }

    /// <summary>F5 sound effects, F6 background sounds, F7 music: switch each kind on or off.</summary>
    private void ToggleSound(Keys key)
    {
        string name;
        bool on;
        switch (key)
        {
            case Keys.F5:
                _settings.SoundsOn = !_settings.SoundsOn;
                (name, on) = ("Sound effects", _settings.SoundsOn);
                break;
            case Keys.F6:
                _settings.AmbienceOn = !_settings.AmbienceOn;
                (name, on) = ("Background sounds", _settings.AmbienceOn);
                break;
            default:
                _settings.MusicOn = !_settings.MusicOn;
                (name, on) = ("Music", _settings.MusicOn);
                break;
        }
        _settings.Save();
        _audio.ApplyToggles();
        if (on && key == Keys.F6 && _inWorld) _audio.RestoreBackground();
        _speech.Speak($"{name} {(on ? "on" : "off")}");
    }

    /// <summary>P: stops all sound and ignores every other key until P is pressed again, so she can step away.</summary>
    private void TogglePause()
    {
        _autoPaused = false;
        _paused = !_paused;
        if (_paused)
        {
            _speech.Stop();
            _audio.Pause();
            _speech.Speak("Paused. Press P to continue.");
        }
        else
        {
            _audio.Resume();
            _speech.Speak("Back to the game.");
        }
    }

    /// <summary>Page Up/Down: sound effects. Ctrl+Page Up/Down: music. Alt+Page Up/Down: background sounds.</summary>
    private void AdjustVolume(int delta, bool music, bool ambience)
    {
        static int Clamp(int v) => Math.Clamp(v, 0, 100);
        string label;
        int value;
        if (ambience)
        {
            _settings.AmbienceVolume = Clamp(_settings.AmbienceVolume + delta);
            (label, value) = ("Background sound volume", _settings.AmbienceVolume);
        }
        else if (music)
        {
            _settings.MusicVolume = Clamp(_settings.MusicVolume + delta);
            (label, value) = ("Music volume", _settings.MusicVolume);
        }
        else
        {
            _settings.EffectsVolume = Clamp(_settings.EffectsVolume + delta);
            (label, value) = ("Sound effects volume", _settings.EffectsVolume);
        }
        _audio.ApplyVolumes();
        _settings.Save();
        _speech.Speak($"{label}, {value} percent");
    }

    /// <summary>
    /// Ctrl+R has to be caught here: the read-only line that holds the current text treats it as "align right"
    /// and swallows it, so it never reaches OnKeyDown.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.R))
        {
            _keyUsed = true;
            ShowReadWindow();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        _keyUsed = true;
        if (e.KeyCode is Keys.F1 or Keys.F2 or Keys.F3 or Keys.F4 && !e.Control && !e.Alt && !e.Shift)
        {
            e.Handled = e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.F1) ShowHelpMenu();
            else ShowHelpFile(e.KeyCode - Keys.F2);
            return;
        }
        if (e.KeyCode == Keys.H && e.Control && !e.Shift && !e.Alt)
        {
            e.Handled = e.SuppressKeyPress = true;
            ShowHistory();
            return;
        }
        if (_paused)
        {
            e.Handled = e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.P && !e.Control && !e.Alt) TogglePause();
            return;
        }
        // While she types a name, letters are letters, not shortcuts.
        if (_screen is ITextEntry)
        {
            if (_screen.HandleKey(e.KeyCode, e.Modifiers) || e.KeyCode is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End)
                e.Handled = e.SuppressKeyPress = true;
            return;
        }
        // In a list, a letter that starts one of its items goes to that item. Shift with the letter is always the shortcut.
        bool listLetter = !e.Shift && _screen is ILetterList list && list.HasItemFor(e.KeyCode);
        if (e.KeyCode == Keys.P && !e.Control && !e.Alt && !(listLetter && _screen is MenuScreen { KeepsP: true }) && (_inWorld || _inOpening))
        {
            e.Handled = e.SuppressKeyPress = true;
            TogglePause();
            return;
        }
        if (e.KeyCode == Keys.W && !e.Control && !e.Alt && !listLetter && _inWorld && _character != null
            && _screen is WalkScreen or MenuScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            (_screen as WalkScreen)?.Halt();
            var back = _screen;
            Go(new WorkersScreen(_speech, _character, () => { _screen = back; FocusForScreen(); _speech.Speak("Back to the game."); }));
            return;
        }
        if (e.KeyCode == Keys.R && e.Shift && !e.Control && !e.Alt && _inWorld && !_inOpening && _creation == null
            && _character != null && _screen is not SleepScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            _speech.Speak(_character.MorningReportText.Length > 0
                ? _character.MorningReportText
                : "There is no morning report yet. You get one each morning after you sleep.");
            return;
        }
        if (e.KeyCode == Keys.OemQuestion && !e.Control && !e.Alt && _inWorld && !_inOpening && _creation == null
            && _character != null && _screen is not SleepScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            _speech.Speak(WhereAmI());
            return;
        }
        if (e.KeyCode == Keys.X && !e.Control && !e.Alt && !e.Shift && _inWorld && !_inOpening && _creation == null
            && _character != null && _screen is not SleepScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            _speech.Speak($"You are at {Street.Coordinate(_character.StreetX, _character.StreetY)}.");
            return;
        }
        if (e.KeyCode == Keys.A && !e.Control && !e.Alt && !e.Shift && _screen is WalkScreen && _character != null)
        {
            e.Handled = e.SuppressKeyPress = true;
            AutoWorkFromStreet();
            return;
        }
        if (e.KeyCode == Keys.Q && e.Control && !e.Alt && !e.Shift && _creation == null)
        {
            e.Handled = e.SuppressKeyPress = true;
            QuitGame();
            return;
        }
        if (e.KeyCode == Keys.T && !e.Control && !e.Alt && !e.Shift && _screen is WalkScreen && _character != null)
        {
            // On the creek bank, facing the water: a free test scoop, without wading in.
            e.Handled = e.SuppressKeyPress = true;
            var water = Street.Here(_character.StreetX, _character.StreetY, _character.Facing, _character);
            if (water is { Water.Length: > 0 }) TestFromBank(water);
            else _speech.Speak("Stand on the creek bank, facing the water, to test the gravel with a scoop.");
            return;
        }
        if (e.KeyCode == Keys.M && !e.Control && !e.Alt && !listLetter && _screen is WalkScreen && _character != null)
        {
            e.Handled = e.SuppressKeyPress = true;
            ShowMap();
            return;
        }
        if (e.KeyCode is Keys.F8 or Keys.F9 && !e.Control && !e.Alt && !e.Shift && _inWorld && _character != null
            && _screen is not (SleepScreen or SettingsScreen or LearnSoundsScreen))
        {
            e.Handled = e.SuppressKeyPress = true;
            OpenFromGame(e.KeyCode == Keys.F8);
            return;
        }
        if (e.KeyCode is Keys.F5 or Keys.F6 or Keys.F7)
        {
            e.Handled = e.SuppressKeyPress = true;
            ToggleSound(e.KeyCode);
            return;
        }
        if (e.KeyCode == Keys.I && !e.Alt && (e.Control ? !e.Shift : !listLetter) && _inWorld && _character != null && _screen is not SleepScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            if (e.Control) ShowInventory();
            else _speech.Speak(Rules.CarryingLine(_character));
            return;
        }
        if (e.KeyCode is >= Keys.D1 and <= Keys.D6 && e.Modifiers == Keys.None && _inWorld && _character != null
            && _screen is WalkScreen or MenuScreen && !_character.SleepPending)
        {
            e.Handled = e.SuppressKeyPress = true;
            QuickEquip(e.KeyCode - Keys.D1);
            return;
        }
        if (e.KeyCode == Keys.E && !e.Shift && !listLetter && !e.Control && !e.Alt && _inWorld && _character != null && _screen is not SleepScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            (_screen as WalkScreen)?.Halt();
            EatFromPack();
            return;
        }
        if (e.KeyCode == Keys.E && e.Shift && !e.Control && !e.Alt && _character != null && _screen is WalkScreen)
        {
            e.Handled = e.SuppressKeyPress = true;
            ShowEquipMenu();
            return;
        }
        if (!e.Control && !e.Alt && !listLetter && _inWorld && _character != null
            && (e.KeyCode is Keys.D or Keys.C or Keys.F or Keys.G or Keys.L or Keys.Y || (e.KeyCode == Keys.S && e.Shift)))
        {
            e.Handled = e.SuppressKeyPress = true;
            _speech.Speak(e.KeyCode switch
            {
                Keys.D => Rules.DateAndTime(_character),
                Keys.C => Rules.Cash(_character),
                Keys.G => e.Shift ? Goals.Finished(_character) : Goals.Current(_character),
                Keys.L => Rules.LevelText(_character),
                Keys.Y => Rules.StatsText(_character),
                Keys.S => Rules.SkillsText(_character),
                _ => $"You are facing {_character.Facing}.",
            });
            return;
        }
        if (e.KeyCode == Keys.H && !e.Control && !e.Alt && !listLetter && _inWorld && _character != null)
        {
            e.Handled = e.SuppressKeyPress = true;
            _speech.Speak(Rules.Condition(_character));
            return;
        }
        if ((e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown) && !e.Shift)
        {
            e.Handled = e.SuppressKeyPress = true;
            AdjustVolume(e.KeyCode == Keys.PageUp ? 10 : -10, e.Control, e.Alt);
            return;
        }
        if (e.KeyCode == Keys.S && e.Control && !e.Shift && !e.Alt && _creation == null)
        {
            SaveCurrentGame();
            e.Handled = e.SuppressKeyPress = true;
            return;
        }
        if (_screen.HandleKey(e.KeyCode, e.Modifiers))
        {
            e.Handled = true;
            e.SuppressKeyPress = _creation == null || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Back;
        }
        else if (_creation == null && e.KeyCode is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Enter or Keys.Space)
        {
            // The one-line box that holds the current text must not move its cursor, or a screen reader would start reading letters.
            e.Handled = e.SuppressKeyPress = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (_screen is ITextEntry entry)
        {
            entry.TypeCharacter(e.KeyChar);
            e.Handled = true;
        }
        else if (_creation != null)
        {
            _creation.TypeCharacter(e.KeyChar);
            e.Handled = true;
        }
        base.OnKeyPress(e);
    }
}
