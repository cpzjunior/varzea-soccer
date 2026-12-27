using System;
using System.Collections.Generic;
using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>Base positions of the outfield players, as data: one list per team size.</summary>
public static class Formation
{
    // X: 0 is the own goal line and 1 the opponent's. Y: 0 is the top fence and 1 the bottom one.
    private static readonly Dictionary<int, Vector2[]> Outfield = new()
    {
        [2] = new Vector2[] { new(0.30f, 0.35f), new(0.44f, 0.65f) },
        [3] = new Vector2[] { new(0.24f, 0.50f), new(0.42f, 0.25f), new(0.42f, 0.75f) },
        [4] = new Vector2[] { new(0.22f, 0.34f), new(0.22f, 0.66f), new(0.43f, 0.25f), new(0.43f, 0.75f) },
        [5] = new Vector2[] { new(0.20f, 0.30f), new(0.20f, 0.70f), new(0.33f, 0.50f), new(0.44f, 0.22f), new(0.44f, 0.78f) },
        [6] = new Vector2[] { new(0.18f, 0.24f), new(0.17f, 0.50f), new(0.18f, 0.76f), new(0.33f, 0.36f), new(0.33f, 0.64f), new(0.45f, 0.50f) },
    };

    /// <summary>Where a player stands when the ball is in the middle.</summary>
    /// <param name="pitch">The ground.</param>
    /// <param name="side">Their team.</param>
    /// <param name="index">Position in the team; 0 is the goalkeeper.</param>
    /// <param name="playersPerSide">Team size, goalkeeper included.</param>
    public static Vector2 Position(Pitch pitch, Side side, int index, int playersPerSide)
    {
        if (playersPerSide is < MatchRules.MinPlayers or > MatchRules.MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(playersPerSide));
        }

        var spot = index == 0 ? new Vector2(0.03f, 0.5f) : Outfield[playersPerSide - 1][index - 1];
        var x = side == Side.Left ? spot.X : 1f - spot.X;
        return new Vector2(x * pitch.Width, spot.Y * pitch.Height);
    }
}
