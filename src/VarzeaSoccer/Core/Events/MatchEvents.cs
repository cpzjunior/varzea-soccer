using System.Numerics;
using VarzeaSoccer.Core.Chaos;

namespace VarzeaSoccer.Core.Events;

/// <summary>The whistle blew and the ball is rolling.</summary>
/// <param name="Side">Team with the ball.</param>
public sealed record KickedOff(Side Side);

/// <summary>Somebody kicked the ball.</summary>
/// <param name="Player">Who.</param>
/// <param name="Power">Strength, from 0 (gentle pass) to 1.</param>
/// <param name="IsShot">True for shots, false for passes.</param>
public sealed record BallKicked(Footballer Player, float Power, bool IsShot);

/// <summary>Somebody met a high ball with the head. A <see cref="BallKicked"/> is published too.</summary>
/// <param name="Player">Who.</param>
public sealed record BallHeaded(Footballer Player);

/// <summary>The ball hit the fence, a post, a cow or something else that does not play.</summary>
/// <param name="Position">Where.</param>
/// <param name="Speed">Impact speed.</param>
public sealed record BallBounced(Vector2 Position, float Speed);

/// <summary>A shot went over the crossbar.</summary>
/// <param name="Side">Team that wasted it.</param>
public sealed record ShotOver(Side Side);

/// <summary>A goalkeeper held or pushed away a ball.</summary>
/// <param name="Keeper">Who.</param>
/// <param name="IsHeld">True if they kept it.</param>
public sealed record BallSaved(Footballer Keeper, bool IsHeld);

/// <summary>What knocked a player down.</summary>
public enum FallCause
{
    /// <summary>A slide tackle.</summary>
    Tackle,

    /// <summary>A shot in the face.</summary>
    Ball,

    /// <summary>A cow, moving or not.</summary>
    Cow,

    /// <summary>A thrown flip-flop.</summary>
    Slipper,

    /// <summary>A header at nothing but air.</summary>
    Air,

    /// <summary>Slipping on watermelon.</summary>
    Pulp,

    /// <summary>Tripping over the ice cream seller.</summary>
    Seller,

    /// <summary>Believing a cut with the whole body.</summary>
    Cut,

    /// <summary>One dribble too many: tripping over their own ball.</summary>
    OwnBall,

    /// <summary>Something hard thrown by a fan: a wooden flip-flop, a radio.</summary>
    Object,

    /// <summary>A live chicken between the feet.</summary>
    Hen,

    /// <summary>A puddle of something that used to be in a cup.</summary>
    Puddle,

    /// <summary>An ambulance, coming or going.</summary>
    Ambulance,

    /// <summary>Somebody walking home with the bread.</summary>
    Walker,

    /// <summary>A cat, or the dog behind it.</summary>
    Cat,

    /// <summary>Running into the water that the river left behind.</summary>
    Mud,
}

/// <summary>A player went flying.</summary>
/// <param name="Player">The victim.</param>
/// <param name="Cause">What hit them.</param>
public sealed record PlayerFell(Footballer Player, FallCause Cause);

/// <summary>The carrier cut to one side.</summary>
/// <param name="Player">Who.</param>
/// <param name="Fooled">How many rivals went the other way.</param>
public sealed record BallCut(Footballer Player, int Fooled);

/// <summary>Somebody let a pass go through on purpose.</summary>
/// <param name="Player">Who.</param>
/// <param name="Next">Who gets the ball instead, or null if nobody was there.</param>
public sealed record DummyPlayed(Footballer Player, Footballer? Next);

/// <summary>A slide tackle found nothing but dirt.</summary>
/// <param name="Player">Who.</param>
public sealed record TackleMissed(Footballer Player);

/// <summary>A goal.</summary>
/// <param name="Side">Team that gets the point.</param>
/// <param name="IsOwnGoal">True if the other team put it in.</param>
/// <param name="Ball">What crossed the line.</param>
public sealed record GoalScored(Side Side, bool IsOwnGoal, BallKind Ball);

/// <summary>The first half ended.</summary>
public sealed record HalfTimeReached;

/// <summary>Level after two halves: the next goal wins.</summary>
public sealed record GoldenGoalStarted;

/// <summary>The match ended.</summary>
/// <param name="Left">Goals of the left team.</param>
/// <param name="Right">Goals of the right team.</param>
/// <param name="IsGolden">True if a golden goal decided it.</param>
public sealed record MatchFinished(int Left, int Right, bool IsGolden = false);

/// <summary>Ball on one side of a cow, player on the other, and together again.</summary>
/// <param name="Player">The artist.</param>
/// <param name="Cow">The offended party.</param>
public sealed record CowDribbled(Footballer Player, Cow Cow);

/// <summary>A foot met the watermelon.</summary>
/// <param name="Player">Who kicked it, or null if it could not stand the heat.</param>
/// <param name="Position">Where it used to be.</param>
public sealed record WatermelonExploded(Footballer? Player, Vector2 Position);

/// <summary>A big gag is about to happen: there is time to run.</summary>
/// <param name="Gag">Which one.</param>
public sealed record GagWarned(GagKind Gag);

/// <summary>A fan threw something.</summary>
/// <param name="Kind">What.</param>
/// <param name="Landing">Where it will fall.</param>
public sealed record ThingThrown(FlyingKind Kind, Vector2 Landing);

/// <summary>Something thrown by a fan reached the ground, or somebody.</summary>
/// <param name="Kind">What.</param>
/// <param name="Position">Where.</param>
public sealed record ThingLanded(FlyingKind Kind, Vector2 Position);

/// <summary>The ambulance broke down.</summary>
/// <param name="Position">Where it will be in the way.</param>
public sealed record AmbulanceBroke(Vector2 Position);

/// <summary>A fan threw himself at the ball in front of the goal.</summary>
/// <param name="Side">His team.</param>
/// <param name="Position">Where.</param>
/// <param name="HasSaved">False if he only got dirty.</param>
public sealed record InvaderDived(Side Side, Vector2 Position, bool HasSaved);

/// <summary>The bees chose somebody.</summary>
/// <param name="Victim">Who.</param>
public sealed record BeesAttacked(Footballer Victim);

/// <summary>A ball hit the drone.</summary>
/// <param name="Position">Where.</param>
public sealed record DroneShotDown(Vector2 Position);

/// <summary>A gag started.</summary>
/// <param name="Gag">Which one.</param>
/// <param name="Position">Where to look.</param>
public sealed record GagStarted(GagKind Gag, Vector2 Position);
