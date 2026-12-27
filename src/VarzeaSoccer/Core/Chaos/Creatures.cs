using System.Numerics;

namespace VarzeaSoccer.Core.Chaos;

/// <summary>A cow. It has the right of way.</summary>
public sealed class Cow
{
    /// <summary>Body radius.</summary>
    public const float Radius = 30f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>True for a cow of the herd that runs across the pitch.</summary>
    public bool IsRunning { get; internal init; }

    /// <summary>True if it looks to the left.</summary>
    public bool LooksLeft { get; internal set; }

    /// <summary>Seconds left staring in disbelief at whoever dribbled it.</summary>
    public float OffendedSeconds { get; internal set; }

    /// <summary>Seconds until a grazing cow changes its mind about where to be.</summary>
    internal float MoodSeconds { get; set; }
}

/// <summary>A stray dog that wants the ball.</summary>
public sealed class Dog
{
    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>True while it carries the ball.</summary>
    public bool HasBall { get; internal set; }

    /// <summary>True once it got bored and is going home.</summary>
    public bool IsLeaving { get; internal set; }

    /// <summary>Seconds since it arrived.</summary>
    public float Age { get; internal set; }

    /// <summary>Seconds it has been carrying the ball.</summary>
    internal float CarrySeconds { get; set; }
}

/// <summary>The ice cream seller. Business is business.</summary>
public sealed class IceCreamSeller
{
    /// <summary>Radius of the seller and the cart.</summary>
    public const float Radius = 20f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }
}

/// <summary>What a <see cref="FlyingThing"/> is.</summary>
public enum FlyingKind
{
    /// <summary>A boot that left its foot.</summary>
    Boot,

    /// <summary>A flip-flop with a target.</summary>
    Slipper,
}

/// <summary>Something thrown over the pitch: it flies in an arc and then lies on the ground.</summary>
public sealed class FlyingThing
{
    /// <summary>What it is.</summary>
    public required FlyingKind Kind { get; init; }

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Height above the ground.</summary>
    public float Height { get; internal set; }

    /// <summary>Upward speed.</summary>
    public float Climb { get; internal set; }

    /// <summary>Seconds since it was thrown.</summary>
    public float Age { get; internal set; }

    /// <summary>Where it will land: its shadow warns the target.</summary>
    public Vector2 Landing { get; internal init; }

    /// <summary>True once it is on the ground.</summary>
    public bool HasLanded { get; internal set; }
}
