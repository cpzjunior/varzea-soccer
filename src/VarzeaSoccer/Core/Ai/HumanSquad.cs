using System;
using System.Linq;
using System.Numerics;

namespace VarzeaSoccer.Core.Ai;

/// <summary>What the person wants, whatever the device.</summary>
/// <param name="Move">Direction and intensity.</param>
/// <param name="PassPressed">Pass or, without the ball, change player.</param>
/// <param name="ShootHeld">Charge a shot; mark the carrier; or head a high ball.</param>
/// <param name="CrossPressed">Cross or, without the ball, slide.</param>
/// <param name="CutPressed">Cut to one side with the ball.</param>
/// <param name="DummyPressed">Let the pass that is arriving go through.</param>
public readonly record struct HumanInput(Vector2 Move, bool PassPressed, bool ShootHeld, bool CrossPressed, bool CutPressed = false, bool DummyPressed = false);

/// <summary>
/// A team with one player in the hands of a person and the others played by the computer.
/// The choice of the controlled player lives here: the match does not know about it.
/// </summary>
public sealed class HumanSquad : ISquadController
{
    private readonly Func<HumanInput> _read;
    private readonly CpuSquad _mates;
    private Footballer? _lastCarrier;
    private bool _isHoldingToMark;

    /// <summary>Creates the team.</summary>
    /// <param name="read">Reads the device, once per step.</param>
    /// <param name="mates">Plays the other players and the goalkeeper.</param>
    public HumanSquad(Func<HumanInput> read, CpuSquad mates)
    {
        _read = read;
        _mates = mates;
    }

    /// <summary>Player in the hands of the person.</summary>
    public Footballer? Selected { get; private set; }

    /// <inheritdoc />
    public void Decide(IMatchView match, Side side, float deltaSeconds, PlayerCommand[] commands)
    {
        _mates.Decide(match, side, deltaSeconds, commands);
        var input = _read();
        ChooseSelected(match, side, input);

        if (Selected is not { } selected)
        {
            return;
        }

        var hasBall = match.Carrier == selected;
        var isMarking = !hasBall && input.ShootHeld && match.Carrier is { IsKeeper: false } carrier && carrier.Side != side;

        // The pass changes the player in the hands of the person, but the stick still points to
        // where the previous one was going.
        var isReceiving = !hasBall && match.Receiver == selected && !match.Ball.IsLofted;

        // The button that marks is the one that shoots. After stealing the ball it must be
        // released first, or the steal would turn into a shot by accident.
        _isHoldingToMark = input.ShootHeld && (_isHoldingToMark || isMarking);
        commands[selected.Index] = new PlayerCommand(
            isMarking ? Shadow(match, selected, input.Move) : isReceiving ? Meet(match, selected, input.Move) : input.Move,
            Pass: hasBall && input.PassPressed,
            ShootHeld: input.ShootHeld && !_isHoldingToMark,
            Cross: hasBall && input.CrossPressed,
            Slide: !hasBall && input.CrossPressed,
            Mark: isMarking,
            Cut: hasBall && input.CutPressed,
            Dummy: isReceiving && input.DummyPressed);
    }

    /// <summary>Runs after the ball of the carrier; the stick still corrects the way.</summary>
    private static Vector2 Shadow(IMatchView match, Footballer player, Vector2 stick)
    {
        var target = match.Ball.Position + match.Ball.Velocity * 0.18f;
        var chase = Match.SafeNormalize(target - player.Position, player.Facing);
        return Match.SafeNormalize(chase + stick * 0.6f, chase);
    }

    /// <summary>Goes to the line of the pass; the stick chooses to meet it earlier or later.</summary>
    private static Vector2 Meet(IMatchView match, Footballer player, Vector2 stick)
    {
        var ball = match.Ball;
        var direction = Match.SafeNormalize(ball.Velocity, player.Facing);
        var ahead = MathF.Max(0f, Vector2.Dot(player.Position - ball.Position, direction));
        var toLine = ball.Position + direction * ahead - player.Position;
        return toLine / MathF.Max(24f, toLine.Length()) + stick * 0.45f;
    }

    /// <summary>
    /// Follows the ball: the carrier, then whoever receives the pass. When the rivals take the
    /// ball, it jumps once to the closest player; after that, only the pass button changes it.
    /// </summary>
    private void ChooseSelected(IMatchView match, Side side, HumanInput input)
    {
        var carrier = match.Carrier;
        if (carrier is { IsKeeper: false } && carrier.Side == side)
        {
            Selected = carrier;
        }
        else if (match.Receiver is { IsKeeper: false } receiver && receiver.Side == side)
        {
            Selected = receiver;
        }
        else if (Selected is null || (carrier != _lastCarrier && carrier?.Side == side.Opponent()) || input.PassPressed)
        {
            Selected = Closest(match, side, except: input.PassPressed ? Selected : null) ?? Selected;
        }

        _lastCarrier = carrier;
    }

    /// <summary>Standing outfield player closest to the ball.</summary>
    private static Footballer? Closest(IMatchView match, Side side, Footballer? except) => match.Team(side)
        .Where(player => !player.IsKeeper && player.CanPlay && player != except)
        .MinBy(player => Vector2.DistanceSquared(player.Position, match.Ball.Position));
}
