using System;
using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>
/// Size and feel of a ground. Every rule reads the pitch instead of constants, so a tiny
/// playpen or a huge abandoned stadium is a new entry here and not new code.
/// The origin is the top-left corner; X grows to the right and Y down, like the screen.
/// </summary>
/// <param name="Width">Distance between the two goal lines.</param>
/// <param name="Height">Distance between the two side fences.</param>
/// <param name="GoalWidth">Width of the goal mouths.</param>
/// <param name="Bounce">Speed kept when the ball hits the fence, from 0 to 1.</param>
/// <param name="Drag">How fast a rolling ball stops: it loses this fraction of its speed per second.</param>
/// <param name="Cows">Cows that live on the ground.</param>
public sealed record Pitch(float Width, float Height, float GoalWidth, float Bounce, float Drag, int Cows)
{
    /// <summary>Height of the crossbar: a ball above it hits the fence behind the goal.</summary>
    public const float CrossbarHeight = 60f;

    /// <summary>Packed dirt, the ground of the prototype. One cow lives there.</summary>
    public static Pitch Dirt { get; } = new(1100f, 520f, 176f, 0.78f, 0.85f, 1);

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
