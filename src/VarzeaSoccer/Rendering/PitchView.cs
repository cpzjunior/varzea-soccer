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

/// <summary>Colors and details of a ground. The rules never look at them.</summary>
/// <param name="Base">Color of the ground.</param>
/// <param name="Dark">Darker patches, and everything outside the lines.</param>
/// <param name="Light">Lighter patches.</param>
/// <param name="Line">Color of the markings, with their opacity.</param>
/// <param name="Tufts">How many tufts of grass survive.</param>
/// <param name="GrassReach">How far from the fences they grow, in units.</param>
public sealed record GroundLook(Color Base, Color Dark, Color Light, Color Line, int Tufts, float GrassReach)
{
    private static readonly Color Chalk = new(240, 230, 210);

    /// <summary>The look of a ground.</summary>
    /// <param name="id">Which ground.</param>
    public static GroundLook Of(PitchId id) => id switch
    {
        PitchId.Pasture => new(new(112, 150, 70), new(84, 122, 54), new(142, 176, 88), Chalk * 0.45f, 420, 260f),
        PitchId.Cage => new(new(196, 146, 92), new(158, 110, 66), new(216, 170, 116), Chalk * 0.7f, 24, 40f),
        PitchId.Flood => new(new(140, 100, 66), new(112, 78, 50), new(160, 120, 82), Chalk * 0.4f, 150, 130f),
        PitchId.Concrete => new(new(146, 150, 152), new(118, 122, 126), new(166, 170, 172), new Color(250, 214, 90) * 0.85f, 14, 14f),
        PitchId.Ruin => new(new(150, 132, 92), new(118, 108, 82), new(172, 154, 110), Chalk * 0.35f, 320, 270f),
        _ => new(new(178, 124, 76), new(150, 98, 58), new(200, 148, 98), Chalk * 0.62f, 90, 90f),
    };
}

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

    /// <summary>Room between a small ground and the walls beside it: the goals need it.</summary>
    private const float WallMargin = 62f;

    private readonly Pitch _pitch;
    private readonly GroundLook _look;
    private readonly List<(Vector2 Position, float Width, float Height, Color Color)> _patches = new();
    private readonly List<(Vector2 Position, bool IsFlipped)> _tufts = new();
    private readonly List<(float X, int Look)> _houses = new();
    private readonly List<(float X, float Y, float Phase, int Skin)> _crowd = new();

    /// <summary>Prepares the details of a ground.</summary>
    /// <param name="pitch">The ground.</param>
    public PitchView(Pitch pitch)
    {
        _pitch = pitch;
        _look = GroundLook.Of(pitch.Id);
        Origin = new Vector2(AreaCenterX - pitch.Width / 2f, AreaCenterY - pitch.Height / 2f);

        // Always the same seed: the ground is a place, and places do not change overnight.
        var random = new Random(1958);
        float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

        for (var i = 0; i < 70; i++)
        {
            var color = i % 3 == 0 ? _look.Light : _look.Dark;
            _patches.Add((
                Origin + new Vector2(Range(0f, pitch.Width), Range(0f, pitch.Height)),
                Range(16f, 70f), Range(7f, 24f), color * Range(0.12f, 0.3f)));
        }

        for (var i = 0; i < _look.Tufts; i++)
        {
            // Grass only survives where nobody plays: near the fences.
            var isTop = random.Next(2) == 0;
            var depth = MathF.Pow((float)random.NextDouble(), _look.GrassReach > 100f ? 1f : 2.4f) * _look.GrassReach;
            var place = new NVector2(Range(4f, pitch.Width - 4f), isTop ? depth + 6f : pitch.Height - depth);
            var isFlipped = random.Next(2) == 0;
            if (!pitch.IsWet(place))
            {
                _tufts.Add((ToScreen(place), isFlipped));
            }
        }

        for (var i = 0; i * HouseWidth < 1290f; i++)
        {
            // Six different houses, in an order that never puts two equal ones together.
            _houses.Add((i * HouseWidth + 60f, i * 5 + i / 6));
        }

        // A small ground is between two houses, so there is only room for the fans above and below.
        // And an abandoned stadium is abandoned.
        var fans = HasWalls ? 100 : pitch.Id == PitchId.Ruin ? 34 : 150;
        var crowdLeft = HasWalls ? Origin.X - WallMargin + 14f : 20f;
        for (var i = 0; i < fans; i++)
        {
            _crowd.Add((Range(crowdLeft, 1280f - crowdLeft), i % 2 == 0 ? Origin.Y - 14f : Origin.Y + pitch.Height + 24f, Range(0f, 6f), random.Next(16)));
        }
    }

    /// <summary>True for the grounds much narrower than the screen.</summary>
    private bool HasWalls => _pitch.Width < 900f;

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
        renderer.FillVerticalGradient(new Rectangle(0, 0, 1280, (int)Origin.Y - 10), new Color(112, 178, 220), new Color(232, 214, 176));
        if (_pitch.Id == PitchId.Ruin)
        {
            DrawEmptyStands(renderer);
        }
        else
        {
            foreach (var (x, look) in _houses)
            {
                renderer.Sprites.Draw(renderer, "house", "stand", look, new Vector2(x, Origin.Y - 31f));
            }
        }

        renderer.FillRect(0f, Origin.Y - 34f, 1280f, 720f, _look.Dark);
        var origin = Origin + shake;
        renderer.FillRect(origin.X, origin.Y, _pitch.Width, _pitch.Height, _look.Base);
        foreach (var (position, width, height, color) in _patches)
        {
            renderer.FillEllipse(position + shake, width, height, color);
        }

        if (_pitch.Id == PitchId.Concrete)
        {
            DrawJoints(renderer, origin);
        }

        DrawMarkings(renderer, origin);
        foreach (var puddle in _pitch.Puddles)
        {
            DrawPuddle(renderer, ToScreen(puddle.Center) + shake, puddle);
        }

        foreach (var (position, isFlipped) in _tufts)
        {
            renderer.Sprites.Draw(renderer, "grass", "stand", 0, position + shake, isFlipped);
        }

        if (HasWalls)
        {
            DrawWall(renderer, 0f, Origin.X - WallMargin);
            DrawWall(renderer, Origin.X + _pitch.Width + WallMargin, 1280f);
        }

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
        var line = _look.Line;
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

    /// <summary>Brown water with the sky on it.</summary>
    private static void DrawPuddle(Renderer renderer, Vector2 center, Puddle puddle)
    {
        renderer.FillEllipse(center, puddle.RadiusX + 7f, puddle.RadiusY + 5f, new Color(92, 62, 40) * 0.7f);
        renderer.FillEllipse(center, puddle.RadiusX, puddle.RadiusY, new Color(96, 118, 128));
        renderer.FillEllipse(center + new Vector2(-puddle.RadiusX * 0.12f, -puddle.RadiusY * 0.16f), puddle.RadiusX * 0.72f, puddle.RadiusY * 0.62f, new Color(128, 156, 168));
        renderer.FillEllipse(center + new Vector2(-puddle.RadiusX * 0.34f, -puddle.RadiusY * 0.36f), puddle.RadiusX * 0.24f, puddle.RadiusY * 0.14f, new Color(214, 230, 234) * 0.8f);
    }

    /// <summary>The slabs of a concrete court.</summary>
    private void DrawJoints(Renderer renderer, Vector2 origin)
    {
        const float slab = 130f;
        var color = Color.Black * 0.12f;
        for (var x = slab; x < _pitch.Width; x += slab)
        {
            renderer.FillRect(origin.X + x, origin.Y, 2f, _pitch.Height, color);
        }

        for (var y = slab; y < _pitch.Height; y += slab)
        {
            renderer.FillRect(origin.X, origin.Y + y, _pitch.Width, 2f, color);
        }
    }

    /// <summary>The side of a house without paint, brick by brick.</summary>
    private void DrawWall(Renderer renderer, float left, float right)
    {
        const float height = 18f;
        const float width = 44f;
        var top = Origin.Y - 34f;
        renderer.FillRect(left, top, right - left, 720f - top, new Color(122, 66, 48));
        for (var row = 0; top + row * height < 720f; row++)
        {
            for (var x = left - (row % 2 == 0 ? 0f : width / 2f); x < right; x += width)
            {
                var from = MathF.Max(left, x + 2f);
                var to = MathF.Min(right, x + width);
                if (to > from)
                {
                    // Bricks from three different leftover piles.
                    var tone = ((int)(x / width) * 7 + row * 5) % 3 * 0.05f;
                    renderer.FillRect(from, top + row * height + 2f, to - from, height - 2f, Color.Lerp(new Color(186, 102, 72), Color.Black, tone));
                }
            }
        }

        renderer.FillRect(left, top, right - left, 6f, new Color(92, 48, 36));
    }

    /// <summary>Concrete steps for forty thousand people. Two of them came, and one is a pigeon.</summary>
    private void DrawEmptyStands(Renderer renderer)
    {
        const int steps = 6;
        const float rise = 12f;
        var bottom = Origin.Y - 34f;
        for (var i = 0; i < steps; i++)
        {
            var y = bottom - (i + 1) * rise;
            renderer.FillRect(0f, y, 1280f, rise, Color.Lerp(new Color(150, 148, 142), new Color(104, 102, 100), i / (float)steps));
            renderer.FillRect(0f, y, 1280f, 3f, new Color(182, 180, 172));
        }

        for (var x = 90f; x < 1280f; x += 220f)
        {
            // Stairs, and what grows in the cracks beside them.
            renderer.FillRect(x, bottom - steps * rise, 26f, steps * rise, new Color(84, 82, 80));
            renderer.Sprites.Draw(renderer, "grass", "stand", 0, new Vector2(x + 58f, bottom - 2f * rise));
            renderer.Sprites.Draw(renderer, "grass", "stand", 0, new Vector2(x + 140f, bottom - 4f * rise), flip: true);
        }
    }

    /// <summary>Chain-link fence, one piece after the other.</summary>
    private void DrawFence(Renderer renderer, float y)
    {
        // Between two walls, it starts and ends at them.
        var margin = HasWalls ? Origin.X - WallMargin + FenceWidth / 2f : -FenceWidth / 2f;
        for (var x = margin; x < 1280f - MathF.Max(0f, margin - 1f); x += FenceWidth)
        {
            renderer.Sprites.Draw(renderer, "fence", "stand", 0, new Vector2(x, y));
        }
    }
}
