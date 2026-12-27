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
    public static CpuProfile Rookie { get; } = new(0.42f, 130f, 0.25f, 0.25f, 0.3f, 1, 125f, 0.74f, 0.66f, 62f, 0.1f, 0.35f);

    /// <summary>Plays every Sunday.</summary>
    public static CpuProfile Regular { get; } = new(0.22f, 68f, 0.4f, 0.5f, 0.6f, 1, 80f, 0.88f, 0.72f, 58f, 0.3f, 0.7f);

    /// <summary>Almost turned professional, and mentions it often.</summary>
    public static CpuProfile Legend { get; } = new(0.11f, 40f, 0.5f, 0.8f, 0.85f, 2, 60f, 0.98f, 0.85f, 46f, 0.8f, 0.9f);

    /// <summary>A level between the three above, for a rival that improves little by little.</summary>
    /// <param name="level">0 is <see cref="Rookie"/>, 1 is <see cref="Regular"/> and 2 is <see cref="Legend"/>.</param>
    public static CpuProfile At(float level)
    {
        var (low, high) = level < 1f ? (Rookie, Regular) : (Regular, Legend);
        var amount = Math.Clamp(level < 1f ? level : level - 1f, 0f, 1f);
        float Between(float from, float to) => from + (to - from) * amount;
        return new CpuProfile(
            Between(low.ThinkSeconds, high.ThinkSeconds),
            Between(low.AimError, high.AimError),
            Between(low.PassChance, high.PassChance),
            Between(low.TackleChance, high.TackleChance),
            Between(low.HeaderChance, high.HeaderChance),
            amount >= 0.5f ? high.Chasers : low.Chasers,
            Between(low.CoverDistance, high.CoverDistance),
            Between(low.Pace, high.Pace),
            Between(low.KeeperPace, high.KeeperPace),
            Between(low.KeeperError, high.KeeperError),
            Between(low.CutChance, high.CutChance),
            Between(low.DodgeChance, high.DodgeChance));
    }
}
