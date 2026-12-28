using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core;

/// <summary>What can be changed in the options. There are no fouls, no offside and no throw-ins.</summary>
/// <param name="PlayersPerSide">Players of each team, goalkeeper included (3 to 7).</param>
/// <param name="HalfSeconds">Length of each half.</param>
/// <param name="Chaos">How often something absurd happens.</param>
/// <param name="Pitch">The ground.</param>
/// <param name="NeedsWinner">True if a draw leads to extra time with a golden goal.</param>
/// <param name="LeftStrength">Strength of the left team, from 0 to 100.</param>
/// <param name="RightStrength">Strength of the right team, from 0 to 100.</param>
public sealed record MatchRules(int PlayersPerSide, float HalfSeconds, ChaosLevel Chaos, Pitch Pitch, bool NeedsWinner = false, int LeftStrength = TeamStrength.Average, int RightStrength = TeamStrength.Average)
{
    /// <summary>Smallest team: a goalkeeper and two others.</summary>
    public const int MinPlayers = 3;

    /// <summary>Longest wait for a golden goal; after it, the match ends level.</summary>
    public const float GoldenGoalSeconds = 60f;

    /// <summary>Largest team.</summary>
    public const int MaxPlayers = 7;

    /// <summary>5 against 5, two halves of a minute, on dirt.</summary>
    public static MatchRules Default { get; } = new(5, 60f, ChaosLevel.Raiz, Pitch.Dirt);
}
