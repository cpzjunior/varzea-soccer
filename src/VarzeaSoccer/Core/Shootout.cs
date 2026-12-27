using System;
using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core;

/// <summary>What happened to a penalty.</summary>
public enum PenaltyOutcome
{
    /// <summary>In.</summary>
    Goal,

    /// <summary>The goalkeeper guessed.</summary>
    Saved,

    /// <summary>Somebody will have to buy a new window.</summary>
    Over,
}

/// <summary>
/// A penalty shootout: five for each, and then one for each until somebody misses. Corners are
/// numbers: -1 is the top one on the screen, 0 the middle and 1 the bottom one.
/// </summary>
public sealed class Shootout
{
    /// <summary>Penalties of each team before sudden death.</summary>
    public const int RegularKicks = 5;

    /// <summary>A stronger shot than this goes over the bar.</summary>
    public const float OverPower = 0.92f;

    /// <summary>A weaker one gives the goalkeeper time to change his mind.</summary>
    public const float WeakPower = 0.3f;

    private readonly List<PenaltyOutcome>[] _kicks = { new(), new() };
    private readonly Random _random;
    private readonly Side _first;

    /// <summary>Creates a shootout and draws who starts.</summary>
    /// <param name="random">The luck.</param>
    public Shootout(Random random)
    {
        _random = random;
        _first = random.Next(2) == 0 ? Side.Left : Side.Right;
    }

    /// <summary>Who takes the next one.</summary>
    public Side Kicker => _kicks[0].Count == _kicks[1].Count ? _first : _first.Opponent();

    /// <summary>True after the regular penalties.</summary>
    public bool IsSuddenDeath => _kicks[(int)_first].Count >= RegularKicks && _kicks[(int)_first.Opponent()].Count >= RegularKicks;

    /// <summary>Penalties taken by a team.</summary>
    /// <param name="side">The team.</param>
    public IReadOnlyList<PenaltyOutcome> KicksOf(Side side) => _kicks[(int)side];

    /// <summary>Penalties scored by a team.</summary>
    /// <param name="side">The team.</param>
    public int GoalsOf(Side side) => _kicks[(int)side].Count(outcome => outcome == PenaltyOutcome.Goal);

    /// <summary>
    /// The winner, or null. It ends early when the other team could not catch up even by scoring
    /// all it has left.
    /// </summary>
    public Side? Winner
    {
        get
        {
            foreach (var side in new[] { Side.Left, Side.Right })
            {
                var other = side.Opponent();
                var limit = Math.Max(RegularKicks, Math.Max(KicksOf(side).Count, KicksOf(other).Count));
                if (GoalsOf(side) > GoalsOf(other) + limit - KicksOf(other).Count)
                {
                    return side;
                }
            }

            return null;
        }
    }

    /// <summary>Takes a penalty.</summary>
    /// <param name="aim">Corner of the ball.</param>
    /// <param name="power">Strength, from 0 to 1.</param>
    /// <param name="dive">Corner of the goalkeeper.</param>
    public PenaltyOutcome Kick(int aim, float power, int dive)
    {
        if (Winner is not null)
        {
            throw new InvalidOperationException("The shootout is over.");
        }

        // The right corner is most of a save. A weak shot can be saved from the wrong one too.
        var saveChance = dive == aim ? (power < WeakPower ? 1f : 0.85f) : power < WeakPower ? 0.4f : 0f;
        var outcome = power > OverPower ? PenaltyOutcome.Over : _random.NextDouble() < saveChance ? PenaltyOutcome.Saved : PenaltyOutcome.Goal;
        _kicks[(int)Kicker].Add(outcome);
        return outcome;
    }
}
