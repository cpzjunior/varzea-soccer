using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Rendering;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// A page of the story. The text appears letter by letter, like on a typewriter; any key shows
/// it all, and a second one goes on.
/// </summary>
public sealed class ChapterScene : Scene
{
    private const float LettersPerSecond = 55f;
    private const float TextScale = 0.85f;

    private readonly string _number;
    private readonly string _title;
    private readonly string _story;
    private readonly IScene _next;
    private float _seconds;

    /// <summary>Creates the page.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="chapter">Middle of the keys, with the country: <c>chapter.BR.Mundial.title</c> and <c>.text</c>.</param>
    /// <param name="number">Number of the chapter, 0 for the end, or null for a page that is not part of a career.</param>
    /// <param name="team">Name of the player's team.</param>
    /// <param name="next">Screen that comes after it.</param>
    public ChapterScene(GameServices services, string chapter, int? number, string team, IScene next)
        : base(services)
    {
        _number = number is { } value ? value == 0 ? Text.Get("chapter.end") : Text.Format("chapter.number", value) : GameInfo.Title;
        _title = Text.Get($"chapter.{chapter}.title");
        _story = Text.Format($"chapter.{chapter}.text", team);
        _next = next;
    }

    /// <summary>What the first word of the title means: not even every Brazilian knows.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="next">Screen that comes after it.</param>
    public static ChapterScene AboutVarzea(GameServices services, IScene next) => new(services, "Varzea", null, string.Empty, next);

    private int VisibleLetters => (int)(_seconds * LettersPerSecond);

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _seconds += deltaSeconds;
        if (!Input.Confirm && !Input.LeftClicked && !Input.Back)
        {
            return;
        }

        if (VisibleLetters < _story.Length)
        {
            _seconds = (_story.Length + 1) / LettersPerSecond;
        }
        else
        {
            Services.Scenes.Switch(_next);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.45f);
        renderer.DrawText(renderer.UiFont, _number, new Vector2(640f, 120f), renderer.Theme.Accent, TextAlign.Center);
        renderer.DrawText(renderer.TitleFont, _title, new Vector2(640f, 165f), renderer.Theme.Text, TextAlign.Center, 0.8f);

        // Wrapped before being cut, so a word never jumps to the next line while it is typed.
        var budget = VisibleLetters;
        var y = 290f;
        foreach (var line in Renderer.WrapLines(renderer.UiFont, _story, 900f, TextScale))
        {
            var left = 640f - renderer.MeasureWidth(renderer.UiFont, line, TextScale) / 2f;
            renderer.DrawText(renderer.UiFont, line[..Math.Clamp(budget, 0, line.Length)], new Vector2(left, y), renderer.Theme.Text, TextAlign.Left, TextScale);
            budget -= line.Length + 1;
            y += renderer.UiFont.LineSpacing * TextScale;
        }

        if (VisibleLetters >= _story.Length)
        {
            ScreenDrawing.DrawFooter(renderer, Services.Hint("chapter.continue"), 620f);
        }
    }
}
