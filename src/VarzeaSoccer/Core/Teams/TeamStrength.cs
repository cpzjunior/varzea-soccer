using System;

namespace VarzeaSoccer.Core.Teams;

/// <summary>
/// What the strength of a team is worth. A person can always beat a better team: the body
/// changes little, and most of the difference is in how well the computer thinks.
/// </summary>
public static class TeamStrength
{
    /// <summary>Strength of a team that is neither good nor bad, and of everybody when the option is off.</summary>
    public const int Average = 60;

    /// <summary>Lowest strength.</summary>
    public const int Min = 0;

    /// <summary>Highest strength.</summary>
    public const int Max = 100;

    /// <summary>A strong team needs this many more points than another to be called the favorite.</summary>
    public const int FavoriteGap = 12;

    /// <summary>Largest change of the speed of legs and shots, each way.</summary>
    private const float BodyRange = 0.06f;

    /// <summary>Largest change of the level of the computer, each way: 1 is the step from easy to medium.</summary>
    private const float SkillRange = 0.4f;

    /// <summary>Factor for running and shooting: 1 for an average team.</summary>
    /// <param name="strength">From 0 to 100.</param>
    public static float Body(int strength) => 1f + BodyRange * Relative(strength);

    /// <summary>What to add to the level of a <see cref="Ai.CpuProfile"/>.</summary>
    /// <param name="strength">From 0 to 100.</param>
    public static float Skill(int strength) => SkillRange * Relative(strength);

    /// <summary>From -1 (the weakest) through 0 (average) to 1 (the strongest).</summary>
    private static float Relative(int strength) => Math.Clamp((strength - Average) / (float)(Max - Average), -1f, 1f);
}
