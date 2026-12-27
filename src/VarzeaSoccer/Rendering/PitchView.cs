using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using NVector2 = System.Numerics.Vector2;

namespace VarzeaSoccer.Rendering;

/// <summary>How the fans of one side feel right now.</summary>
/// <param name="Joy">From 0 (watching) to 1 (their team scored).</param>
/// <param name="Grief">From 0 to 1 (the others scored): hands on the head, and nobody moves.</param>
public readonly record struct Mood(float Joy, float Grief);

/// <summary>
/// Draws the ground and everything around it, and converts pitch units to the screen.
/// All the random details are chosen once, in the constructor: a random choice inside
/// <c>Draw</c> would change in every frame.
/// </summary>
public sealed class PitchView
{
    /// <summary>Screen X where the fans of one team end and the others begin.</summary>
    public const float CrowdBorder = 640f;

    private const float HouseWidth = 146f;
    private const float FenceWidth = 96f;
    private const float AreaCenterX = 640f;
    private const float AreaCenterY = 380f;

    private static readonly Color Dirt = new(178, 124, 76);
    private static readonly Color DirtDark = new(150, 98, 58);
    private static readonly Color DirtLight = new(200, 148, 98);
    private static readonly Color Chalk = new(240, 230, 210);

    private readonly Pitch _pitch;
    private readonly List<(Vector2 Position, float Width, float Height, Color Color)> _patches = new();
    private readonly List<(Vector2 Position, bool IsFlipped)> _tufts = new();
    private readonly List<(float X, int Look)> _houses = new();
    private readonly List<(float X, float Y, float Phase, int Skin)> _crowd = new();

    /// <summary>Prepares the details of a ground.</summary>
    /// <param name="pitch">The ground.</param>
    public PitchView(Pitch pitch)
    {
        _pitch = pitch;
        Origin = new Vector2(AreaCenterX - pitch.Width / 2f, AreaCenterY - pitch.Height / 2f);

        // Always the same seed: the ground is a place, and places do not change overnight.
        var random = new Random(1958);
        float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

        for (var i = 0; i < 70; i++)
        {
            var color = i % 3 == 0 ? DirtLight : DirtDark;
            _patches.Add((
                Origin + new Vector2(Range(0f, pitch.Width), Range(0f, pitch.Height)),
                Range(16f, 70f), Range(7f, 24f), color * Range(0.12f, 0.3f)));
        }

        for (var i = 0; i < 90; i++)
        {
            // Grass only survives where nobody plays: near the fences.
            var isTop = random.Next(2) == 0;
            var depth = MathF.Pow((float)random.NextDouble(), 2.4f) * 90f;
            _tufts.Add((
                Origin + new Vector2(Range(4f, pitch.Width - 4f), isTop ? depth + 6f : pitch.Height - depth),
                random.Next(2) == 0));
        }

        for (var i = 0; i * HouseWidth < 1290f; i++)
        {
            // Six different houses, in an order that never puts two equal ones together.
            _houses.Add((i * HouseWidth + 60f, i * 5 + i / 6));
        }

        for (var i = 0; i < 150; i++)
        {
            _crowd.Add((Range(20f, 1260f), i % 2 == 0 ? Origin.Y - 14f : Origin.Y + pitch.Height + 24f, Range(0f, 6f), random.Next(16)));
        }
    }

    /// <summary>Screen position of the top-left corner of the pitch.</summary>
    public Vector2 Origin { get; }

    /// <summary>Converts a point of the pitch to the screen.</summary>
    /// <param name="point">Position in pitch units.</param>
    public Vector2 ToScreen(NVector2 point) => new(Origin.X + point.X, Origin.Y + point.Y);

    /// <summary>Houses, ground, markings and goals.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="shake">Offset of the screen shake.</param>
    public void DrawGround(Renderer renderer, Vector2 shake)
    {
        renderer.FillVerticalGradient(new Rectangle(0, 0, 1280, 110), new Color(112, 178, 220), new Color(232, 214, 176));
        foreach (var (x, look) in _houses)
        {
            renderer.Sprites.Draw(renderer, "house", "stand", look, new Vector2(x, Origin.Y - 31f));
        }

        renderer.FillRect(0f, Origin.Y - 34f, 1280f, 720f, DirtDark);
        var origin = Origin + shake;
        renderer.FillRect(origin.X, origin.Y, _pitch.Width, _pitch.Height, Dirt);
        foreach (var (position, width, height, color) in _patches)
        {
            renderer.FillEllipse(position + shake, width, height, color);
        }

        foreach (var (position, isFlipped) in _tufts)
        {
            renderer.Sprites.Draw(renderer, "grass", "stand", 0, position + shake, isFlipped);
        }

        DrawMarkings(renderer, origin);

        // Two sticks, a crossbar and a fishing net: the same drawing, mirrored on the right.
        var goal = origin + new Vector2(0f, _pitch.Height / 2f);
        renderer.Sprites.Draw(renderer, "goal", "stand", 0, goal);
        renderer.Sprites.Draw(renderer, "goal", "stand", 0, goal + new Vector2(_pitch.Width, 0f), flip: true);
    }

    /// <summary>The fence and the people who should be working.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="shake">Offset of the screen shake.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="leftMood">Mood of the fans on the left.</param>
    /// <param name="rightMood">Mood of the fans on the right.</param>
    /// <param name="left">Color of the fans on the left.</param>
    /// <param name="right">Color of the fans on the right.</param>
    /// <param name="isFront">True for the ones at the bottom, drawn over the match.</param>
    public void DrawCrowd(Renderer renderer, Vector2 shake, float seconds, Mood leftMood, Mood rightMood, Color left, Color right, bool isFront)
    {
        var bottom = Origin.Y + _pitch.Height;
        foreach (var (x, y, phase, skin) in _crowd)
        {
            if (y > bottom != isFront)
            {
                continue;
            }

            var isLeft = x < CrowdBorder;
            var mood = isLeft ? leftMood : rightMood;
            var hop = mood.Joy > 0.02f
                ? MathF.Abs(MathF.Sin(seconds * 9f + phase)) * 16f * mood.Joy
                : MathF.Max(0f, MathF.Sin(seconds * 0.9f + phase)) * 1.5f * (1f - mood.Grief);
            var position = new Vector2(x, y - hop) + shake;
            FigureArt.DrawFan(renderer, position + new Vector2(0f, 20f), mood, isLeft ? left : right, skin, seconds + phase);
        }

        DrawFence(renderer, (isFront ? bottom + 2f : Origin.Y - 2f) + shake.Y);
    }

    /// <summary>
    /// The big banner that the fans open over their heads after a goal. It needs two hundred people
    /// and rarely has them.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="isLeft">Which half of the stands.</param>
    /// <param name="text">What it says.</param>
    /// <param name="cloth">Color of the cloth.</param>
    /// <param name="ink">Color of the letters.</param>
    /// <param name="amount">From 0 (folded) to 1 (open).</param>
    /// <param name="seconds">Clock of the wind.</param>
    public void DrawFanBanner(Renderer renderer, bool isLeft, string text, Color cloth, Color ink, float amount, float seconds)
    {
        const float fullWidth = 560f;
        const float height = 54f;
        var center = new Vector2(isLeft ? CrowdBorder / 2f : CrowdBorder * 1.5f, Origin.Y + _pitch.Height + 45f);
        var width = fullWidth * amount;
        FigureArt.FillWaving(renderer, center.X - width / 2f, center.Y - height / 2f, width, height, cloth, seconds);
        if (amount > 0.95f)
        {
            var scale = MathF.Min(1.35f, (fullWidth - 40f) / MathF.Max(1f, renderer.MeasureWidth(renderer.UiFont, text)));
            renderer.DrawTextCentered(renderer.UiFont, text, center, ink, scale);
        }
    }

    /// <summary>Chalk lines that somebody drew without a ruler.</summary>
    private void DrawMarkings(Renderer renderer, Vector2 origin)
    {
        var line = Chalk * 0.62f;
        var middle = origin.X + _pitch.Width / 2f;
        for (var y = 0f; y < _pitch.Height; y += 20f)
        {
            // A sine makes the line wobble; the gaps are where the chalk ran out.
            if ((int)(y / 20f) % 7 != 3)
            {
                renderer.FillRect(middle + MathF.Sin(y * 0.03f) * 3f - 2f, origin.Y + y, 4f, 21f, line);
            }
        }

        const int segments = 40;
        for (var i = 0; i < segments; i++)
        {
            var from = MathF.Tau * i / segments;
            var to = MathF.Tau * (i + 1) / segments;
            var center = new Vector2(middle, origin.Y + _pitch.Height / 2f);
            renderer.DrawLine(
                center + new Vector2(MathF.Cos(from) * 72f, MathF.Sin(from) * 70f),
                center + new Vector2(MathF.Cos(to) * 72f, MathF.Sin(to) * 70f), line, 4f);
        }

        var boxTop = origin.Y + _pitch.Height / 2f - 140f;
        foreach (var x in new[] { origin.X, origin.X + _pitch.Width - 120f })
        {
            var isLeft = x < middle;
            renderer.FillRect(x, boxTop, 120f, 4f, line);
            renderer.FillRect(x, boxTop + 280f, 120f, 4f, line);
            renderer.FillRect(isLeft ? x + 118f : x, boxTop, 4f, 282f, line);
        }
    }

    /// <summary>Chain-link fence, one piece after the other.</summary>
    private static void DrawFence(Renderer renderer, float y)
    {
        for (var x = -FenceWidth / 2f; x < 1280f; x += FenceWidth)
        {
            renderer.Sprites.Draw(renderer, "fence", "stand", 0, new Vector2(x, y));
        }
    }
}
