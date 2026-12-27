using System;
using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>What the body of a player is doing.</summary>
public enum BodyState
{
    /// <summary>On their feet: obeys commands.</summary>
    Standing,

    /// <summary>In the middle of a slide tackle.</summary>
    Sliding,

    /// <summary>Flying and rolling after a hit.</summary>
    Tumbling,

    /// <summary>Face down, thinking about life.</summary>
    Down,
}

/// <summary>One player of a team.</summary>
public sealed class Footballer
{
    /// <summary>Body radius.</summary>
    public const float Radius = 14f;

    /// <summary>Creates a player.</summary>
    /// <param name="side">Their team.</param>
    /// <param name="index">Position in the team; 0 is the goalkeeper.</param>
    public Footballer(Side side, int index)
    {
        Side = side;
        Index = index;
        Facing = new Vector2(side.Attack(), 0f);
    }

    /// <summary>Their team.</summary>
    public Side Side { get; }

    /// <summary>Position in the team; 0 is the goalkeeper.</summary>
    public int Index { get; }

    /// <summary>True for the goalkeeper.</summary>
    public bool IsKeeper => Index == 0;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Unit vector they are looking at.</summary>
    public Vector2 Facing { get; internal set; }

    /// <summary>Height of the feet: above zero while they fly.</summary>
    public float Height { get; internal set; }

    /// <summary>Body state.</summary>
    public BodyState State { get; internal set; }

    /// <summary>Seconds left in the current <see cref="State"/> (unused while standing).</summary>
    public float StateSeconds { get; internal set; }

    /// <summary>Charge of the shot, from 0 to 1.</summary>
    public float Charge { get; internal set; }

    /// <summary>Seconds left limping, because a boot flew off.</summary>
    public float BootlessSeconds { get; internal set; }

    /// <summary>Seconds left looking at the phone instead of the game.</summary>
    public float PhoneSeconds { get; internal set; }

    /// <summary>Seconds left of the speed boost of a cow dribble.</summary>
    public float BoostSeconds { get; internal set; }

    /// <summary>Seconds left of the jump of a header.</summary>
    public float JumpSeconds { get; internal set; }

    /// <summary>True if they can obey commands and play the ball.</summary>
    public bool CanPlay => State == BodyState.Standing;

    /// <summary>Upward speed while flying.</summary>
    internal float Climb { get; set; }

    /// <summary>Cannot touch the ball again until this ends, or a kick would come straight back.</summary>
    internal float KickCooldown { get; set; }

    /// <summary>Cannot be knocked down again until this ends.</summary>
    internal float Immunity { get; set; }

    /// <summary>
    /// Seconds left to meet a high ball after pressing the header. It makes the timing forgiving:
    /// pressing a little early still works.
    /// </summary>
    internal float HeaderSeconds { get; set; }

    /// <summary>Where the header should go, or null to aim with the stick.</summary>
    internal Vector2? HeaderAim { get; set; }

    /// <summary>True while they press the carrier.</summary>
    internal bool IsMarking { get; set; }

    /// <summary>True if the current slide already hit somebody or the ball.</summary>
    internal bool SlideWorked { get; set; }

    /// <summary>Value of <see cref="PlayerCommand.ShootHeld"/> in the previous step.</summary>
    internal bool ShootWasHeld { get; set; }

    /// <summary>Back on their feet at a position, forgetting everything.</summary>
    internal void Reset(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        Facing = new Vector2(Side.Attack(), 0f);
        Height = 0f;
        Climb = 0f;
        State = BodyState.Standing;
        StateSeconds = 0f;
        Charge = 0f;
        KickCooldown = 0f;
        Immunity = 0f;
        ShootWasHeld = false;
        HeaderSeconds = 0f;
        JumpSeconds = 0f;
        IsMarking = false;
    }

    /// <summary>Counts the timers down.</summary>
    internal void Tick(float deltaSeconds)
    {
        StateSeconds = MathF.Max(0f, StateSeconds - deltaSeconds);
        BootlessSeconds = MathF.Max(0f, BootlessSeconds - deltaSeconds);
        PhoneSeconds = MathF.Max(0f, PhoneSeconds - deltaSeconds);
        BoostSeconds = MathF.Max(0f, BoostSeconds - deltaSeconds);
        JumpSeconds = MathF.Max(0f, JumpSeconds - deltaSeconds);
        KickCooldown = MathF.Max(0f, KickCooldown - deltaSeconds);
        Immunity = MathF.Max(0f, Immunity - deltaSeconds);
    }
}
