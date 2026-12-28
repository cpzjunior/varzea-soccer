using System;

namespace VarzeaSoccer.Core.Ai;

/// <summary>How well the computer plays. The limits of the body are the same for everybody.</summary>
/// <param name="ThinkSeconds">Time between decisions: a slow mind follows an old ball.</param>
/// <param name="AimError">Largest error of a shot, in units, at the goal line.</param>
/// <param name="PassChance">Chance of seeing a free teammate when under pressure.</param>
/// <param name="TackleChance">Slides attempted per second next to the carrier.</param>
/// <param name="HeaderChance">Chance of heading a high ball instead of waiting for it.</param>
/// <param name="Chasers">Players who go after the ball together.</param>
/// <param name="CoverDistance">How close to the ball the next player waits, between it and the goal.</param>
/// <param name="Pace">Fraction of the top speed used without the ball.</param>
/// <param name="KeeperPace">Fraction of the top speed of the goalkeeper.</param>
/// <param name="KeeperError">Largest mistake of the goalkeeper about where a shot will pass, in units.</param>
/// <param name="CutChance">Cuts attempted per second with a rival at hand.</param>
/// <param name="DodgeChance">Chance of seeing a slide coming and cutting out of its way.</param>
public sealed record CpuProfile(
    float ThinkSeconds,
    float AimError,
    float PassChance,
    float TackleChance,
    float HeaderChance,
    int Chasers,
    float CoverDistance,
    float Pace,
    float KeeperPace,
    float KeeperError,
    float CutChance,
    float DodgeChance)
{
    /// <summary>Came for the barbecue.</summary>
    public static CpuProfile Rookie { get; } = new(0.38f, 117f, 0.28f, 0.28f, 0.33f, 1, 113f, 0.81f, 0.73f, 56f, 0.11f, 0.39f);

    /// <summary>Plays every Sunday.</summary>
    public static CpuProfile Regular { get; } = new(0.2f, 61f, 0.44f, 0.55f, 0.66f, 1, 72f, 0.94f, 0.79f, 52f, 0.33f, 0.77f);

    /// <summary>Almost turned professional, and mentions it often.</summary>
    public static CpuProfile Legend { get; } = new(0.11f, 40f, 0.5f, 0.8f, 0.85f, 2, 60f, 0.98f, 0.85f, 46f, 0.8f, 0.9f);

    /// <summary>How good the player's teammates are, at least: almost Sunday regulars.</summary>
    public const float MateLevel = 0.85f;

    /// <summary>How far a level may go past the ends of the scale.</summary>
    private const float Beyond = 0.4f;

    /// <summary>A level between the three above, for a rival that improves little by little.</summary>
    /// <param name="level">0 is <see cref="Rookie"/>, 1 is <see cref="Regular"/> and 2 is <see cref="Legend"/>. A little below or above goes on in the same direction.</param>
    public static CpuProfile At(float level)
    {
        var (low, high) = level < 1f ? (Rookie, Regular) : (Regular, Legend);
        var amount = Math.Clamp(level < 1f ? level : level - 1f, -Beyond, 1f + Beyond);
        float Between(float from, float to) => from + (to - from) * amount;
        return new CpuProfile(
            Between(low.ThinkSeconds, high.ThinkSeconds),
            Between(low.AimError, high.AimError),
            Between(low.PassChance, high.PassChance),
            Between(low.TackleChance, high.TackleChance),
            Between(low.HeaderChance, high.HeaderChance),
            amount >= 0.5f ? high.Chasers : low.Chasers,
            Between(low.CoverDistance, high.CoverDistance),
            MathF.Min(1f, Between(low.Pace, high.Pace)),
            MathF.Min(1f, Between(low.KeeperPace, high.KeeperPace)),
            Between(low.KeeperError, high.KeeperError),
            Between(low.CutChance, high.CutChance),
            Between(low.DodgeChance, high.DodgeChance));
    }
}
