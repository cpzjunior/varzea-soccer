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

    /// <summary>True when it only came because of a cat.</summary>
    internal bool IsAfterCat { get; init; }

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

/// <summary>What an ambulance is doing.</summary>
public enum AmbulanceState
{
    /// <summary>Rushing in, siren on.</summary>
    Arriving,

    /// <summary>Out of order, in the worst place.</summary>
    Broken,

    /// <summary>The engine changed its mind.</summary>
    Leaving,
}

/// <summary>An ambulance that needs help.</summary>
public sealed class Ambulance
{
    /// <summary>The body is a line this long to each side of the center...</summary>
    public const float HalfLength = 32f;

    /// <summary>...and this thick: long and thin, unlike a cow.</summary>
    public const float Radius = 20f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>What it is doing.</summary>
    public AmbulanceState State { get; internal set; }

    /// <summary>Seconds in the current state.</summary>
    public float StateSeconds { get; internal set; }

    /// <summary>True if it points to the left.</summary>
    public bool LooksLeft { get; internal init; }

    /// <summary>Where it points: -1 for left, 1 for right.</summary>
    public float Heading => LooksLeft ? -1f : 1f;

    /// <summary>The rear end of the body axis, where people push.</summary>
    public Vector2 Rear => Position - new Vector2(Heading * HalfLength, 0f);

    /// <summary>How far people pushed it since it broke down.</summary>
    internal float Pushed { get; set; }

    /// <summary>Which fence it leaves through: -1 for the top one, 1 for the bottom one.</summary>
    public float ExitSide => Position.Y < MiddleY ? -1f : 1f;

    /// <summary>Half the height of the pitch.</summary>
    internal float MiddleY { get; init; }

    /// <summary>Where it breaks down.</summary>
    internal Vector2 Target { get; init; }

    /// <summary>When the engine starts again by itself.</summary>
    internal float RepairSeconds { get; init; }

    /// <summary>Closest point of the body axis to another point.</summary>
    /// <param name="point">Any point.</param>
    public Vector2 AxisPointNear(Vector2 point) =>
        new(System.Math.Clamp(point.X, Position.X - HalfLength, Position.X + HalfLength), Position.Y);
}

/// <summary>A cat in a hurry.</summary>
public sealed class Cat
{
    /// <summary>It meows from behind the fence this long before it appears.</summary>
    public const float WarningSeconds = 0.9f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane, once it starts running.</summary>
    public Vector2 Velocity { get; internal init; }

    /// <summary>Seconds since the meow.</summary>
    public float Age { get; internal set; }

    /// <summary>True if it already played with the ball.</summary>
    internal bool HasTouchedBall { get; set; }
}

/// <summary>Somebody going home with the bread, by the shortest way.</summary>
public sealed class Walker
{
    /// <summary>Body radius.</summary>
    public const float Radius = 13f;

    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal init; }
}

/// <summary>A drone with a banner.</summary>
public sealed class Drone
{
    /// <summary>Height of the flight: only a high ball reaches it.</summary>
    public const float Altitude = 84f;

    /// <summary>Point of the ground under it.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Height above the ground.</summary>
    public float Height { get; internal set; } = Altitude;

    /// <summary>Fans who sent it.</summary>
    public required Side From { get; init; }

    /// <summary>True after a ball hit it.</summary>
    public bool IsBroken { get; internal set; }

    /// <summary>Upward speed while it falls.</summary>
    internal float Climb { get; set; }

    /// <summary>Seconds on the ground.</summary>
    internal float WreckSeconds { get; set; }
}

/// <summary>What the bees are doing.</summary>
public enum SwarmState
{
    /// <summary>Still at home, and home is falling.</summary>
    Falling,

    /// <summary>Behind somebody.</summary>
    Chasing,

    /// <summary>Tired of this neighborhood.</summary>
    Leaving,
}

/// <summary>A beehive, and then its owners.</summary>
public sealed class Swarm
{
    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Height above the ground.</summary>
    public float Height { get; internal set; }

    /// <summary>Where the hive falls, and stays.</summary>
    public required Vector2 Hive { get; init; }

    /// <summary>What they are doing.</summary>
    public SwarmState State { get; internal set; }

    /// <summary>Who runs in front of them, or null.</summary>
    public Footballer? Victim { get; internal set; }

    /// <summary>People already chased.</summary>
    internal int VictimCount { get; set; }

    /// <summary>Seconds in the current state.</summary>
    internal float StateSeconds { get; set; }
}

/// <summary>What the fan on the pitch is doing.</summary>
public enum InvaderState
{
    /// <summary>Running to the post.</summary>
    Arriving,

    /// <summary>In the air, between the ball and history.</summary>
    Diving,

    /// <summary>On the ground, reviewing his life.</summary>
    Down,

    /// <summary>Running home, before somebody asks for his name.</summary>
    Fleeing,
}

/// <summary>A fan who could not watch his team concede.</summary>
public sealed class Invader
{
    /// <summary>Center on the ground plane.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity on the ground plane.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>His team.</summary>
    public required Side Side { get; init; }

    /// <summary>What he is doing.</summary>
    public InvaderState State { get; internal set; }

    /// <summary>Seconds in the current state.</summary>
    public float StateSeconds { get; internal set; }

    /// <summary>Decided when he jumps the fence: some people have the courage but not the talent.</summary>
    internal bool IsGifted { get; init; }
}

/// <summary>A green dot looking for a face.</summary>
public sealed class Laser
{
    /// <summary>Seconds the dot wanders before it finds its target.</summary>
    public const float SearchSeconds = 0.9f;

    /// <summary>The goalkeeper it annoys, or null when it missed.</summary>
    public Footballer? Keeper { get; internal init; }

    /// <summary>The cow it found instead, or null.</summary>
    public Cow? Cow { get; internal init; }

    /// <summary>Fans behind it.</summary>
    public required Side From { get; init; }

    /// <summary>Seconds since it was turned on.</summary>
    public float Age { get; internal set; }
}

/// <summary>What a <see cref="FlyingThing"/> is.</summary>
public enum FlyingKind
{
    /// <summary>A boot that left its foot.</summary>
    Boot,

    /// <summary>A flip-flop with a target.</summary>
    Slipper,

    /// <summary>A wooden flip-flop. Knocks people down, and on wood.</summary>
    Clog,

    /// <summary>A bag of popcorn: whoever is near stops to eat.</summary>
    Popcorn,

    /// <summary>A pig's head: scares people, and then it is just there, in the way.</summary>
    PigHead,

    /// <summary>Toilet paper: wraps somebody, who gets slow.</summary>
    PaperRoll,

    /// <summary>A pocket radio: knocks somebody down and goes on with the broadcast.</summary>
    Radio,

    /// <summary>A live hen: runs around, and people trip over it.</summary>
    Hen,

    /// <summary>Dentures that got too excited: they bite an ankle.</summary>
    Dentures,

    /// <summary>A cup of something. It leaves a puddle, and nobody asks of what.</summary>
    Cup,
}

/// <summary>Something thrown over the pitch: it flies in an arc and then lies on the ground.</summary>
public sealed class FlyingThing
{
    /// <summary>Radius of what is solid enough to stop a ball.</summary>
    public const float SolidRadius = 15f;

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

    /// <summary>Seconds until a hen changes its mind.</summary>
    internal float MoodSeconds { get; set; }

    /// <summary>True when it has nothing else to do here.</summary>
    internal bool IsSpent { get; set; }

    /// <summary>Where it will land: its shadow warns the target.</summary>
    public Vector2 Landing { get; internal init; }

    /// <summary>True once it is on the ground.</summary>
    public bool HasLanded { get; internal set; }
}
