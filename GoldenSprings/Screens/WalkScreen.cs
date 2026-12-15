using GoldenSprings.Characters;
using GoldenSprings.Speech;
using GoldenSprings.World;

namespace GoldenSprings.Screens;

/// <summary>
/// Walking Main Street. Up and Down step, Ctrl with them starts and stops auto walk, Shift with Left or Right side steps,
/// Ctrl with Left or Right turns, Space says what is around, Enter goes in, Escape opens the game menu.
/// </summary>
public sealed class WalkScreen : IScreen, IReadableScreen
{
    private readonly Announcer _speech;
    private readonly Character _c;
    private readonly string _message;
    private readonly bool _hints;
    private readonly Func<WalkScreen, bool> _frozen;
    private readonly Action<Street.Spot> _onEnter;
    private readonly Action _onRest;
    private readonly Action _onDrink;
    private readonly Action _onBack;
    private Street.Spot? _goal;
    private readonly System.Windows.Forms.Timer _auto = new() { Interval = WalkMs };
    private int _autoDirection; // 1 forward, -1 backward, 0 standing
    private const int WalkMs = 550, RunMs = 250;
    private bool _otherFoot;
    private string _lastText = "";
    private bool _arriving;

    /// <summary>When set, reaching the place she was walking to does this instead of waiting for Enter.</summary>
    public Action<Street.Spot>? OnArrived { get; init; }

    /// <summary>Asked each step: whether to say her position along the street.</summary>
    public Func<bool>? Coordinates { get; init; }

    private bool CoordsOn => Coordinates?.Invoke() == true;
    private string Coord() => Street.Coordinate(_c.StreetX, _c.StreetY);

    /// <summary>"Where am I?": the street or the creek bank, her position, which way she faces and what lines up with her.</summary>
    public string WhereText()
    {
        var where = _c.StreetY < Street.South || _c.StreetY > Street.North ? "on the creek bank" : "on Main Street";
        var lined = Street.Lined(_c.StreetX, _c.StreetY, _c.Facing, _c);
        return $"You are {where}, at {Coord()}, facing {_c.Facing}. {lined}".Trim();
    }

    public WalkScreen(Announcer speech, Character character, string message, bool hints,
        Func<WalkScreen, bool> frozen, Action<Street.Spot> onEnter,
        Action onRest, Action onDrink, Action onBack, Street.Spot? goal = null)
    {
        _speech = speech;
        _c = character;
        _message = message;
        _hints = hints;
        _frozen = frozen;
        _onEnter = onEnter;
        _onRest = onRest;
        _onDrink = onDrink;
        _onBack = onBack;
        _goal = goal;
        _auto.Tick += (_, _) =>
        {
            // Pause and open windows hold her still; going anywhere else ends the walk.
            if (_frozen(this)) return;
            try
            {
                if (_goal != null) TowardGoal();
                else Step(_autoDirection);
            }
            catch (Exception)
            {
                // Never let a hiccup leave her walking on her own with no way to stop.
                StopAuto();
            }
        };
    }

    public string? ReadableText => _lastText.Length > 0 ? _lastText : null;

    public void Enter()
    {
        Background();
        _arriving = true;
        var help = _hints
            ? " Up and Down step. Control plus Left or Right turns. Shift plus Left or Right side steps. Control plus Up or Down starts and stops auto walk. Shift plus Up or Down starts and stops running. Space says what is around you. Enter goes in. R rests. K kneels to drink at the creek. Along the creek bank, the bend is to the north and the gravel bar to the south. M opens the map, and Enter on a place walks you there. Shift plus E changes the tool in your hands. E eats from your pack. Escape opens the game menu."
            : "";
        var lined = Street.Lined(_c.StreetX, _c.StreetY, _c.Facing, _c);
        if (_goal != null)
        {
            _autoDirection = 1;
            _auto.Start();
            Say($"{_message}. Walking to {Street.NameFor(_c, _goal)}.");
            return;
        }
        var where = _c.StreetY < Street.South || _c.StreetY > Street.North ? "on the creek bank" : "on Main Street";
        Say($"{_message}. You are {where}, facing {_c.Facing}. {lined}{help}");
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        bool ctrl = (modifiers & Keys.Control) != 0, shift = (modifiers & Keys.Shift) != 0;
        // Her first step cuts short the news she arrived with, so it doesn't turn up mid-street.
        if (_arriving && (key is Keys.Up or Keys.Down || (shift && key is Keys.Left or Keys.Right)))
        {
            _arriving = false;
            _speech.Stop();
        }
        switch (key)
        {
            case Keys.R when !ctrl && _autoDirection == 0:
                if (_c.Fatigue > 0) _onRest();
                else Say("You are not tired.");
                return true;
            case Keys.K when !ctrl && _autoDirection == 0:
                if (_c.StreetX <= 8) { StopAuto(); _onDrink(); }
                else Say("Walk to the creek, at the west end, to drink.");
                return true;
            case Keys.Up or Keys.Down when _goal != null:
                if (ctrl) { StopAuto(); Say("You stop."); }
                else if (shift) _auto.Interval = _auto.Interval == RunMs ? WalkMs : RunMs;
                return true;
            case Keys.Up or Keys.Down:
                int direction = key == Keys.Up ? 1 : -1;
                if (ctrl || shift)
                {
                    // Control walks and Shift runs. The same keys again stop her; the other pair changes pace.
                    int pace = shift ? RunMs : WalkMs;
                    if (_autoDirection == direction && _auto.Interval == pace) StopAuto();
                    else
                    {
                        TurnFromDoor(direction);
                        _autoDirection = direction;
                        _auto.Interval = pace;
                        _auto.Start();
                        Step(direction);
                    }
                }
                else if (_autoDirection == 0) Step(direction);
                return true;
            case Keys.Left or Keys.Right:
                int quarter = key == Keys.Right ? 1 : -1;
                if (ctrl)
                {
                    _c.Facing = Street.Turn(_c.Facing, quarter);
                    var name = char.ToUpperInvariant(_c.Facing[0]) + _c.Facing[1..];
                    Say($"{name}. {Street.Lined(_c.StreetX, _c.StreetY, _c.Facing, _c)}".Trim());
                }
                else if (shift && _autoDirection == 0) Move(Street.Turn(_c.Facing, quarter));
                return true;
            case Keys.Space:
                Say(Street.Around(_c.StreetX, _c.StreetY, _c));
                return true;
            case Keys.Enter when _autoDirection == 0:
                var spot = Street.Here(_c.StreetX, _c.StreetY, _c.Facing, _c);
                if (spot == null) Say("There is nothing to open here. Face a door and walk up to it.");
                else _onEnter(spot);
                return true;
            case Keys.Escape:
                // While she is walking on her own, Escape only stops her. Press it again for the game menu.
                if (_autoDirection != 0 || _goal != null) { StopAuto(); Say("You stop."); return true; }
                StopAuto();
                _onBack();
                return true;
        }
        return false;
    }

    /// <summary>
    /// Stepping out of a door she is still facing the door, so walking forward would only bump it. Starting a walk there
    /// turns her along the street first.
    /// </summary>
    private void TurnFromDoor(int direction)
    {
        if (direction <= 0 || _c.Facing is not ("north" or "south") || _c.StreetX == Street.West) return;
        var (dx, dy) = Street.Delta(_c.Facing);
        if (Street.Inside(_c.StreetX + dx, _c.StreetY + dy, _c)) return;
        _c.Facing = _c.StreetX < Street.East ? "east" : "west";
        Say($"You turn to face {_c.Facing}.");
    }

    /// <summary>Stops auto walk when the game takes her somewhere else.</summary>
    public void Halt() => StopAuto();

    private void StopAuto()
    {
        _auto.Stop();
        _auto.Interval = WalkMs;
        _autoDirection = 0;
        _goal = null;
    }

    /// <summary>A walk chosen from the map: along the street, then across to the door.</summary>
    private void TowardGoal()
    {
        var goal = _goal!;
        bool bank = goal.Water.Length > 0, door = goal.Facing is "north" or "south" || bank;
        // Off the street, up or down the bank, she comes back to the street before heading into town.
        if ((_c.StreetY < Street.South || _c.StreetY > Street.North) && !(bank && _c.StreetX == goal.X))
            _c.Facing = _c.StreetY > 0 ? "south" : "north";
        else if (_c.StreetX != goal.X) _c.Facing = goal.X > _c.StreetX ? "east" : "west";
        else if (door && _c.StreetY != goal.Y) _c.Facing = goal.Y > _c.StreetY ? "north" : "south";
        else
        {
            _c.Facing = goal.Facing;
            StopAuto();
            if (OnArrived != null) { OnArrived(goal); return; }
            Arrive(goal);
            return;
        }
        var (dx, dy) = Street.Delta(_c.Facing);
        _c.StreetX += dx;
        _c.StreetY += dy;
        Footstep();
    }

    private void Footstep()
    {
        var snow = Weather.Today(_c) == Weather.Kind.Snow ? "snow-" : "";
        _speech.PlayEffect("step-" + snow + (_otherFoot ? "2" : "1"));
        _otherFoot = !_otherFoot;
        Background();
    }

    private void Arrive(Street.Spot spot)
    {
        var found = "";
        if (!_c.Knows(spot.PlaceId))
        {
            _c.KnownPlaces.Add(spot.PlaceId);
            found = "You have found a new place. ";
        }
        Say($"{found}You are at {Street.NameFor(_c, spot)}{(CoordsOn ? $", position {Coord()}" : "")}. Press Enter.");
    }

    private void Step(int direction) => Move(direction > 0 ? _c.Facing : Street.Turn(_c.Facing, 2));

    private void Move(string way)
    {
        var (dx, dy) = Street.Delta(way);
        int x = _c.StreetX + dx, y = _c.StreetY + dy;
        if (!Street.Inside(x, y, _c))
        {
            StopAuto();
            var at = Street.Here(_c.StreetX, _c.StreetY, way, _c);
            bool offStreet = _c.StreetY < Street.South || _c.StreetY > Street.North;
            Say(at != null ? $"You are at {Street.NameFor(_c, at)}."
                : offStreet && way == "east" ? "The brush is too thick here. Follow the bank back to the shallows to reach town."
                : "You can't go any farther that way.");
            return;
        }
        _c.StreetX = x;
        _c.StreetY = y;
        Footstep();

        // Say only what is new: a door she has reached, or one that now lines up with her.
        var spot = Street.Here(x, y, _c.Facing, _c);
        if (spot != null)
        {
            StopAuto();
            Arrive(spot);
            return;
        }
        var lined = Street.Lined(x, y, _c.Facing, _c);
        // With coordinates on, every step says its number. Walking on her own it says only every fifth, so it isn't a blur.
        bool say = CoordsOn && (_autoDirection == 0 || x % 5 == 0);
        if (lined.Length > 0 || say) Say(say ? $"{lined} {Coord()}".Trim() : lined);
    }

    /// <summary>Places can be heard as she gets near, so she can find them by ear, and fade as she walks away.</summary>
    private void Background()
    {
        var near = Street.Audible(_c.StreetX, _c.StreetY);
        _speech.PlayNear(near.Sound, near.Nearness, near.Creek);
    }

    private void Say(string text)
    {
        _lastText = text;
        _speech.Speak(text);
    }
}
