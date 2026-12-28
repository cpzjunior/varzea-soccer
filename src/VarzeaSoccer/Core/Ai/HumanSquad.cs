using System;
using System.Collections.Generic;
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
    /// <summary>How far ahead the ball is read.</summary>
    private const float LookAheadSeconds = 0.35f;

    private const float WrongSideFactor = 0.5f;

    /// <summary>The game only changes the player by itself for a gain this big.</summary>
    private const float MuchCloser = 150f;

    /// <summary>After the button, the game keeps its hands off for this long.</summary>
    private const float ButtonRestSeconds = 1.2f;

    private const float AutomaticRestSeconds = 0.8f;

    private readonly Func<HumanInput> _read;
    private readonly CpuSquad _mates;
    private readonly List<Footballer> _visited = new();
    private Footballer? _lastCarrier;
    private float _choiceRest;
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
        ChooseSelected(match, side, input, deltaSeconds);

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
    /// Follows the ball: the carrier, then whoever receives the pass. Without the ball, the button
    /// chooses; and the game helps when the player fell, or when another one is much closer.
    /// </summary>
    private void ChooseSelected(IMatchView match, Side side, HumanInput input, float deltaSeconds)
    {
        _choiceRest -= deltaSeconds;
        if (_choiceRest <= 0f)
        {
            _visited.Clear();
        }

        var carrier = match.Carrier;
        var wasStolen = carrier != _lastCarrier && carrier?.Side == side.Opponent();
        _lastCarrier = carrier;
        if (carrier is { IsKeeper: false } && carrier.Side == side)
        {
            Follow(carrier);
        }
        else if (match.Receiver is { IsKeeper: false } receiver && receiver.Side == side)
        {
            Follow(receiver);
        }
        else if (Selected is null)
        {
            Selected = Best(match, side);
        }
        else if (input.PassPressed)
        {
            // Each press goes to the next one. Only after everybody had a turn does it start again.
            _visited.Add(Selected);
            var next = Best(match, side);
            if (next is null)
            {
                _visited.Clear();
                _visited.Add(Selected);
                next = Best(match, side);
            }

            Selected = next ?? Selected;
            _choiceRest = ButtonRestSeconds;
        }
        else if (Selected.State == BodyState.Down)
        {
            Selected = Best(match, side) ?? Selected;
        }
        else if (_choiceRest <= 0f && !input.ShootHeld && Selected.CanPlay && carrier?.Side != side && Best(match, side) is { } better
            && (wasStolen || Cost(match, Selected) - Cost(match, better) > MuchCloser))
        {
            Selected = better;
            _choiceRest = AutomaticRestSeconds;
        }
    }

    /// <summary>The ball decided: the turns of the button start again.</summary>
    private void Follow(Footballer player)
    {
        Selected = player;
        _visited.Clear();
        _choiceRest = 0f;
    }

    /// <summary>Standing outfield player in the best place to win the ball, among the ones that had no turn yet.</summary>
    private Footballer? Best(IMatchView match, Side side) => match.Team(side)
        .Where(player => !player.IsKeeper && player.CanPlay && !_visited.Contains(player))
        .MinBy(player => Cost(match, player));

    /// <summary>
    /// Distance to where the ball is going, and not to where it is. Whoever is on the wrong side of
    /// it, far from the goal to defend, pays more: they would only run behind.
    /// </summary>
    private static float Cost(IMatchView match, Footballer player)
    {
        var ball = match.Ball;
        var target = match.Rules.Pitch.Clamp(ball.IsLofted ? ball.Landing : ball.Position + ball.Velocity * LookAheadSeconds, 0f);
        var late = MathF.Max(0f, (player.Position.X - target.X) * player.Side.Attack());
        return Vector2.Distance(player.Position, target) + late * WrongSideFactor;
    }
}
