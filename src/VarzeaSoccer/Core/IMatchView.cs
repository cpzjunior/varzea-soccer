using System.Collections.Generic;
using VarzeaSoccer.Core.Chaos;

namespace VarzeaSoccer.Core;

/// <summary>Stage of a match.</summary>
public enum MatchPhase
{
    /// <summary>Everybody in position, waiting for the whistle.</summary>
    Kickoff,

    /// <summary>The ball is rolling.</summary>
    Playing,

    /// <summary>A goal was scored.</summary>
    Celebration,

    /// <summary>Break between the halves.</summary>
    HalfTime,

    /// <summary>The match is over.</summary>
    Finished,
}

/// <summary>What controllers and screens may read of a match. Only the match itself writes.</summary>
public interface IMatchView
{
    /// <summary>The rules in use.</summary>
    MatchRules Rules { get; }

    /// <summary>Current stage.</summary>
    MatchPhase Phase { get; }

    /// <summary>The ball.</summary>
    Ball Ball { get; }

    /// <summary>Player with the ball at their feet (or in their hands), or null.</summary>
    Footballer? Carrier { get; }

    /// <summary>Player a pass is going to, until somebody gets the ball.</summary>
    Footballer? Receiver { get; }

    /// <summary>Cows on the pitch.</summary>
    IReadOnlyList<Cow> Cows { get; }

    /// <summary>The ambulance on the pitch, or null on a normal day.</summary>
    Ambulance? Ambulance { get; }

    /// <summary>Players of a team; index 0 is the goalkeeper.</summary>
    /// <param name="side">The team.</param>
    IReadOnlyList<Footballer> Team(Side side);
}

/// <summary>Decides what a whole team does.</summary>
public interface ISquadController
{
    /// <summary>Fills one command per player.</summary>
    /// <param name="match">The match.</param>
    /// <param name="side">Team to control.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    /// <param name="commands">Receives the commands, indexed like the team.</param>
    void Decide(IMatchView match, Side side, float deltaSeconds, PlayerCommand[] commands);
}
