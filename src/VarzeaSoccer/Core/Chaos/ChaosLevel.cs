namespace VarzeaSoccer.Core.Chaos;

/// <summary>How often something absurd happens, chosen in the options.</summary>
public enum ChaosLevel
{
    /// <summary>Only the football (and the pratfalls, which are not negotiable).</summary>
    Serious,

    /// <summary>A quiet afternoon.</summary>
    Calm,

    /// <summary>The way it was meant to be.</summary>
    Raiz,

    /// <summary>Barely playable, on purpose.</summary>
    EndTimes,
}

/// <summary>Numbers of a <see cref="ChaosLevel"/>.</summary>
/// <param name="SmallGagSeconds">Longest time without a gag, or 0 for no gags.</param>
/// <param name="BigGags">Big gags per match.</param>
/// <param name="ThrowSeconds">Longest time between things thrown by the fans, or 0 for polite fans.</param>
public sealed record ChaosPlan(float SmallGagSeconds, int BigGags, float ThrowSeconds)
{
    /// <summary>The plan of a level.</summary>
    /// <param name="level">Level chosen by the player.</param>
    public static ChaosPlan Of(ChaosLevel level) => level switch
    {
        ChaosLevel.Serious => new ChaosPlan(0f, 0, 0f),
        ChaosLevel.Calm => new ChaosPlan(30f, 1, 25f),
        ChaosLevel.EndTimes => new ChaosPlan(5f, 8, 3f),
        _ => new ChaosPlan(15f, 3, 8f),
    };
}

/// <summary>Everything the director can throw at a match.</summary>
public enum GagKind
{
    /// <summary>A boot flies off together with the ball, and its owner limps.</summary>
    FlyingBoot,

    /// <summary>The goalkeeper answers the phone.</summary>
    KeeperPhone,

    /// <summary>A dog steals the ball and dribbles better than everybody.</summary>
    DogThief,

    /// <summary>The ice cream seller crosses the pitch, in no hurry.</summary>
    IceCream,

    /// <summary>Somebody's mother throws a flip-flop, and it never misses by much.</summary>
    Slipper,

    /// <summary>Big: a herd crosses the pitch.</summary>
    Stampede,

    /// <summary>Big: the neighbor pops the ball. A watermelon replaces it, for one kick, and then a sock.</summary>
    PoppedBall,
}
