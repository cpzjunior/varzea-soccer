using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using VarzeaSoccer.Input;
using VarzeaSoccer.Rendering;

namespace VarzeaSoccer.UI;

/// <summary>
/// A text of several lines that can be edited anywhere: the cursor moves with the arrows, Home,
/// End and the mouse. The lines break by themselves at the spaces.
/// </summary>
public sealed class TextBox
{
    private const float Scale = 0.9f;
    private const float Padding = 18f;

    private readonly StringBuilder _text = new();
    private readonly Func<char, bool> _isAllowed;
    private float _seconds;

    /// <summary>Creates a box.</summary>
    /// <param name="bounds">Where it is on the screen.</param>
    /// <param name="maxLength">Longest text.</param>
    /// <param name="isAllowed">Rejects characters the font cannot draw.</param>
    /// <param name="text">Starting text; the cursor goes to its end.</param>
    public TextBox(Rectangle bounds, int maxLength, Func<char, bool> isAllowed, string text)
    {
        Bounds = bounds;
        MaxLength = maxLength;
        _isAllowed = isAllowed;
        foreach (var character in text)
        {
            Insert(character);
        }
    }

    /// <summary>Where it is on the screen.</summary>
    public Rectangle Bounds { get; }

    /// <summary>Longest text.</summary>
    public int MaxLength { get; }

    /// <summary>Current text.</summary>
    public string Text => _text.ToString();

    /// <summary>The next letter goes before the one with this number.</summary>
    public int Cursor { get; private set; }

    /// <summary>Types a letter at the cursor.</summary>
    /// <param name="character">The letter; ignored if it cannot be drawn or does not fit.</param>
    public void Insert(char character)
    {
        if (_text.Length < MaxLength && _isAllowed(character))
        {
            _text.Insert(Cursor, character);
            Cursor++;
        }
    }

    /// <summary>Erases the letter before the cursor.</summary>
    public void Backspace()
    {
        if (Cursor > 0)
        {
            Cursor--;
            _text.Remove(Cursor, 1);
        }
    }

    /// <summary>Erases the letter after the cursor.</summary>
    public void Delete()
    {
        if (Cursor < _text.Length)
        {
            _text.Remove(Cursor, 1);
        }
    }

    /// <summary>Puts the cursor somewhere.</summary>
    /// <param name="position">Number of a letter; it is brought back to the text if it is out of it.</param>
    public void MoveTo(int position) => Cursor = Math.Clamp(position, 0, _text.Length);

    /// <summary>Goes up or down, to the same column of another line.</summary>
    /// <param name="direction">-1 for up, 1 for down.</param>
    /// <param name="lettersPerLine">Letters that fit in a line.</param>
    public void MoveLine(int direction, int lettersPerLine)
    {
        var lines = Wrap(Text, lettersPerLine);
        var line = LineOf(lines, Cursor);
        var target = line + direction;
        if (target < 0 || target >= lines.Count)
        {
            MoveTo(direction < 0 ? 0 : _text.Length);
            return;
        }

        MoveTo(Math.Min(lines[target].Start + Cursor - lines[line].Start, LastPosition(lines, target)));
    }

    /// <summary>
    /// Breaks a text at the spaces. The space stays at the end of its line, so every letter
    /// belongs to exactly one line and the cursor always knows where it is.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="lettersPerLine">Letters that fit in a line; the font of the menus is monospaced.</param>
    /// <returns>First letter and number of letters of each line; at least one line.</returns>
    public static IReadOnlyList<(int Start, int Length)> Wrap(string text, int lettersPerLine)
    {
        var lines = new List<(int Start, int Length)>();
        var start = 0;
        while (text.Length - start > lettersPerLine)
        {
            // A space may hang outside the line: nobody sees it.
            var space = text.LastIndexOf(' ', start + lettersPerLine, lettersPerLine + 1);
            var length = space > start ? space - start + 1 : lettersPerLine;
            lines.Add((start, length));
            start += length;
        }

        lines.Add((start, text.Length - start));
        return lines;
    }

    /// <summary>Reacts to the keyboard and the mouse.</summary>
    /// <param name="input">Current input snapshot.</param>
    /// <param name="renderer">Knows the size of the letters.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(InputState input, Renderer renderer, float deltaSeconds)
    {
        _seconds += deltaSeconds;
        var before = (Cursor, _text.Length);
        foreach (var character in input.TypedCharacters)
        {
            Insert(character);
        }

        var perLine = LettersPerLine(renderer);
        if (input.Repeats(Keys.Back))
        {
            Backspace();
        }
        else if (input.Repeats(Keys.Delete))
        {
            Delete();
        }
        else if (input.Repeats(Keys.Left))
        {
            MoveTo(Cursor - 1);
        }
        else if (input.Repeats(Keys.Right))
        {
            MoveTo(Cursor + 1);
        }
        else if (input.Repeats(Keys.Up))
        {
            MoveLine(-1, perLine);
        }
        else if (input.Repeats(Keys.Down))
        {
            MoveLine(1, perLine);
        }
        else if (input.Pressed(Keys.Home))
        {
            var lines = Wrap(Text, perLine);
            MoveTo(lines[LineOf(lines, Cursor)].Start);
        }
        else if (input.Pressed(Keys.End))
        {
            var lines = Wrap(Text, perLine);
            MoveTo(LastPosition(lines, LineOf(lines, Cursor)));
        }
        else if (input.LeftClicked && Bounds.Contains(input.MousePosition.ToPoint()))
        {
            var lines = Wrap(Text, perLine);
            var line = Math.Clamp((int)((input.MousePosition.Y - Bounds.Y - Padding) / LineHeight(renderer)), 0, lines.Count - 1);
            var column = (int)MathF.Round((input.MousePosition.X - Bounds.X - Padding) / LetterWidth(renderer));
            MoveTo(Math.Min(lines[line].Start + Math.Max(0, column), LastPosition(lines, line)));
        }

        if (before != (Cursor, _text.Length))
        {
            // Always visible while it moves.
            _seconds = 0f;
        }
    }

    /// <summary>Draws the box, the text and the cursor.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        renderer.FillRect(Bounds, renderer.Theme.Background);
        renderer.DrawRectOutline(Bounds, renderer.Theme.Accent);
        var text = Text;
        var lines = Wrap(text, LettersPerLine(renderer));
        for (var i = 0; i < lines.Count; i++)
        {
            var corner = new Vector2(Bounds.X + Padding, Bounds.Y + Padding + i * LineHeight(renderer));
            renderer.DrawText(renderer.UiFont, text.Substring(lines[i].Start, lines[i].Length), corner, renderer.Theme.Text, TextAlign.Left, Scale);
            if (_seconds % 1f < 0.55f && LineOf(lines, Cursor) == i)
            {
                renderer.FillRect(corner.X + (Cursor - lines[i].Start) * LetterWidth(renderer) - 1f, corner.Y, 3f, LineHeight(renderer) * 0.9f, renderer.Theme.Accent);
            }
        }
    }

    /// <summary>Line where the cursor is.</summary>
    private static int LineOf(IReadOnlyList<(int Start, int Length)> lines, int cursor)
    {
        var line = lines.Count - 1;
        while (cursor < lines[line].Start)
        {
            line--;
        }

        return line;
    }

    /// <summary>Last place of the cursor in a line: before its space, because after it is already the next one.</summary>
    private static int LastPosition(IReadOnlyList<(int Start, int Length)> lines, int line) =>
        lines[line].Start + lines[line].Length - (line < lines.Count - 1 ? 1 : 0);

    private static float LetterWidth(Renderer renderer) => renderer.MeasureWidth(renderer.UiFont, "0000000000", Scale) / 10f;

    private static float LineHeight(Renderer renderer) => renderer.UiFont.LineSpacing * Scale * 1.15f;

    private int LettersPerLine(Renderer renderer) => (int)((Bounds.Width - Padding * 2f) / LetterWidth(renderer));
}
