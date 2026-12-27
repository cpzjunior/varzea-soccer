using System;

namespace VarzeaSoccer.Core.Championships;

/// <summary>Results of the matches that nobody watches. For now every team is as good as any other.</summary>
public static class ScoreSimulator
{
    // Out of 100 teams: how many score 0, 1, 2... goals.
    private static readonly int[] GoalWeights = { 24, 32, 24, 12, 5, 3 };

    /// <summary>Plays a match in no time.</summary>
    /// <param name="fixture">Receives the result.</param>
    /// <param name="needsWinner">True in the knockout rounds.</param>
    /// <param name="random">The luck.</param>
    public static void Play(Fixture fixture, bool needsWinner, Random random)
    {
        fixture.HomeGoals = Goals(random);
        fixture.AwayGoals = Goals(random);
        fixture.IsPlayed = true;
        if (!needsWinner || fixture.HomeGoals != fixture.AwayGoals)
        {
            return;
        }

        var homeWins = random.Next(2) == 0;
        if (random.Next(2) == 0)
        {
            fixture.IsGolden = true;
            fixture.HomeGoals += homeWins ? 1 : 0;
            fixture.AwayGoals += homeWins ? 0 : 1;
            return;
        }

        var loser = random.Next(2, 5);
        var winner = loser + random.Next(1, loser == 2 ? 3 : 2);
        fixture.HomePenalties = homeWins ? winner : loser;
        fixture.AwayPenalties = homeWins ? loser : winner;
    }

    /// <summary>Goals of one team.</summary>
    private static int Goals(Random random)
    {
        var ticket = random.Next(100);
        var goals = 0;
        while (ticket >= GoalWeights[goals])
        {
            ticket -= GoalWeights[goals];
            goals++;
        }

        return goals;
    }
}
