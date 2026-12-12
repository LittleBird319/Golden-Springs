using GoldenSprings.Characters;
using GoldenSprings.Opening;
using GoldenSprings.Speech;

namespace GoldenSprings.Screens;

/// <summary>
/// The opening. Scenes are read in one go (R hears them again, Ctrl+R shows them in a window, Enter continues,
/// Escape skips), then the player chooses why they left home, arrives in town, and is offered a panning lesson.
/// </summary>
public sealed class OpeningScreen : IScreen, IReadableScreen, ILetterList
{
    private enum Phase { Intro, Reason, Arrival, Lesson, Finish }

    private readonly Announcer _announcer;
    private readonly Character _character;
    private readonly Action<Character> _onFinished;
    private Phase _phase;
    private string _blockText = "";
    private string? _blockSound;
    private int _reasonIndex;
    private bool _learned;

    public OpeningScreen(Announcer announcer, Character character, Action<Character> onFinished)
    {
        _announcer = announcer;
        _character = character;
        _onFinished = onFinished;
    }

    public string? ReadableText => _phase switch
    {
        Phase.Reason => ReasonList(),
        Phase.Lesson => OpeningContent.LessonPrompt,
        Phase.Finish => FinishText(),
        _ => _blockText,
    };

    public bool HasItemFor(Keys key) => _phase == Phase.Reason && ListNavigator.StartsAny(key, OpeningContent.Reasons.Select(r => r.Label));

    public void Enter()
    {
        _phase = Phase.Intro;
        _announcer.PlayMusic("opening-music");
        StartBlock(OpeningContent.Intro(), OpeningContent.IntroHelp);
    }

    public bool HandleKey(Keys key, Keys modifiers)
    {
        switch (_phase)
        {
            case Phase.Intro:
            case Phase.Arrival:
                return HandleBlock(key);
            case Phase.Reason:
                return HandleReason(key, modifiers);
            case Phase.Lesson:
                return HandleLesson(key);
            case Phase.Finish:
                if (key == Keys.Enter)
                {
                    _character.OpeningDone = true;
                    if (!_character.Skills.Contains("Panning")) _character.Skills.Add("Panning");
                    if (!_character.Items.Contains("Leather poke")) _character.Items.Add("Leather poke");
                    if (!_character.Items.Contains("Borrowed pan (Silas Gray)")) _character.Items.Add("Borrowed pan (Silas Gray)");
                    _announcer.StopMusic();
                    _onFinished(_character);
                    return true;
                }
                if (key == Keys.R) { _announcer.Speak(FinishText()); return true; }
                return false;
        }
        return false;
    }

    /// <summary>Joins a scene's lines into one block that is spoken in one go.</summary>
    private void StartBlock(List<OpeningContent.Line> lines, string help)
    {
        _blockText = string.Join(" ", lines.Select(l => l.Text)) + " " + help;
        _blockSound = lines.FirstOrDefault(l => l.Sound != null)?.Sound;
        SpeakBlock();
    }

    private void SpeakBlock()
    {
        if (_blockSound != null) _announcer.PlayAmbient(_blockSound);
        _announcer.Speak(_blockText);
    }

    private bool HandleBlock(Keys key)
    {
        switch (key)
        {
            case Keys.Enter:
            case Keys.Escape:
                EndOfBlock();
                return true;
            case Keys.R:
                SpeakBlock();
                return true;
        }
        return false;
    }

    private void EndOfBlock()
    {
        if (_phase == Phase.Intro)
        {
            _phase = Phase.Reason;
            _reasonIndex = 0;
            _announcer.Speak($"You are {_character.Name}, eighteen years old. Why did you leave home? " +
                             $"Use Up and Down, Home and End, or the first letter, then press Enter. {DescribeReason()}");
        }
        else
        {
            _phase = Phase.Lesson;
            _announcer.Speak(OpeningContent.LessonPrompt);
        }
    }

    private bool HandleReason(Keys key, Keys modifiers)
    {
        var reasons = OpeningContent.Reasons;
        var moved = ListNavigator.Move(key, modifiers, reasons.Select(r => r.Label).ToList(), _reasonIndex);
        if (moved != null)
        {
            _reasonIndex = moved.Value;
            _announcer.Speak(DescribeReason());
            return true;
        }
        if (key == Keys.Enter)
        {
            var reason = reasons[_reasonIndex];
            _character.LeftHomeBecause = reason.Id;
            _character.MoneyCents = reason.Cents;
            _character.HasChild = reason.WithChild;
            _phase = Phase.Arrival;
            StartBlock(OpeningContent.Arrival(_character, reason), OpeningContent.ArrivalHelp);
            return true;
        }
        return false;
    }

    private string DescribeReason() =>
        $"{OpeningContent.Reasons[_reasonIndex].Label}, {_reasonIndex + 1} of {OpeningContent.Reasons.Count}";

    private string ReasonList() =>
        "Why did you leave home?\n\n" +
        string.Join("\n", OpeningContent.Reasons.Select((r, i) => $"{i + 1}. {r.Label}"));

    private bool HandleLesson(Keys key)
    {
        if (key != Keys.Y && key != Keys.N && key != Keys.Escape) return false;
        _learned = key == Keys.Y;
        _phase = Phase.Finish;
        _announcer.Speak(FinishText());
        return true;
    }

    private string FinishText() =>
        $"{(_learned ? OpeningContent.LessonYes : OpeningContent.LessonNo)} {OpeningContent.Ending}";
}
