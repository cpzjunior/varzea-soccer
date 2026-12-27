using System.Linq;

namespace VarzeaSoccer.Core.Career;

/// <summary>What people call the team. Each one needs more reputation than the last.</summary>
public enum CareerRank
{
    /// <summary>Not even the baker.</summary>
    Unknown,

    /// <summary>The baker knows them.</summary>
    Baker,

    /// <summary>Terror of the neighborhood.</summary>
    Neighborhood,

    /// <summary>Their name is painted on a wall.</summary>
    Wall,

    /// <summary>The local radio talks about them.</summary>
    Radio,

    /// <summary>Pride of the city.</summary>
    City,

    /// <summary>Legend.</summary>
    Legend,
}

/// <summary>Reputation of one match, item by item.</summary>
/// <param name="Result">For winning, drawing or just showing up.</param>
/// <param name="CleanSheet">For winning without conceding.</param>
/// <param name="Title">For the title.</param>
/// <param name="Multiplier">Of the stage.</param>
public sealed record ReputationGain(int Result, int CleanSheet, int Title, int Multiplier)
{
    /// <summary>Everything, multiplied.</summary>
    public int Total => (Result + CleanSheet + Title) * Multiplier;
}

/// <summary>How reputation is earned. It never goes down: the baker does not forget.</summary>
public static class Reputation
{
    private static readonly int[] RankPoints = { 0, 50, 200, 450, 800, 1300, 2000 };

    /// <summary>Rank for an amount of reputation.</summary>
    /// <param name="points">Reputation.</param>
    public static CareerRank RankOf(int points) => (CareerRank)(RankPoints.Count(needed => points >= needed) - 1);

    /// <summary>Reputation of the next rank, or null at the last one.</summary>
    /// <param name="rank">Current rank.</param>
    public static int? NextRankAt(CareerRank rank) => rank == CareerRank.Legend ? null : RankPoints[(int)rank + 1];

    /// <summary>Reputation of a rank.</summary>
    /// <param name="rank">The rank.</param>
    public static int PointsOf(CareerRank rank) => RankPoints[(int)rank];

    /// <summary>Reputation of a match.</summary>
    /// <param name="difference">Above 0 for a victory, 0 for a draw.</param>
    /// <param name="conceded">Goals conceded.</param>
    /// <param name="wonTitle">True if it was worth the title.</param>
    /// <param name="multiplier">Of the stage.</param>
    public static ReputationGain ForMatch(int difference, int conceded, bool wonTitle, int multiplier) =>
        new(difference > 0 ? 10 : difference == 0 ? 4 : 2, difference > 0 && conceded == 0 ? 5 : 0, wonTitle ? 25 : 0, multiplier);
}
