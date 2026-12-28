using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Input;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using NVector2 = System.Numerics.Vector2;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// Penalties. Kicking: the stick chooses the corner, and holding the shot button, the strength.
/// Defending: the stick chooses the side to dive. The rules are in <see cref="Shootout"/>.
/// </summary>
public sealed class ShootoutScene : Scene
{
    private const float ChargeSeconds = 1.1f;
    private const float GuessSeconds = 2.6f;
    private const float FlightSeconds = 0.42f;
    private const float OutcomeSeconds = 1.5f;
    private const float CornerDistance = 58f;
    private const float SpotDistance = 215f;

    private readonly Shootout _shootout = new(new Random(GameServices.NewSeed()));
    private readonly PitchView _view = new(Pitch.Dirt);
    private readonly MatchEffects _effects = new();
    private readonly Random _random = new();
    private readonly Func<Shootout, IScene> _next;
    private readonly Difficulty _difficulty;
    private readonly KitColor _myKit;
    private readonly KitColor _rivalKit;
    private readonly Team _mine;
    private readonly Team _rival;
    private readonly float[] _joy = new float[2];
    private readonly float[] _grief = new float[2];
    private readonly TouchControls _touch = new();
    private Turn _turn = Turn.Ready;
    private Side _kicker;
    private PenaltyOutcome _outcome;
    private float _seconds;
    private float _clock;
    private float _power;
    private int _aim;
    private int _dive;
    private bool _isArmed;
    private bool _isLeaving;

    private enum Turn
    {
        Ready,
        Flight,
        Outcome,
    }

    /// <summary>Creates the shootout.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="mine">The player's team.</param>
    /// <param name="rival">The other team.</param>
    /// <param name="isHome">True if the player's team is the home team.</param>
    /// <param name="difficulty">How well the rival guesses.</param>
    /// <param name="next">Builds the screen that comes after it.</param>
    public ShootoutScene(GameServices services, Team mine, Team rival, bool isHome, Difficulty difficulty, Func<Shootout, IScene> next)
        : base(services)
    {
        _mine = mine;
        _rival = rival;
        _difficulty = difficulty;
        _next = next;
        if (isHome)
        {
            (_myKit, _rivalKit) = Kit.Choose(mine, rival);
        }
        else
        {
            (_rivalKit, _myKit) = Kit.Choose(rival, mine);
        }

        _kicker = _shootout.Kicker;
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => false;

    private bool IsMyKick => _kicker == Side.Left;

    /// <inheritdoc />
    public override void Enter()
    {
        _effects.Enabled = Services.Settings.VisualEffects;
        Services.Audio.Play(SoundCue.Whistle);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _seconds += deltaSeconds;
        _clock += deltaSeconds;
        _touch.Update(Input.Touches);
        _effects.Update(deltaSeconds);
        for (var side = 0; side < 2; side++)
        {
            _joy[side] = MathF.Max(0f, _joy[side] - deltaSeconds * 0.7f);
            _grief[side] = MathF.Max(0f, _grief[side] - deltaSeconds * 0.7f);
        }

        switch (_turn)
        {
            case Turn.Ready:
                Aim(deltaSeconds);
                break;
            case Turn.Flight when _clock >= FlightSeconds:
                Land();
                break;
            case Turn.Outcome when _clock >= OutcomeSeconds + (_shootout.Winner is null ? 0f : 1.6f):
                NextTurn();
                break;
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var left = KitPaint.Of(_myKit);
        var right = KitPaint.Of(_rivalKit);
        var moods = new[] { new Mood(_joy[0], _grief[0]), new Mood(_joy[1], _grief[1]) };
        _view.DrawGround(renderer, Vector2.Zero);
        _view.DrawCrowd(renderer, Vector2.Zero, _seconds, moods[0], moods[1], left, right, isFront: false);
        DrawFigures(renderer, left, right);
        _view.DrawCrowd(renderer, Vector2.Zero, _seconds, moods[0], moods[1], left, right, isFront: true);
        _effects.DrawRockets(renderer);
        _effects.DrawParticles(renderer);
        DrawBoard(renderer);
        DrawTexts(renderer);
        if (Input.UsingTouch && _turn == Turn.Ready)
        {
            TouchDrawing.DrawStick(renderer, _touch);
            TouchDrawing.DrawButton(renderer, MatchButton.Shoot, Text.Get(IsMyKick ? "touch.shoot" : "touch.dive"), _touch.IsHeld(MatchButton.Shoot));
        }
    }

    /// <summary>Before the kick: the person chooses, and then the computer does.</summary>
    private void Aim(float deltaSeconds)
    {
        var input = PlayerControls.Read(Input, _touch);
        if (MathF.Abs(input.Move.Y) > 0.4f)
        {
            _aim = input.Move.Y < 0f ? -1 : 1;
        }
        else if (MathF.Abs(input.Move.X) > 0.4f)
        {
            _aim = 0;
        }

        foreach (var touch in Input.Touches)
        {
            // Pointing at the goal is even easier than the stick.
            if (touch.Started && CornerAt(touch.Position) is { } corner)
            {
                _aim = corner;
            }
        }

        // The button may still be down from the last kick.
        _isArmed |= !input.ShootHeld && _clock > 0.35f;
        if (!IsMyKick)
        {
            if (_clock >= GuessSeconds || (_isArmed && input.ShootHeld))
            {
                _dive = _aim;
                _aim = _random.Next(-1, 2);
                Kick(_random.Next(100) < 7 ? 1f : 0.35f + 0.5f * _random.NextSingle());
            }

            return;
        }

        if (_isArmed && input.ShootHeld)
        {
            _power = MathF.Min(1f, _power + deltaSeconds / ChargeSeconds);
        }
        else if (_power > 0f)
        {
            // One of three would be pure luck; a good goalkeeper reads the hips.
            var insight = _difficulty switch { Difficulty.Rookie => 0f, Difficulty.Regular => 0.1f, _ => 0.25f };
            _dive = _random.NextSingle() < insight ? _aim : _random.Next(-1, 2);
            Kick(_power);
        }
    }

    /// <summary>Corner of the goal that a finger points at (-1, 0 or 1), or null outside the goal.</summary>
    private int? CornerAt(Vector2 point)
    {
        var goal = _view.ToScreen(new NVector2(Pitch.Dirt.Width, Pitch.Dirt.Height / 2f));
        var offset = point - goal;
        return offset.X < -110f || MathF.Abs(offset.Y) > CornerDistance * 1.7f || TouchLayout.MatchButtonAt(point) is not null
            ? null
            : (int)MathF.Round(Math.Clamp(offset.Y / CornerDistance, -1f, 1f));
    }

    /// <summary>The ball leaves.</summary>
    private void Kick(float power)
    {
        _power = power;
        _outcome = _shootout.Kick(_aim, power, _dive);
        _turn = Turn.Flight;
        _clock = 0f;
        Services.Audio.Play(SoundCue.Shot, power * 0.4f, 0.5f);
    }

    /// <summary>The ball arrives somewhere.</summary>
    private void Land()
    {
        _turn = Turn.Outcome;
        _clock = 0f;
        var happy = _outcome == PenaltyOutcome.Goal ? _kicker : _kicker.Opponent();
        _joy[(int)happy] = 1f;
        _grief[(int)happy.Opponent()] = 1f;
        Services.Audio.Play(_outcome switch { PenaltyOutcome.Goal => SoundCue.Goal, PenaltyOutcome.Saved => SoundCue.Save, _ => SoundCue.Whoosh });
        if (_shootout.Winner is { } winner)
        {
            Services.Audio.Play(SoundCue.Cheer);
            var paint = KitPaint.Of(winner == Side.Left ? _myKit : _rivalKit);
            _effects.StartParty(winner == Side.Left ? 0f : PitchView.CrowdBorder, winner == Side.Left ? PitchView.CrowdBorder : GameInfo.VirtualWidth, new[] { paint, paint, new Color(255, 214, 90), Color.White });
        }
    }

    /// <summary>The next kicker, or the end.</summary>
    private void NextTurn()
    {
        if (_shootout.Winner is not null)
        {
            if (!_isLeaving)
            {
                _isLeaving = true;
                Services.Scenes.Switch(_next(_shootout));
            }

            return;
        }

        _kicker = _shootout.Kicker;
        _turn = Turn.Ready;
        _clock = 0f;
        _power = 0f;
        _aim = 0;
        _dive = 0;
        _isArmed = false;
    }

    /// <summary>Goalkeeper, kicker, ball, and the ones who asked not to kick.</summary>
    private void DrawFigures(Renderer renderer, Color left, Color right)
    {
        var pitch = Pitch.Dirt;
        var spot = new NVector2(pitch.Width - SpotDistance, pitch.Height / 2f);
        var isFlying = _turn != Turn.Ready;
        var flight = _turn == Turn.Flight ? Math.Clamp(_clock / FlightSeconds, 0f, 1f) : isFlying ? 1f : 0f;
        for (var i = 1; i < 5; i++)
        {
            Stand(renderer, new Footballer(Side.Left, i), new NVector2(380f + i % 2 * 26f, 110f + i * 32f), left);
            Stand(renderer, new Footballer(Side.Right, i), new NVector2(380f + i % 2 * 26f, 300f + i * 32f), right);
        }

        var keeperPaint = IsMyKick ? right : left;
        var keeper = new Footballer(Side.Right, 0);
        if (isFlying && _dive != 0)
        {
            keeper.State = _turn == Turn.Flight ? BodyState.Sliding : BodyState.Down;
            keeper.Velocity = new NVector2(0f, _dive * 300f);
        }

        Stand(renderer, keeper, new NVector2(pitch.Width - 16f, spot.Y + _dive * CornerDistance * MathF.Min(1f, flight * 1.1f)), keeperPaint);

        var kicks = _shootout.KicksOf(_kicker).Count - (isFlying ? 1 : 0);
        var kicker = new Footballer(Side.Left, kicks % 4 + 1) { Charge = _turn == Turn.Ready ? MathF.Max(_power, 0.01f) : 0f, KickCooldown = _turn == Turn.Flight ? 0.2f : 0f };
        Stand(renderer, kicker, spot - new NVector2(24f, 0f), IsMyKick ? left : right);

        var ball = new Ball { Position = BallAt(spot, flight), Height = BallHeight(flight) };
        FigureArt.DrawBall(renderer, _view.ToScreen(ball.Position), ball, flight * 9f);

        if (_turn == Turn.Ready)
        {
            // Where the person points: the ball when kicking, the gloves when defending.
            var target = _view.ToScreen(new NVector2(pitch.Width - 4f, spot.Y + _aim * CornerDistance));
            var pulse = 12f + MathF.Sin(_seconds * 8f) * 3f;
            renderer.FillCircle(target, pulse, new Color(255, 226, 70) * 0.35f);
            renderer.FillCircle(target, 5f, new Color(255, 226, 70));
            if (IsMyKick)
            {
                DrawPower(renderer, _view.ToScreen(spot) + new Vector2(-50f, 28f));
            }
        }
    }

    /// <summary>Draws somebody at a place.</summary>
    private void Stand(Renderer renderer, Footballer player, NVector2 position, Color kit)
    {
        player.Position = position;
        FigureArt.DrawPlayer(renderer, _view.ToScreen(position), player, kit, _seconds);
    }

    /// <summary>From the spot to the corner; back from the gloves if it was saved.</summary>
    private NVector2 BallAt(NVector2 spot, float flight)
    {
        var depth = _outcome == PenaltyOutcome.Goal ? 22f : _outcome == PenaltyOutcome.Over ? 90f : -26f;
        var goal = new NVector2(Pitch.Dirt.Width + depth, spot.Y + (_turn == Turn.Ready ? 0 : _aim) * CornerDistance);
        var position = NVector2.Lerp(spot, goal, flight);
        return _turn == Turn.Outcome && _outcome == PenaltyOutcome.Saved ? position - new NVector2(MathF.Min(_clock, 0.7f) * 110f, 0f) : position;
    }

    /// <summary>Only the ones that go over the bar fly for real.</summary>
    private float BallHeight(float flight) => _turn == Turn.Ready ? 0f : _outcome == PenaltyOutcome.Over ? flight * 95f : MathF.Sin(flight * MathF.PI) * 16f;

    /// <summary>The strength, with the zone where it flies over the bar.</summary>
    private void DrawPower(Renderer renderer, Vector2 corner)
    {
        renderer.FillRect(corner.X - 2f, corner.Y - 2f, 104f, 12f, Color.Black * 0.7f);
        renderer.FillRect(corner.X + 100f * Shootout.OverPower, corner.Y, 100f * (1f - Shootout.OverPower), 8f, new Color(255, 60, 40) * 0.6f);
        renderer.FillRect(corner.X, corner.Y, 100f * _power, 8f, _power > Shootout.OverPower ? new Color(255, 60, 40) : _power < Shootout.WeakPower ? new Color(160, 160, 170) : new Color(255, 214, 90));
    }

    /// <summary>Tags and one dot per penalty.</summary>
    private void DrawBoard(Renderer renderer)
    {
        const float width = 560f;
        var left = 640f - width / 2f;
        renderer.FillRect(left, 8f, width, 84f, new Color(20, 22, 28));
        foreach (var side in new[] { Side.Left, Side.Right })
        {
            var team = side == Side.Left ? _mine : _rival;
            var kit = side == Side.Left ? _myKit : _rivalKit;
            var y = 14f + (int)side * 38f;
            renderer.FillRect(left + 6f, y, 90f, 34f, KitPaint.Of(kit));
            renderer.DrawTextCentered(renderer.UiFont, team.Initials, new Vector2(left + 51f, y + 17f), KitPaint.TextOver(kit), 0.8f);
            var kicks = _shootout.KicksOf(side);

            // The last one is only known when the ball arrives.
            var known = kicks.Count - (_turn == Turn.Flight && _kicker == side ? 1 : 0);
            var dots = Math.Max(Shootout.RegularKicks, kicks.Count);
            var step = MathF.Min(44f, 370f / dots);
            for (var i = 0; i < dots; i++)
            {
                var color = i >= known ? new Color(70, 74, 86) : kicks[i] == PenaltyOutcome.Goal ? new Color(90, 210, 110) : new Color(230, 70, 60);
                renderer.FillCircle(new Vector2(left + 126f + i * step, y + 17f), MathF.Min(12f, step * 0.4f), color);
            }

            var goals = kicks.Take(known).Count(outcome => outcome == PenaltyOutcome.Goal);
            renderer.DrawTextCentered(renderer.UiFont, $"{goals}", new Vector2(left + width - 28f, y + 17f), Color.White, 1f);
        }
    }

    /// <summary>What to do, or what happened.</summary>
    private void DrawTexts(Renderer renderer)
    {
        if (_turn == Turn.Ready)
        {
            renderer.FillRect(190f, 556f, 900f, 62f, Color.Black * 0.66f);
            var title = _shootout.IsSuddenDeath ? "shootout.sudden" : IsMyKick ? "shootout.kick" : "shootout.defend";
            renderer.DrawTextCentered(renderer.UiFont, Text.Get(title), new Vector2(640f, 573f), new Color(255, 214, 90), 0.8f);
            renderer.DrawTextCentered(renderer.UiFont, Services.Hint(IsMyKick ? "shootout.kick.help" : "shootout.defend.help"), new Vector2(640f, 601f), Color.White, 0.6f);
            return;
        }

        if (_turn == Turn.Outcome)
        {
            var key = _shootout.Winner is { } winner ? (winner == Side.Left ? "shootout.won" : "shootout.lost") : $"shootout.{_outcome}";
            var pop = 1f + MathF.Max(0f, 0.3f - _clock) * 2f;
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get(key), new Vector2(644f, 215f), Color.Black * 0.7f, pop);
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get(key), new Vector2(640f, 210f), new Color(255, 224, 80), pop);
        }
    }
}
