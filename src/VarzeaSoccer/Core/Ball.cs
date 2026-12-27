using System;
using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>What the teams are kicking at the moment.</summary>
public enum BallKind
{
    /// <summary>A real ball, more or less round.</summary>
    Football,

    /// <summary>What somebody brings after the neighbor pops the ball. It survives until the first kick.</summary>
    Watermelon,

    /// <summary>A sock full of socks: hardly bounces, and rolls the way it wants.</summary>
    Sock,
}

/// <summary>The ball. It moves on the ground plane and has a separate height, so it can fly.</summary>
public sealed class Ball
{
    /// <summary>Radius on the ground plane.</summary>
    public const float Radius = 8f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane, in units per second.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Height above the ground.</summary>
    public float Height { get; internal set; }

    /// <summary>Upward speed.</summary>
    public float Climb { get; internal set; }

    /// <summary>What it is.</summary>
    public BallKind Kind { get; internal set; }

    /// <summary>Current speed on the ground plane.</summary>
    public float Speed => Velocity.Length();

    /// <summary>Team that kicked it last, or null after a kickoff.</summary>
    public Side? LastTouch { get; internal set; }

    /// <summary>Player who kicked it last, used to name the scorer.</summary>
    internal Footballer? LastKicker { get; set; }

    /// <summary>True from a cross until the ball lands or somebody touches it.</summary>
    public bool IsLofted { get; internal set; }

    /// <summary>
    /// Where a ball in the air touches the ground. With height h and upward speed v, the flight
    /// lasts (v + sqrt(v² + 2gh)) / g seconds, and nothing slows the ball down meanwhile.
    /// </summary>
    public Vector2 Landing => Position + Velocity * ((Climb + MathF.Sqrt(Climb * Climb + 2f * Match.Gravity * Height)) / Match.Gravity);

    /// <summary>True while a shot flies: teammates let it pass.</summary>
    internal bool IsShot { get; set; }
}
