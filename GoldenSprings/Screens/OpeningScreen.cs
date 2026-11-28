using GoldenSprings.Characters;
using GoldenSprings.Opening;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>
/// The opening: scene lines (Enter continues, R repeats, Escape skips the scene), the player's choice of
/// why they left home, the arrival in town, and the offer to learn panning.
/// </summary>
public sealed class OpeningScreen : IScreen
{
    private enum Phase { Intro, Reason, Arrival, Lesson, Finish }

    private readonly Announcer _announcer;
    private readonly Character _character;
    private readonly Action<Character> _onFinished;
    private Phase _phase;
    private List<OpeningContent.Line> _lines = new();
    private int _lineIndex;
    private int _reasonIndex;

    public OpeningScreen(Announcer announcer, Character character, Action<Character> onFinished)
    {
        _announcer = announcer;
        _character = character;
        _onFinished = onFinished;
    }

    public void Enter()
    {
        _phase = Phase.Intro;
        StartLines(OpeningContent.Intro());
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        switch (_phase)
        {
            case Phase.Intro:
            case Phase.Arrival:
                return HandleLines(key);
            case Phase.Reason:
                return HandleReason(key);
            case Phase.Lesson:
                return HandleLesson(key);
            case Phase.Finish:
                if (key == Keys.Enter)
                {
                    _character.OpeningDone = true;
                    if (!_character.Skills.Contains("Panning")) _character.Skills.Add("Panning");
                    if (!_character.Items.Contains("Borrowed pan (Silas Gray)")) _character.Items.Add("Borrowed pan (Silas Gray)");
                    _onFinished(_character);
                    return true;
                }
                if (key == Keys.R) { _announcer.Speak(FinishText()); return true; }
                return false;
        }
        return false;
    }

    private void StartLines(List<OpeningContent.Line> lines)
    {
        _lines = lines;
        _lineIndex = 0;
        SpeakLine();
    }

    private void SpeakLine()
    {
        var line = _lines[_lineIndex];
        if (line.Sound != null) _announcer.SoundThenSpeak(line.Sound, line.Text);
        else _announcer.Speak(line.Text);
    }

    private bool HandleLines(Keys key)
    {
        switch (key)
        {
            case Keys.Enter:
                if (_lineIndex + 1 < _lines.Count) { _lineIndex++; SpeakLine(); }
                else EndOfLines();
                return true;
            case Keys.R:
                SpeakLine();
                return true;
            case Keys.Escape:
                EndOfLines();
                return true;
        }
        return false;
    }

    private void EndOfLines()
    {
        if (_phase == Phase.Intro)
        {
            _phase = Phase.Reason;
            _reasonIndex = 0;
            _announcer.Speak($"You are {_character.Name}, eighteen years old. Why did you leave home? " +
                             $"Use Up and Down, then Enter. {DescribeReason()}");
        }
        else
        {
            _phase = Phase.Lesson;
            _announcer.Speak(OpeningContent.LessonPrompt);
        }
    }

    private bool HandleReason(Keys key)
    {
        var reasons = OpeningContent.Reasons;
        switch (key)
        {
            case Keys.Down:
                _reasonIndex = (_reasonIndex + 1) % reasons.Count;
                _announcer.Speak(DescribeReason());
                return true;
            case Keys.Up:
                _reasonIndex = (_reasonIndex - 1 + reasons.Count) % reasons.Count;
                _announcer.Speak(DescribeReason());
                return true;
            case Keys.Enter:
                var reason = reasons[_reasonIndex];
                _character.LeftHomeBecause = reason.Id;
                _character.MoneyCents = reason.Cents;
                _character.HasChild = reason.WithChild;
                _phase = Phase.Arrival;
                StartLines(OpeningContent.Arrival(_character, reason));
                return true;
        }
        return false;
    }

    private string DescribeReason() =>
        $"{OpeningContent.Reasons[_reasonIndex].Label}, {_reasonIndex + 1} of {OpeningContent.Reasons.Count}";

    private bool HandleLesson(Keys key)
    {
        if (key != Keys.Y && key != Keys.N && key != Keys.Escape) return false;
        _phase = Phase.Finish;
        _announcer.Speak($"{(key == Keys.Y ? OpeningContent.LessonYes : OpeningContent.LessonNo)} {OpeningContent.Ending}");
        _lastLesson = key == Keys.Y;
        return true;
    }

    private bool _lastLesson;

    private string FinishText() =>
        $"{(_lastLesson ? OpeningContent.LessonYes : OpeningContent.LessonNo)} {OpeningContent.Ending}";
}
