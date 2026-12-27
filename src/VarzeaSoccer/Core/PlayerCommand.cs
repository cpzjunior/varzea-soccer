using System.Numerics;

namespace VarzeaSoccer.Core;

/// <summary>
/// What a controller wants one player to do in this step. Keyboard, gamepad and AI all
/// produce the same command, and the match applies the same limits to all of them.
/// </summary>
/// <param name="Move">Direction and intensity of the run (length from 0 to 1).</param>
/// <param name="Pass">Pass in this step.</param>
/// <param name="ShootHeld">
/// With the ball: hold to charge a shot and let go to kick. When a high ball is arriving:
/// press to head it.
/// </param>
/// <param name="Cross">Send the ball high, over everybody.</param>
/// <param name="Slide">Slide tackle.</param>
/// <param name="Mark">Press the carrier standing up: steals sooner than just being close.</param>
/// <param name="Cut">With the ball: a short burst to one side.</param>
/// <param name="Dummy">With a pass arriving: let it run between the legs to the next teammate.</param>
/// <param name="AimAt">Exact target of the pass, cross, shot or header. Null lets the match aim from <paramref name="Move"/>.</param>
public readonly record struct PlayerCommand(
    Vector2 Move,
    bool Pass = false,
    bool ShootHeld = false,
    bool Cross = false,
    bool Slide = false,
    bool Mark = false,
    bool Cut = false,
    bool Dummy = false,
    Vector2? AimAt = null)
{
    /// <summary>Stand still.</summary>
    public static PlayerCommand Idle => default;
}
