using System;

namespace VarzeaSoccer.Core.Championships;

/// <summary>Results of the matches that nobody watches: the better team scores more, and still loses now and then.</summary>
public static class ScoreSimulator
{
    /// <summary>Goals that each side scores when both are equally good.</summary>
    private const double EvenGoals = 1.5;

    /// <summary>Points of strength that multiply the goals by e (2.7) for one side and divide them for the other.</summary>
    private const double StrengthScale = 60.0;

    /// <summary>A larger difference than this changes nothing: football is not that fair.</summary>
    private const int LargestGap = 40;

    private const int MostGoals = 7;

    /// <summary>Plays a match in no time.</summary>
    /// <param name="fixture">Receives the result.</param>
    /// <param name="needsWinner">True in the knockout rounds.</param>
    /// <param name="random">The luck.</param>
    /// <param name="homeStrength">Strength of the home team.</param>
    /// <param name="awayStrength">Strength of the visitors.</param>
    public static void Play(Fixture fixture, bool needsWinner, Random random, int homeStrength, int awayStrength)
    {
        var gap = Math.Clamp(homeStrength - awayStrength, -LargestGap, LargestGap);
        fixture.HomeGoals = Goals(random, gap);
        fixture.AwayGoals = Goals(random, -gap);
        fixture.IsPlayed = true;
        if (!needsWinner || fixture.HomeGoals != fixture.AwayGoals)
        {
            return;
        }

        // Extra time and penalties are closer to a lottery.
        var homeWins = random.NextDouble() < 0.5 + gap / 200.0;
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

    /// <summary>
    /// Goals of one team, with the Poisson distribution: what comes out when something rare, like
    /// a goal, may happen at any moment. Multiplying random numbers until they are smaller than
    /// e^-average counts exactly that (Knuth's method).
    /// </summary>
    private static int Goals(Random random, int advantage)
    {
        var limit = Math.Exp(-EvenGoals * Math.Exp(advantage / StrengthScale));
        var goals = 0;
        for (var luck = random.NextDouble(); luck > limit && goals < MostGoals; luck *= random.NextDouble())
        {
            goals++;
        }

        return goals;
    }
}
