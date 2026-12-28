using System;
using System.Collections.Generic;
using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>Names of the grounds. The texts are <c>pitch.X</c> and <c>pitch.X.about</c>.</summary>
public enum PitchId
{
    /// <summary>Packed dirt.</summary>
    Dirt,

    /// <summary>Tall grass, borrowed from the cows.</summary>
    Pasture,

    /// <summary>A tiny fenced ground between two houses.</summary>
    Cage,

    /// <summary>The bank of the river, one week after the rain. The word várzea, literally.</summary>
    Flood,

    /// <summary>The concrete court of a school.</summary>
    Concrete,

    /// <summary>A stadium that somebody opened and nobody finished.</summary>
    Ruin,
}

/// <summary>Standing water: an ellipse that stops the ball and trips whoever runs into it.</summary>
/// <param name="Center">Middle, in pitch units.</param>
/// <param name="RadiusX">Half of its width.</param>
/// <param name="RadiusY">Half of its height.</param>
public sealed record Puddle(Vector2 Center, float RadiusX, float RadiusY)
{
    /// <summary>True if a point is in the water.</summary>
    /// <param name="point">Position in pitch units.</param>
    public bool Contains(Vector2 point)
    {
        var x = (point.X - Center.X) / RadiusX;
        var y = (point.Y - Center.Y) / RadiusY;
        return x * x + y * y < 1f;
    }
}

/// <summary>
/// Size and feel of a ground. Every rule reads the pitch instead of constants, so a tiny
/// playpen or a huge abandoned stadium is a new entry here and not new code.
/// The origin is the top-left corner; X grows to the right and Y down, like the screen.
/// </summary>
/// <param name="Width">Distance between the two goal lines.</param>
/// <param name="Height">Distance between the two side fences.</param>
/// <param name="GoalWidth">Width of the goal mouths. The drawing of the goal is 176 wide, so change both.</param>
/// <param name="Bounce">Speed kept when the ball hits the fence, from 0 to 1.</param>
/// <param name="Drag">How fast a rolling ball stops: it loses this fraction of its speed per second.</param>
/// <param name="Cows">Cows that live on the ground.</param>
public sealed record Pitch(float Width, float Height, float GoalWidth, float Bounce, float Drag, int Cows)
{
    /// <summary>Height of the crossbar: a ball above it hits the fence behind the goal.</summary>
    public const float CrossbarHeight = 60f;

    /// <summary>The ground every number of the game was tuned on. One cow lives there.</summary>
    public static Pitch Dirt { get; } = new(1100f, 520f, 176f, 0.78f, 0.85f, 1);

    /// <summary>Every ground, in menu order.</summary>
    public static IReadOnlyList<Pitch> All { get; } = new[]
    {
        Dirt,
        new Pitch(1100f, 520f, 176f, 0.6f, 1.5f, 3) { Id = PitchId.Pasture },
        new Pitch(780f, 400f, 176f, 0.96f, 0.7f, 0) { Id = PitchId.Cage },
        new Pitch(1100f, 520f, 176f, 0.7f, 0.95f, 1)
        {
            Id = PitchId.Flood,

            // Never on the center spot nor in the mouths of the goals: a match has to be able to start.
            Puddles = new Puddle[]
            {
                new(new(290f, 130f), 88f, 34f),
                new(new(415f, 385f), 104f, 38f),
                new(new(560f, 105f), 60f, 24f),
                new(new(700f, 180f), 98f, 36f),
                new(new(835f, 400f), 84f, 32f),
            },
        },
        new Pitch(1040f, 490f, 176f, 0.92f, 0.5f, 0) { Id = PitchId.Concrete },
        new Pitch(1210f, 540f, 176f, 0.55f, 1.05f, 1) { Id = PitchId.Ruin },
    };

    /// <summary>Which ground it is.</summary>
    public PitchId Id { get; init; }

    /// <summary>Standing water, if any.</summary>
    public IReadOnlyList<Puddle> Puddles { get; init; } = Array.Empty<Puddle>();

    /// <summary>Finds a ground.</summary>
    /// <param name="id">Its name.</param>
    public static Pitch Of(PitchId id) => All[(int)id];

    /// <summary>True if a point is in the water.</summary>
    /// <param name="point">Position in pitch units.</param>
    public bool IsWet(Vector2 point)
    {
        foreach (var puddle in Puddles)
        {
            if (puddle.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Middle of the pitch.</summary>
    public Vector2 Center => new(Width / 2f, Height / 2f);

    /// <summary>Center of the goal that a team defends.</summary>
    /// <param name="side">The defending team.</param>
    public Vector2 GoalOf(Side side) => new(side == Side.Left ? 0f : Width, Height / 2f);

    /// <summary>True if a height on the goal line is between the posts.</summary>
    /// <param name="y">Y coordinate.</param>
    /// <param name="margin">Room to leave to each post (the radius of the ball).</param>
    public bool IsInMouth(float y, float margin = 0f) => MathF.Abs(y - Height / 2f) < GoalWidth / 2f - margin;

    /// <summary>Moves a point inside the fences.</summary>
    /// <param name="point">Any point.</param>
    /// <param name="margin">Distance to keep from the fences.</param>
    public Vector2 Clamp(Vector2 point, float margin) => new(
        Math.Clamp(point.X, margin, Width - margin),
        Math.Clamp(point.Y, margin, Height - margin));
}
