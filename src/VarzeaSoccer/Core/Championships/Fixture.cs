using System;
using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Championships;

/// <summary>Part of a championship.</summary>
public enum Stage
{
    /// <summary>Everybody plays everybody.</summary>
    Group,

    /// <summary>32 teams left.</summary>
    RoundOf32,

    /// <summary>16 teams left.</summary>
    RoundOf16,

    /// <summary>8 teams left.</summary>
    Quarters,

    /// <summary>4 teams left.</summary>
    Semis,

    /// <summary>The last match.</summary>
    Final,
}

/// <summary>A match of a championship, played or not. A plain class, because it is saved as JSON.</summary>
public sealed class Fixture
{
    /// <summary>Tag of the home team.</summary>
    public string Home { get; set; } = string.Empty;

    /// <summary>Tag of the visitors.</summary>
    public string Away { get; set; } = string.Empty;

    /// <summary>Group, from 0; meaningless in the knockout rounds.</summary>
    public int Group { get; set; }

    /// <summary>True once it was played.</summary>
    public bool IsPlayed { get; set; }

    /// <summary>Goals of the home team.</summary>
    public int HomeGoals { get; set; }

    /// <summary>Goals of the visitors.</summary>
    public int AwayGoals { get; set; }

    /// <summary>True if a golden goal decided it.</summary>
    public bool IsGolden { get; set; }

    /// <summary>Penalties scored by the home team, if there was a shootout.</summary>
    public int HomePenalties { get; set; }

    /// <summary>Penalties scored by the visitors, if there was a shootout.</summary>
    public int AwayPenalties { get; set; }

    /// <summary>True if one of the teams is this one.</summary>
    /// <param name="tag">Tag of a team.</param>
    public bool Has(string tag) => Home == tag || Away == tag;

    /// <summary>Tag of the winner, or null for a draw or a match that was not played.</summary>
    public string? Winner()
    {
        var difference = HomeGoals != AwayGoals ? HomeGoals - AwayGoals : HomePenalties - AwayPenalties;
        return !IsPlayed || difference == 0 ? null : difference > 0 ? Home : Away;
    }
}

/// <summary>Matches that happen on the same day.</summary>
public sealed class Round
{
    /// <summary>Part of the championship.</summary>
    public Stage Stage { get; set; }

    /// <summary>The matches.</summary>
    public List<Fixture> Fixtures { get; set; } = new();
}

/// <summary>Who plays whom.</summary>
public static class Schedule
{
    /// <summary>
    /// Everybody against everybody, once, by the circle method: one team stays still and the
    /// others turn around it, one seat per round.
    /// </summary>
    /// <param name="teams">An even number of tags.</param>
    /// <param name="group">Number of the group.</param>
    /// <returns>The matches of each round.</returns>
    public static IReadOnlyList<List<Fixture>> RoundRobin(IReadOnlyList<string> teams, int group)
    {
        if (teams.Count % 2 != 0)
        {
            throw new ArgumentException("An even number of teams is needed.", nameof(teams));
        }

        var circle = teams.ToList();
        var rounds = new List<List<Fixture>>();
        for (var round = 0; round < teams.Count - 1; round++)
        {
            var fixtures = new List<Fixture>();
            for (var i = 0; i < circle.Count / 2; i++)
            {
                var first = circle[i];
                var second = circle[^(i + 1)];

                // The one who never moves alternates by round; the other pairs, by their place.
                var isSwapped = i == 0 ? round % 2 == 1 : i % 2 == 1;
                fixtures.Add(new Fixture { Home = isSwapped ? second : first, Away = isSwapped ? first : second, Group = group });
            }

            rounds.Add(fixtures);
            circle.Insert(1, circle[^1]);
            circle.RemoveAt(circle.Count - 1);
        }

        return rounds;
    }

    /// <summary>First against second, third against fourth... The home team is drawn.</summary>
    /// <param name="teams">Tags, in the order of the bracket.</param>
    /// <param name="random">Draws who plays at home.</param>
    public static Round Knockout(IReadOnlyList<string> teams, Random random)
    {
        var round = new Round { Stage = StageOf(teams.Count) };
        for (var i = 0; i < teams.Count; i += 2)
        {
            var isSwapped = random.Next(2) == 0;
            round.Fixtures.Add(new Fixture { Home = teams[isSwapped ? i + 1 : i], Away = teams[isSwapped ? i : i + 1] });
        }

        return round;
    }

    /// <summary>Knockout stage of a number of teams.</summary>
    private static Stage StageOf(int teams) => teams switch
    {
        32 => Stage.RoundOf32,
        16 => Stage.RoundOf16,
        8 => Stage.Quarters,
        4 => Stage.Semis,
        2 => Stage.Final,
        _ => throw new ArgumentOutOfRangeException(nameof(teams)),
    };
}
