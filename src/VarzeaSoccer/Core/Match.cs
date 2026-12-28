using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core;

/// <summary>
/// The rules of a match. Pure C#: no drawing, no sound, no devices. Every step it asks both
/// teams for commands, moves everything, and publishes what happened on the event bus.
/// </summary>
/// <remarks>
/// All randomness comes from the seed, so the same seed with the same commands replays the
/// same match. That is what lets the tests simulate hundreds of matches.
/// </remarks>
public sealed class Match : IMatchView
{
    /// <summary>Pull of gravity on balls, boots and players, in units per second squared.</summary>
    public const float Gravity = 520f;

    private const float KickoffSeconds = 1.4f;
    private const float CelebrationSeconds = 3f;
    private const float HalfTimeSeconds = 2.5f;

    /// <summary>Rivals wait this far from the ball before a kickoff.</summary>
    private const float KickoffRadius = 95f;

    private const float RunSpeed = 196f;
    private const float KeeperSpeed = 180f;

    /// <summary>Speed kept with water up to the ankles, and how much harder it is for the ball.</summary>
    private const float WadingFactor = 0.68f;

    private const float WaterDrag = 4.5f;

    /// <summary>Whoever enters a puddle faster than this may slip.</summary>
    private const float SlipSpeed = 120f;

    private const double SlipChance = 0.1;
    private const float SlideSpeed = 400f;
    private const float SlideSeconds = 0.34f;

    /// <summary>
    /// After a slide, the whole team waits this long before the next one. With a rest for each
    /// player, changing player would be a way around it.
    /// </summary>
    public const float SlideRestSeconds = 4f;

    /// <summary>Fastest dive of a goalkeeper, how long it lasts, and the time to get up.</summary>
    internal const float DiveSpeed = 330f;

    private const float DiveSeconds = 0.36f;
    private const float DiveRecoverySeconds = 0.5f;

    /// <summary>A cut is short and faster than any run.</summary>
    private const float CutSpeed = 330f;

    private const float CutSeconds = 0.17f;
    private const float CutRestSeconds = 1f;

    /// <summary>Pressing twice by accident is not insisting.</summary>
    private const float CutForgivenessSeconds = 0.35f;

    /// <summary>Rivals this close believe a dribble, for this long; some of them sit down.</summary>
    private const float FoolDistance = 66f;

    private const float FooledSeconds = 0.5f;
    private const double SitDownChance = 0.18;

    /// <summary>A pass goes through if the button was pressed this long before it arrived.</summary>
    private const float DummyWindowSeconds = 0.4f;

    private const float DummyReach = 32f;

    /// <summary>With the ball in the hands of a goalkeeper, rivals are kept this far, pushed at this speed.</summary>
    private const float KeeperRespect = 88f;

    private const float KeeperPushSpeed = 330f;

    /// <summary>In front of their goal, keepers can take the ball from the feet of a rival.</summary>
    private const float KeeperArea = 170f;
    private const float MissedTackleSeconds = 1f;
    /// <summary>A cut this close to a slide beats it.</summary>
    private const float SlideDodgeDistance = 90f;

    private const float GoodTackleSeconds = 0.9f;

    /// <summary>Time to charge a full shot.</summary>
    private const float ChargeSeconds = 0.75f;

    /// <summary>Closer to the goal than this part of the pitch, only pointing backwards turns the aim assist off.</summary>
    private const float AimAssistReach = 0.45f;

    /// <summary>
    /// How much the aim assist stretches the vertical part of the stick: a light tilt already means
    /// the corner. Without it, almost every shot went to the hands of the goalkeeper.
    /// </summary>
    private const float CornerBoost = 2f;

    /// <summary>Above this charge the ball flies high: strong, but it may go over the bar.</summary>
    private const float SkyChargeLimit = 0.92f;

    /// <summary>
    /// From here to the limit the charge slows down to a fifth: a moment to let go of the strongest
    /// good shot before it becomes a balloon.
    /// </summary>
    private const float SweetCharge = 0.88f;

    private const float SweetPace = 0.2f;

    /// <summary>A loose ball faster than this knocks down whoever is in the way.</summary>
    private const float KnockdownSpeed = 640f;

    /// <summary>Fastest shot a goalkeeper can hold; faster ones are only pushed away.</summary>
    private const float HoldSpeed = 540f;

    /// <summary>How long an opponent must lean on the carrier to take the ball without sliding.</summary>
    private const float StealSeconds = 0.42f;

    /// <summary>Pressing the carrier on purpose takes the ball this much sooner.</summary>
    private const float MarkingFactor = 1.6f;

    /// <summary>A header pressed this early still meets the ball.</summary>
    private const float HeaderEarlySeconds = 0.32f;

    /// <summary>Heads reach a ball between these heights, and this far on the ground plane.</summary>
    private const float HeaderMinHeight = 12f;

    private const float HeaderMaxHeight = 64f;

    private const float HeaderReach = 40f;

    /// <summary>
    /// Speed of a pass when it arrives: faster than any player, so nobody runs after their own ball.
    /// </summary>
    private const float PassArrivalSpeed = 310f;

    /// <summary>A pass near a cow becomes a cow dribble within this distance.</summary>
    private const float CowDribbleDistance = 105f;

    private readonly IEventBus _events;
    private readonly ISquadController _leftController;
    private readonly ISquadController _rightController;
    private readonly Footballer[] _left;
    private readonly Footballer[] _right;
    private readonly PlayerCommand[] _leftCommands;
    private readonly PlayerCommand[] _rightCommands;
    private readonly List<Cow> _cows = new();
    private readonly Random _random;
    private Side _kickoffSide;
    private float _phaseSeconds;
    private float _pressure;
    private readonly float[] _slideRest = new float[2];
    private CowAttempt? _cowAttempt;
    private bool _shotOverPublished;
    private float _sockPhase;

    /// <summary>A ball sent past a cow, waiting to see if the player goes around the other side.</summary>
    private sealed class CowAttempt
    {
        public required Footballer Player { get; init; }

        public required Cow Cow { get; init; }

        public required Vector2 Direction { get; init; }

        public required int BallSide { get; init; }

        public int PlayerSide { get; set; }

        public float SecondsLeft { get; set; } = 3f;
    }

    /// <summary>Creates a match, ready for the first kickoff.</summary>
    /// <param name="rules">Rules and ground.</param>
    /// <param name="left">Controller of the left team.</param>
    /// <param name="right">Controller of the right team.</param>
    /// <param name="events">Receives everything that happens.</param>
    /// <param name="seed">Seed of all randomness.</param>
    public Match(MatchRules rules, ISquadController left, ISquadController right, IEventBus events, int seed)
    {
        Rules = rules;
        _leftController = left;
        _rightController = right;
        _events = events;
        _random = new Random(seed);
        _left = Enumerable.Range(0, rules.PlayersPerSide).Select(i => new Footballer(Side.Left, i)).ToArray();
        _right = Enumerable.Range(0, rules.PlayersPerSide).Select(i => new Footballer(Side.Right, i)).ToArray();
        _leftCommands = new PlayerCommand[rules.PlayersPerSide];
        _rightCommands = new PlayerCommand[rules.PlayersPerSide];
        Chaos = new ChaosDirector(this, _events, _random);
        SecondsLeft = rules.HalfSeconds;

        for (var i = 0; i < rules.Pitch.Cows; i++)
        {
            _cows.Add(new Cow
            {
                // Each one in her own part of the ground: they came for the grass, not for the company.
                Position = new Vector2(
                    rules.Pitch.Width * (0.4f + 0.2f * (float)_random.NextDouble() + (i + 1) / 2 * (i % 2 == 0 ? 0.24f : -0.24f)),
                    rules.Pitch.Height * (_random.Next(2) == 0 ? 0.24f : 0.76f)),
                LooksLeft = _random.Next(2) == 0,
            });
        }

        SetUpKickoff(Side.Left);
    }

    /// <inheritdoc />
    public MatchRules Rules { get; }

    /// <inheritdoc />
    public MatchPhase Phase { get; private set; }

    /// <inheritdoc />
    public Ball Ball { get; } = new();

    /// <inheritdoc />
    public Footballer? Carrier { get; private set; }

    /// <inheritdoc />
    public Footballer? Receiver { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<Cow> Cows => _cows;

    /// <inheritdoc />
    public Ambulance? Ambulance => Chaos.Ambulance;

    /// <summary>Gags, and the creatures they bring.</summary>
    public ChaosDirector Chaos { get; }

    /// <summary>Current half: 1 or 2, or 3 for the golden goal.</summary>
    public int Half { get; private set; } = 1;

    /// <summary>Seconds left in the half.</summary>
    public float SecondsLeft { get; private set; }

    /// <summary>Goals of the left team.</summary>
    public int LeftGoals { get; private set; }

    /// <summary>Goals of the right team.</summary>
    public int RightGoals { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<Footballer> Team(Side side) => side == Side.Left ? _left : _right;

    /// <summary>Seconds until a team can slide again.</summary>
    /// <param name="side">The team.</param>
    public float SlideRestOf(Side side) => _slideRest[(int)side];

    /// <summary>The cows, for the director to add and remove.</summary>
    internal List<Cow> CowList => _cows;

    /// <summary>Every player of both teams.</summary>
    internal IEnumerable<Footballer> Everybody => _left.Concat(_right);

    /// <summary>Advances the match by one fixed step (1/60 s in the game).</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Step(float deltaSeconds)
    {
        if (Phase == MatchPhase.Finished)
        {
            return;
        }

        _phaseSeconds -= deltaSeconds;
        for (var side = 0; side < _slideRest.Length; side++)
        {
            _slideRest[side] = MathF.Max(0f, _slideRest[side] - deltaSeconds);
        }

        foreach (var player in Everybody)
        {
            player.Tick(deltaSeconds);
        }

        switch (Phase)
        {
            case MatchPhase.Kickoff when _phaseSeconds <= 0f:
                StartPlay();
                break;
            case MatchPhase.Celebration when _phaseSeconds <= 0f && Half == 3:
                Finish();
                break;
            case MatchPhase.Celebration when _phaseSeconds <= 0f:
                SetUpKickoff(_kickoffSide);
                break;
            case MatchPhase.HalfTime when _phaseSeconds <= 0f:
                Half++;
                SecondsLeft = Half == 3 ? MatchRules.GoldenGoalSeconds : Rules.HalfSeconds;
                SetUpKickoff(Half == 2 || _random.Next(2) == 0 ? Side.Right : Side.Left);
                break;
        }

        if (Phase is MatchPhase.Playing)
        {
            Play(deltaSeconds);
        }
        else if (Phase is MatchPhase.Celebration or MatchPhase.HalfTime)
        {
            // Nobody obeys anybody now, but whoever is flying still has to land.
            foreach (var player in Everybody)
            {
                MoveBody(player, PlayerCommand.Idle, deltaSeconds);
            }

            MoveLooseBall(deltaSeconds, canScore: false);
            Chaos.MoveCreatures(deltaSeconds);
        }
    }

    /// <summary>Ends the match at once with a result (debug keys and tests).</summary>
    /// <param name="left">Goals of the left team.</param>
    /// <param name="right">Goals of the right team.</param>
    public void ForceResult(int left, int right)
    {
        LeftGoals = left;
        RightGoals = right;
        Finish();
    }

    /// <summary>Sends a player flying.</summary>
    /// <param name="player">The victim; ignored if they are already down or just got up.</param>
    /// <param name="push">Velocity of the flight.</param>
    /// <param name="cause">What hit them.</param>
    /// <returns>True if they fell.</returns>
    internal bool KnockDown(Footballer player, Vector2 push, FallCause cause)
    {
        if (player.State is BodyState.Tumbling or BodyState.Down || player.Immunity > 0f)
        {
            return false;
        }

        if (Carrier == player)
        {
            LoseBall(push * 0.6f, climb: 90f);
        }

        player.State = BodyState.Tumbling;
        player.Velocity = push;
        player.Climb = 185f;
        player.Charge = 0f;
        _events.Publish(new PlayerFell(player, cause));
        return true;
    }

    /// <summary>Takes the ball from whoever has it and lets it roll.</summary>
    /// <param name="velocity">New velocity of the ball.</param>
    /// <param name="climb">Upward speed.</param>
    internal void LoseBall(Vector2 velocity, float climb = 0f)
    {
        if (Carrier is not null)
        {
            Carrier.KickCooldown = 0.35f;
            Carrier.Charge = 0f;
        }

        Carrier = null;
        Receiver = null;
        Ball.Velocity = velocity;
        Ball.Climb = climb;
        Ball.IsShot = false;
        Ball.IsLofted = false;
    }

    /// <summary>Gives the ball to a player (kickoffs, interceptions and tests).</summary>
    /// <param name="player">New carrier.</param>
    internal void GiveBall(Footballer player)
    {
        // The dribble must be judged before the attempt is forgotten.
        FinishCowDribble(player);
        Carrier = player;
        Receiver = null;
        Ball.LastTouch = player.Side;
        Ball.LastKicker = player;
        Ball.IsShot = false;
        Ball.IsLofted = false;
        Ball.Height = 0f;
        Ball.Climb = 0f;
        _pressure = 0f;
        _shotOverPublished = false;
        player.Charge = 0f;
    }

    /// <summary>Skips the wait before a kickoff (tests).</summary>
    internal void StartPlay()
    {
        Phase = MatchPhase.Playing;
        GiveBall(Team(_kickoffSide)[^1]);
        _events.Publish(new KickedOff(_kickoffSide));
    }

    /// <summary>One step with the ball rolling.</summary>
    private void Play(float deltaSeconds)
    {
        _leftController.Decide(this, Side.Left, deltaSeconds, _leftCommands);
        _rightController.Decide(this, Side.Right, deltaSeconds, _rightCommands);

        for (var i = 0; i < Rules.PlayersPerSide; i++)
        {
            Control(_left[i], _leftCommands[i], deltaSeconds);
            Control(_right[i], _rightCommands[i], deltaSeconds);
        }

        SeparateBodies();
        GuardKeeper(deltaSeconds);
        Tackle();
        Press(deltaSeconds);
        FollowCowAttempt(deltaSeconds);
        Chaos.Update(deltaSeconds);

        if (Carrier is not null)
        {
            HoldBall(Carrier, deltaSeconds);
        }
        else if (!Chaos.IsDogCarrying)
        {
            LetThrough();
            MoveLooseBall(deltaSeconds, canScore: true);
            if (Phase == MatchPhase.Playing)
            {
                ReachForBall();
            }
        }

        SecondsLeft -= deltaSeconds;
        if (SecondsLeft <= 0f && Phase == MatchPhase.Playing)
        {
            EndHalf();
        }
    }

    /// <summary>Applies one command to one player: movement, pass, shot or slide.</summary>
    private void Control(Footballer player, PlayerCommand command, float deltaSeconds)
    {
        MoveBody(player, command, deltaSeconds);

        var pressedShoot = command.ShootHeld && !player.ShootWasHeld;
        player.ShootWasHeld = command.ShootHeld;
        player.IsMarking = command.Mark;
        if (!player.CanPlay)
        {
            player.Charge = 0f;
            return;
        }

        if (Carrier != player)
        {
            player.Charge = 0f;
            if (player.IsKeeper)
            {
                if (command.Slide)
                {
                    StartDive(player, command.Move);
                }

                return;
            }

            if (command.Dummy && Receiver == player && Carrier is null && !Ball.IsLofted)
            {
                player.DummySeconds = DummyWindowSeconds;
            }

            if (command.Slide && player.FooledSeconds <= 0f && SlideRestOf(player.Side) <= 0f)
            {
                StartSlide(player, command.Move);
            }
            else
            {
                Head(player, command, pressedShoot, deltaSeconds);
            }

            return;
        }

        if (command.Cut && !player.IsKeeper)
        {
            Cut(player, command.Move);
        }
        else if (command.Pass)
        {
            PassOrDribbleCow(player, command);
        }
        else if (command.Cross)
        {
            Cross(player, command);
        }
        else if (command.ShootHeld)
        {
            var pace = player.Charge is > SweetCharge and < SkyChargeLimit ? SweetPace : 1f;
            player.Charge = MathF.Min(1f, player.Charge + pace * deltaSeconds / ChargeSeconds);
        }
        else if (player.Charge > 0f)
        {
            Shoot(player, command);
        }
    }

    /// <summary>Runs, slides, flies or lies down, depending on the state of the body.</summary>
    private void MoveBody(Footballer player, PlayerCommand command, float deltaSeconds)
    {
        switch (player.State)
        {
            case BodyState.Standing:
                Run(player, command, deltaSeconds);
                break;

            case BodyState.Sliding:
                player.Position += player.Velocity * deltaSeconds;
                if (player.StateSeconds <= 0f)
                {
                    player.State = BodyState.Down;
                    player.StateSeconds = player.IsKeeper ? DiveRecoverySeconds : player.SlideWorked ? GoodTackleSeconds : MissedTackleSeconds;
                    if (!player.SlideWorked && !player.IsKeeper)
                    {
                        _events.Publish(new TackleMissed(player));
                    }
                }

                break;

            case BodyState.Tumbling:
                player.Climb -= Gravity * deltaSeconds;
                player.Height += player.Climb * deltaSeconds;
                player.Position += player.Velocity * deltaSeconds;
                if (player.Height <= 0f)
                {
                    player.Height = 0f;
                    player.State = BodyState.Down;
                    player.StateSeconds = 0.5f;
                }

                break;

            default:
                // Sliding on the face: exponential friction does not depend on the step size.
                player.Velocity *= MathF.Exp(-7f * deltaSeconds);
                player.Position += player.Velocity * deltaSeconds;
                if (player.StateSeconds <= 0f)
                {
                    player.State = BodyState.Standing;
                    player.Immunity = 0.8f;
                }

                break;
        }

        player.Position = Rules.Pitch.Clamp(player.Position, Footballer.Radius);
    }

    /// <summary>Accelerates towards the commanded direction.</summary>
    private void Run(Footballer player, PlayerCommand command, float deltaSeconds)
    {
        if (player.CutSeconds > 0f)
        {
            player.Velocity = player.CutVelocity;
            player.Position += player.Velocity * deltaSeconds;
            return;
        }

        // Whoever believed a dribble keeps going to where the ball is not.
        // And nobody argues with bees.
        var move = player.StungSeconds > 0f ? player.PanicMove : player.FooledSeconds > 0f ? player.Facing * 0.7f : command.Move;
        if (move.LengthSquared() > 1f)
        {
            move = Vector2.Normalize(move);
        }

        var speed = (player.IsKeeper ? KeeperSpeed : RunSpeed) * BodyOf(player.Side);
        if (Carrier == player)
        {
            // Nobody runs as fast with a ball as without it, and charging a shot takes balance.
            speed *= player.Charge > 0f ? 0.6f : 0.9f;
        }

        speed *= player.BootlessSeconds > 0f ? 0.72f : 1f;
        speed *= player.WrappedSeconds > 0f ? 0.55f : 1f;
        speed *= player.StungSeconds > 0f ? 1.15f : 1f;
        speed *= player.BittenSeconds > 0f ? 0.65f : 1f;
        speed *= player.SnackSeconds > 0f ? 0f : 1f;
        speed *= player.BoostSeconds > 0f ? 1.3f : 1f;
        speed *= player.PhoneSeconds > 0f ? 0f : 1f;
        speed *= player.IsWet ? WadingFactor : 1f;

        player.Velocity = Vector2.Lerp(player.Velocity, move * speed, 1f - MathF.Exp(-11f * deltaSeconds));
        player.Position += player.Velocity * deltaSeconds;
        Wade(player);
        if (move.LengthSquared() > 0.02f)
        {
            player.Facing = Vector2.Normalize(move);
        }
    }

    /// <summary>Throws a player to the ground, feet first.</summary>
    private void StartSlide(Footballer player, Vector2 direction)
    {
        if (direction.LengthSquared() > 0.02f)
        {
            player.Facing = Vector2.Normalize(direction);
        }

        _slideRest[(int)player.Side] = SlideRestSeconds;
        player.State = BodyState.Sliding;
        player.StateSeconds = SlideSeconds;
        player.SlideWorked = false;
        player.IsBeaten = false;
        player.Velocity = player.Facing * SlideSpeed;
    }

    /// <summary>Throws a goalkeeper to one side. The length of the move is the strength of the dive.</summary>
    private static void StartDive(Footballer keeper, Vector2 move)
    {
        keeper.State = BodyState.Sliding;
        keeper.StateSeconds = DiveSeconds;
        keeper.SlideWorked = false;
        keeper.Velocity = (move.LengthSquared() > 1f ? Vector2.Normalize(move) : move) * DiveSpeed;
    }

    /// <summary>Checks what every slide hit. There are no fouls: from any side is fair.</summary>
    private void Tackle()
    {
        foreach (var slider in Everybody)
        {
            if (slider.State != BodyState.Sliding || slider.IsKeeper)
            {
                continue;
            }

            foreach (var victim in Team(slider.Side.Opponent()))
            {
                if (victim.CutSeconds > 0f && Vector2.Distance(slider.Position, victim.Position) < SlideDodgeDistance)
                {
                    slider.IsBeaten = true;
                }

                if (victim.IsKeeper || slider.IsBeaten || Vector2.Distance(slider.Position, victim.Position) > Footballer.Radius * 2f + 6f)
                {
                    continue;
                }

                var hadBall = Carrier == victim;
                if (KnockDown(victim, slider.Facing * 150f, FallCause.Tackle))
                {
                    slider.SlideWorked = true;
                    if (hadBall)
                    {
                        // The ball follows the tackle, so the tackler's team tends to get it.
                        LoseBall(ClearanceOf(slider) * 190f, climb: 70f);
                    }
                }
            }

            if (!slider.IsBeaten && Carrier is null && !Chaos.IsDogCarrying && Ball.Height < 25f && slider.KickCooldown <= 0f
                && Vector2.Distance(slider.Position, Ball.Position) < Footballer.Radius + Ball.Radius + 6f)
            {
                slider.SlideWorked = true;
                slider.KickCooldown = 0.4f;
                if (Ball.Kind == BallKind.Watermelon)
                {
                    Chaos.ExplodeWatermelon(slider);
                    continue;
                }

                Ball.LastTouch = slider.Side;
                Ball.LastKicker = slider;
                LoseBall(ClearanceOf(slider) * 420f, climb: 60f);
                _events.Publish(new BallKicked(slider, 0.4f, IsShot: false));
            }
        }
    }

    /// <summary>
    /// Where a slide sends the ball: ahead, unless ahead is their own goal. Then it goes to the
    /// closest side, as any defender would swear was the idea.
    /// </summary>
    private Vector2 ClearanceOf(Footballer slider)
    {
        var attack = slider.Side.Attack();
        if (slider.Facing.X * attack >= -0.2f)
        {
            return slider.Facing;
        }

        var side = slider.Position.Y < Rules.Pitch.Height / 2f ? -1f : 1f;
        return Vector2.Normalize(new Vector2(attack * 0.35f, side));
    }

    /// <summary>An opponent who leans on the carrier long enough takes the ball.</summary>
    private void Press(float deltaSeconds)
    {
        if (Carrier is null || Carrier.IsKeeper || Carrier.CutSeconds > 0f)
        {
            _pressure = 0f;
            return;
        }

        var thief = Team(Carrier.Side.Opponent())
            .Where(player => player.CanPlay && player.KickCooldown <= 0f && player.FooledSeconds <= 0f)
            .Where(player => !player.IsKeeper || (player.PhoneSeconds <= 0f && Vector2.Distance(player.Position, Rules.Pitch.GoalOf(player.Side)) < KeeperArea))
            .Where(player => Vector2.Distance(player.Position, Ball.Position) < Footballer.Radius + Ball.Radius + 5f)
            .MinBy(player => Vector2.DistanceSquared(player.Position, Ball.Position));

        if (thief is null)
        {
            _pressure = MathF.Max(0f, _pressure - deltaSeconds);
            return;
        }

        _pressure += deltaSeconds * (thief.IsMarking ? MarkingFactor : 1f);
        if (_pressure >= StealSeconds)
        {
            Carrier.KickCooldown = 0.6f;
            GiveBall(thief);
        }
    }

    /// <summary>Keeps bodies from overlapping. Cows do not move; players do.</summary>
    private void SeparateBodies()
    {
        var everybody = Everybody.Where(player => player.State != BodyState.Tumbling).ToArray();
        for (var i = 0; i < everybody.Length; i++)
        {
            for (var j = i + 1; j < everybody.Length; j++)
            {
                var delta = everybody[j].Position - everybody[i].Position;
                var overlap = Footballer.Radius * 1.8f - delta.Length();
                if (overlap > 0f)
                {
                    var push = SafeNormalize(delta, Vector2.UnitY) * (overlap / 2f);
                    everybody[i].Position = Rules.Pitch.Clamp(everybody[i].Position - push, Footballer.Radius);
                    everybody[j].Position = Rules.Pitch.Clamp(everybody[j].Position + push, Footballer.Radius);
                }
            }

            foreach (var cow in _cows)
            {
                var delta = everybody[i].Position - cow.Position;
                var overlap = Footballer.Radius + Cow.Radius - delta.Length();
                if (overlap <= 0f)
                {
                    continue;
                }

                var away = SafeNormalize(delta, Vector2.UnitY);
                if (cow.IsRunning || everybody[i].State == BodyState.Sliding)
                {
                    // Being run over, or sliding into half a ton of indifference.
                    everybody[i].State = BodyState.Standing;
                    KnockDown(everybody[i], away * 210f + cow.Velocity * 0.4f, FallCause.Cow);
                }

                everybody[i].Position = Rules.Pitch.Clamp(everybody[i].Position + away * overlap, Footballer.Radius);
            }
        }
    }

    /// <summary>
    /// There are no fouls, but there are limits: nobody touches a goalkeeper who holds the ball.
    /// </summary>
    private void GuardKeeper(float deltaSeconds)
    {
        if (Carrier is not { IsKeeper: true } keeper)
        {
            return;
        }

        foreach (var rival in Team(keeper.Side.Opponent()))
        {
            var delta = rival.Position - keeper.Position;
            var overlap = KeeperRespect - delta.Length();
            if (overlap > 0f)
            {
                var away = SafeNormalize(delta + new Vector2(keeper.Side.Attack() * 20f, 0f), new Vector2(keeper.Side.Attack(), 0f));
                rival.Position = Rules.Pitch.Clamp(rival.Position + away * MathF.Min(overlap, KeeperPushSpeed * deltaSeconds), Footballer.Radius);
            }
        }
    }

    /// <summary>Keeps the ball in front of its carrier.</summary>
    private void HoldBall(Footballer carrier, float deltaSeconds)
    {
        var feet = carrier.Position + carrier.Facing * (Footballer.Radius + 5f);
        var goal = Rules.Pitch.GoalOf(carrier.Side.Opponent());
        if ((feet.X - goal.X) * carrier.Side.Attack() > 0f && Rules.Pitch.IsInMouth(feet.Y, Ball.Radius))
        {
            // Ball and all. The own goal does not count: there, the line is a wall.
            LoseBall(new Vector2(carrier.Side.Attack() * 160f, 0f));
            Ball.Position = feet;
            Score(carrier.Side);
            return;
        }

        var target = Rules.Pitch.Clamp(feet, Ball.Radius);
        Ball.Position = Vector2.Lerp(Ball.Position, target, 1f - MathF.Exp(-28f * deltaSeconds));
        Ball.Velocity = carrier.Velocity;
        Ball.Height = 0f;
    }

    /// <summary>A pass, or the ball sent past a cow when one is right ahead.</summary>
    private void PassOrDribbleCow(Footballer player, PlayerCommand command)
    {
        if (player.IsKeeper)
        {
            // Over the heads of whoever is waiting in front.
            Cross(player, command);
            return;
        }

        var aim = command.AimAt is { } point
            ? SafeNormalize(point - player.Position, player.Facing)
            : SafeNormalize(command.Move, player.Facing);

        if (!player.IsKeeper && command.AimAt is null && CowAhead(player, aim) is { } cow)
        {
            StartCowDribble(player, cow, aim);
            return;
        }

        var mate = command.AimAt is null ? BestReceiver(player, aim) : ClosestMate(player, command.AimAt.Value);
        var target = command.AimAt ?? (mate is null ? player.Position + aim * 260f : Meet(mate));
        var distance = Vector2.Distance(Ball.Position, target);

        // With exponential drag, a rolling ball loses drag units of speed per unit of distance. So
        // the speed at the end plus drag x distance is the speed it must leave with.
        var speed = PassSpeed(distance);
        var direction = SafeNormalize(target - Ball.Position, aim);
        Kick(player, direction * speed, climb: distance > 380f ? 150f : 0f, isShot: false, power: 0.25f);
        Receiver = mate;
    }

    /// <summary>
    /// A short burst to one side, with the ball. Rivals at hand go the other way. Insisting
    /// before the rest is over ends on the ground.
    /// </summary>
    private void Cut(Footballer player, Vector2 stick)
    {
        if (player.CutCooldown > 0f)
        {
            if (player.CutCooldown < CutRestSeconds - CutForgivenessSeconds)
            {
                KnockDown(player, player.Facing * 120f, FallCause.OwnBall);
            }

            return;
        }

        var direction = CutDirection(player, stick);
        player.Charge = 0f;
        player.CutSeconds = CutSeconds;
        player.CutCooldown = CutRestSeconds;
        player.CutVelocity = direction * CutSpeed;
        player.Facing = direction;
        _pressure = 0f;

        _events.Publish(new BallCut(player, Fool(player, canSitDown: true)));
    }

    /// <summary>
    /// Across the run and a little ahead. A diagonal stick chooses the side; otherwise it is
    /// the one with more room.
    /// </summary>
    private Vector2 CutDirection(Footballer player, Vector2 stick)
    {
        var run = SafeNormalize(stick, player.Facing);
        var isVertical = MathF.Abs(run.X) < 0.35f;
        var ahead = isVertical ? new Vector2(0f, MathF.Sign(run.Y)) : new Vector2(MathF.Sign(run.X), 0f);
        var across = isVertical ? Vector2.UnitX : Vector2.UnitY;
        var side = !isVertical && MathF.Abs(run.Y) > 0.35f
            ? MathF.Sign(run.Y)
            : RoomAt(player.Position + across * 60f) >= RoomAt(player.Position - across * 60f) ? 1f : -1f;
        return Vector2.Normalize(across * side + ahead * 0.45f);

        // Distance to the closest rival, or to nothing at all outside the fences.
        float RoomAt(Vector2 point) => Rules.Pitch.Clamp(point, Footballer.Radius) != point
            ? 0f
            : Team(player.Side.Opponent()).Min(rival => Vector2.Distance(rival.Position, point));
    }

    /// <summary>Sends the rivals near a dribble to the wrong place.</summary>
    /// <returns>How many believed it.</returns>
    private int Fool(Footballer artist, bool canSitDown)
    {
        var count = 0;
        foreach (var rival in Team(artist.Side.Opponent()))
        {
            if (rival.IsKeeper || !rival.CanPlay || Vector2.Distance(rival.Position, artist.Position) > FoolDistance)
            {
                continue;
            }

            count++;
            rival.FooledSeconds = FooledSeconds;
            if (canSitDown && _random.NextDouble() < SitDownChance)
            {
                KnockDown(rival, rival.Facing * 90f, FallCause.Cut);
            }
        }

        return count;
    }

    /// <summary>A pass reaches somebody who asked to let it go: it goes on to the next teammate.</summary>
    private void LetThrough()
    {
        if (Receiver is not { DummySeconds: > 0f, CanPlay: true } player || Ball.LastTouch != player.Side
            || Vector2.Distance(player.Position, Ball.Position) > DummyReach)
        {
            return;
        }

        player.DummySeconds = 0f;
        player.DummyPoseSeconds = 0.35f;
        player.KickCooldown = 0.6f;
        var next = BestReceiver(player, SafeNormalize(Ball.Velocity, player.Facing));
        if (next is not null)
        {
            // The same ball with a little destiny: it bends to the teammate and has the legs to get there.
            var target = Meet(next);
            Ball.Velocity = SafeNormalize(target - Ball.Position, player.Facing) * PassSpeed(Vector2.Distance(Ball.Position, target));
        }

        Receiver = next;
        Fool(player, canSitDown: false);
        _events.Publish(new DummyPlayed(player, next));
    }

    /// <summary>How the strength of a team changes its legs and shots.</summary>
    private float BodyOf(Side side) => TeamStrength.Body(side == Side.Left ? Rules.LeftStrength : Rules.RightStrength);

    /// <summary>Speed of a pass when it leaves the foot.</summary>
    private float PassSpeed(float distance) => Math.Clamp(distance * CurrentDrag() + PassArrivalSpeed, 380f, 780f);

    /// <summary>Where a running teammate will be when the pass gets there.</summary>
    private Vector2 Meet(Footballer mate)
    {
        // The flight depends on the place and the place on the flight: a few rounds settle both.
        var target = mate.Position;
        for (var i = 0; i < 3; i++)
        {
            var distance = Vector2.Distance(Ball.Position, target);
            var flight = distance / ((PassSpeed(distance) + PassArrivalSpeed) / 2f);
            target = Rules.Pitch.Clamp(mate.Position + mate.Velocity * flight, 30f);
        }

        return target;
    }

    /// <summary>Shoots at the goal, or straight ahead when the player is not looking at it.</summary>
    private void Shoot(Footballer player, PlayerCommand command)
    {
        var power = player.Charge;
        var climb = power > SkyChargeLimit ? 290f : power > 0.4f ? (power - 0.4f) * 190f : 0f;
        Kick(player, AimAtGoal(player, command) * (430f + 430f * power) * BodyOf(player.Side), climb, isShot: true, power);
    }

    /// <summary>
    /// A high ball. Near the end of the pitch it looks for a teammate in front of the goal;
    /// elsewhere it is a long pass in the direction of the stick.
    /// </summary>
    private void Cross(Footballer player, PlayerCommand command)
    {
        var pitch = Rules.Pitch;
        var goal = pitch.GoalOf(player.Side.Opponent());
        var aim = SafeNormalize(command.Move, player.Facing);
        var isNearEnd = MathF.Abs(goal.X - player.Position.X) < pitch.Width * 0.4f;

        Footballer? mate;
        Vector2 target;
        if (command.AimAt is { } point)
        {
            mate = ClosestMate(player, point);
            target = point;
        }
        else if (isNearEnd)
        {
            mate = Team(player.Side)
                .Where(other => other != player && !other.IsKeeper && other.CanPlay && Vector2.Distance(other.Position, goal) < 360f)
                .MinBy(other => Vector2.DistanceSquared(other.Position, goal));
            target = mate is null
                ? goal - new Vector2(player.Side.Attack() * 120f, 0f)
                : mate.Position + mate.Velocity * 0.5f + SafeNormalize(goal - mate.Position, aim) * 14f;
        }
        else
        {
            mate = BestReceiver(player, aim);
            target = mate is null ? player.Position + aim * 400f : mate.Position + mate.Velocity * 0.7f + aim * 14f;
        }

        // The time of flight decides the arc: g * t / 2 is the upward speed that lands after t.
        target = pitch.Clamp(target, 30f);
        var delta = target - Ball.Position;
        var flight = Math.Clamp(delta.Length() / 420f, 0.95f, 1.4f);
        Kick(player, delta / flight, Gravity * flight / 2f, isShot: false, power: 0.5f);
        Ball.IsLofted = true;
        Receiver = mate;
    }

    /// <summary>
    /// Heads a high ball. The press opens a short window; if the ball does not arrive while it
    /// is open, the player heads the wind.
    /// </summary>
    private void Head(Footballer player, PlayerCommand command, bool pressed, float deltaSeconds)
    {
        var distance = Vector2.Distance(player.Position, Ball.Position);
        var isHighBall = Carrier is null && !Chaos.IsDogCarrying && Ball.Height > HeaderMinHeight;
        if (pressed && isHighBall && distance < 190f && player.KickCooldown <= 0f)
        {
            player.HeaderSeconds = HeaderEarlySeconds;
            player.HeaderAim = command.AimAt;
        }

        if (player.HeaderSeconds <= 0f)
        {
            return;
        }

        if (isHighBall && Ball.Height < HeaderMaxHeight && distance < HeaderReach)
        {
            player.HeaderSeconds = 0f;
            player.JumpSeconds = 0.35f;
            _events.Publish(new BallHeaded(player));
            Kick(player, AimAtGoal(player, command with { AimAt = player.HeaderAim }) * 570f * BodyOf(player.Side), climb: 30f, isShot: true, power: 0.5f);
            return;
        }

        player.HeaderSeconds -= deltaSeconds;
        if (player.HeaderSeconds <= 0f && Carrier is null)
        {
            KnockDown(player, player.Facing * 110f, FallCause.Air);
        }
    }

    /// <summary>Direction of a shot or header: at the goal, or straight ahead when not looking at it.</summary>
    private Vector2 AimAtGoal(Footballer player, PlayerCommand command)
    {
        var goal = Rules.Pitch.GoalOf(player.Side.Opponent());
        var aim = SafeNormalize(command.Move, player.Facing);
        var toGoal = SafeNormalize(goal - Ball.Position, aim);

        if (command.AimAt is { } point)
        {
            return SafeNormalize(point - Ball.Position, aim);
        }

        // Next to the goal, a stick almost vertical means "the corner"; far from it, "out there".
        var isNear = MathF.Abs(goal.X - Ball.Position.X) < Rules.Pitch.Width * AimAssistReach;
        if (Vector2.Dot(aim, toGoal) > (isNear ? -0.35f : 0.3f))
        {
            // Aim assist: the vertical part of the stick chooses the corner.
            var corner = command.Move.LengthSquared() > 0.02f ? Math.Clamp(aim.Y * CornerBoost, -1f, 1f) : 0f;
            var target = goal + new Vector2(0f, corner * (Rules.Pitch.GoalWidth / 2f - Ball.Radius * 2f));
            return SafeNormalize(target - Ball.Position, aim);
        }

        return aim;
    }

    /// <summary>Releases the ball with a velocity.</summary>
    private void Kick(Footballer player, Vector2 velocity, float climb, bool isShot, float power)
    {
        if (Ball.Kind == BallKind.Watermelon)
        {
            Chaos.ExplodeWatermelon(player);
            player.KickCooldown = 0.5f;
            return;
        }

        LoseBall(velocity, climb);
        player.KickCooldown = 0.3f;
        Ball.LastTouch = player.Side;
        Ball.LastKicker = player;
        Ball.IsShot = isShot;
        _events.Publish(new BallKicked(player, power, isShot));
        Chaos.OnKick(player, velocity);
    }

    /// <summary>Teammate that best matches a direction, or null.</summary>
    private Footballer? BestReceiver(Footballer player, Vector2 aim)
    {
        Footballer? best = null;
        var bestScore = float.MinValue;
        foreach (var mate in Team(player.Side))
        {
            var delta = mate.Position - player.Position;
            var distance = delta.Length();
            if (mate == player || mate.IsKeeper || !mate.CanPlay || distance < 40f)
            {
                continue;
            }

            var alignment = Vector2.Dot(delta / distance, aim);

            // Between two teammates in the same direction, the free one: a rival on the way costs a lot.
            var room = Team(player.Side.Opponent()).Where(rival => rival.CanPlay).Min(rival => DistanceToSegment(rival.Position, player.Position, mate.Position));
            var score = alignment - distance / 1400f - 0.35f * (1f - MathF.Min(room / 45f, 1f));
            if (alignment > 0.45f && score > bestScore)
            {
                bestScore = score;
                best = mate;
            }
        }

        return best;
    }

    /// <summary>Teammate closest to a point.</summary>
    private Footballer? ClosestMate(Footballer player, Vector2 point) => Team(player.Side)
        .Where(mate => mate != player)
        .MinBy(mate => Vector2.DistanceSquared(mate.Position, point));

    /// <summary>A standing cow right in front of a player, or null.</summary>
    private Cow? CowAhead(Footballer player, Vector2 aim) => _cows
        .Where(cow => !cow.IsRunning)
        .Where(cow => Vector2.Distance(cow.Position, player.Position) < CowDribbleDistance)
        .FirstOrDefault(cow => Vector2.Dot(SafeNormalize(cow.Position - player.Position, aim), aim) > 0.62f);

    /// <summary>
    /// Sends the ball along one side of the cow. The player has to run around the other one:
    /// see <see cref="FollowCowAttempt"/>.
    /// </summary>
    private void StartCowDribble(Footballer player, Cow cow, Vector2 aim)
    {
        var direction = SafeNormalize(cow.Position - player.Position, aim);
        var across = new Vector2(-direction.Y, direction.X);

        // The ball goes to the side the player is aiming at, unless a fence is in the way.
        var side = Cross(direction, aim) >= 0f ? 1 : -1;
        var gap = Cow.Radius + Ball.Radius + 9f;
        var beside = cow.Position + across * side * gap;
        if (beside.Y < Ball.Radius || beside.Y > Rules.Pitch.Height - Ball.Radius)
        {
            side = -side;
            beside = cow.Position + across * side * gap;
        }

        var toBeside = beside - Ball.Position;
        var speed = MathF.Max(200f, (toBeside.Length() + 75f) * CurrentDrag() + 40f);
        Kick(player, SafeNormalize(toBeside, direction) * speed, climb: 0f, isShot: false, power: 0.1f);
        _cowAttempt = new CowAttempt { Player = player, Cow = cow, Direction = direction, BallSide = side };
    }

    /// <summary>Remembers on which side the player passed the cow.</summary>
    private void FollowCowAttempt(float deltaSeconds)
    {
        if (_cowAttempt is not { } attempt)
        {
            return;
        }

        attempt.SecondsLeft -= deltaSeconds;
        if (attempt.SecondsLeft <= 0f)
        {
            _cowAttempt = null;
            return;
        }

        var relative = attempt.Player.Position - attempt.Cow.Position;
        if (attempt.PlayerSide == 0 && Vector2.Dot(relative, attempt.Direction) >= 0f)
        {
            attempt.PlayerSide = Cross(attempt.Direction, relative) >= 0f ? 1 : -1;
        }
    }

    /// <summary>Judges the attempt when somebody gets the ball.</summary>
    private void FinishCowDribble(Footballer player)
    {
        if (_cowAttempt is not { } attempt)
        {
            return;
        }

        // One try per kick: an interception, or taking the ball back before the cow, ends it.
        _cowAttempt = null;
        if (attempt.Player == player && attempt.PlayerSide == -attempt.BallSide)
        {
            player.BoostSeconds = 2.5f;
            attempt.Cow.OffendedSeconds = 4f;
            _events.Publish(new CowDribbled(player, attempt.Cow));
        }
    }

    /// <summary>Water slows everybody down, and the first step into it is the dangerous one.</summary>
    private void Wade(Footballer player)
    {
        var wasWet = player.IsWet;
        player.IsWet = Rules.Pitch.IsWet(player.Position);
        if (player.IsWet && !wasWet && !player.IsKeeper && player.Velocity.Length() > SlipSpeed && _random.NextDouble() < SlipChance)
        {
            KnockDown(player, player.Velocity * 0.9f, FallCause.Mud);
        }
    }

    /// <summary>Moves a free ball in small steps, so a hard shot cannot jump over anything.</summary>
    private void MoveLooseBall(float deltaSeconds, bool canScore)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(Ball.Speed * deltaSeconds / (Ball.Radius * 0.75f)));
        var step = deltaSeconds / steps;
        for (var i = 0; i < steps; i++)
        {
            Ball.Position += Ball.Velocity * step;
            if (Ball.Height > 0f || Ball.Climb > 0f)
            {
                Ball.Climb -= Gravity * step;
                Ball.Height += Ball.Climb * step;
                if (Ball.Height <= 0f)
                {
                    Ball.Height = 0f;
                    Ball.IsLofted = false;
                    var bounce = Ball.Kind == BallKind.Football ? 0.55f : 0.25f;
                    Ball.Climb = Ball.Climb < -70f ? -Ball.Climb * bounce : 0f;
                }
            }
            else
            {
                Ball.Velocity *= MathF.Exp(-(Rules.Pitch.IsWet(Ball.Position) ? WaterDrag : CurrentDrag()) * step);
                if (Ball.Kind == BallKind.Sock)
                {
                    // It is not round, so it swerves to one side and then to the other.
                    _sockPhase += step * 5f;
                    Ball.Velocity = Rotate(Ball.Velocity, MathF.Sin(_sockPhase) * 1.1f * step);
                }
            }

            if (HitFences(canScore))
            {
                return;
            }

            // A cross that is still climbing is already above everybody, cows included.
            if (Ball is { IsLofted: true, Climb: > 0f })
            {
                continue;
            }

            HitCows();
            if (canScore && HitPlayers())
            {
                return;
            }
        }

        if (Ball.Speed < 6f)
        {
            Ball.Velocity = Vector2.Zero;
        }
    }

    /// <summary>Drag of the ground for what is being kicked.</summary>
    private float CurrentDrag() => Rules.Pitch.Drag * (Ball.Kind == BallKind.Football ? 1f : 1.3f);

    /// <summary>Fences return the ball: no throw-ins, no corners. The mouths of the goals do not.</summary>
    /// <returns>True if it was a goal.</returns>
    private bool HitFences(bool canScore)
    {
        var pitch = Rules.Pitch;
        var position = Ball.Position;
        var velocity = Ball.Velocity;
        var bounce = Ball.Kind == BallKind.Football ? pitch.Bounce : 0.45f;

        if (position.Y < Ball.Radius || position.Y > pitch.Height - Ball.Radius)
        {
            BounceSound(MathF.Abs(velocity.Y));
            velocity.Y = position.Y < Ball.Radius ? MathF.Abs(velocity.Y) * bounce : -MathF.Abs(velocity.Y) * bounce;
            position.Y = Math.Clamp(position.Y, Ball.Radius, pitch.Height - Ball.Radius);
        }

        var isPastLine = position.X < Ball.Radius || position.X > pitch.Width - Ball.Radius;
        if (isPastLine)
        {
            var isLeftEnd = position.X < Ball.Radius;
            var isInMouth = pitch.IsInMouth(position.Y, Ball.Radius * 0.5f);
            if (isInMouth && Ball.Height < Pitch.CrossbarHeight && canScore)
            {
                if (position.X < -Ball.Radius || position.X > pitch.Width + Ball.Radius)
                {
                    Score(isLeftEnd ? Side.Right : Side.Left);
                    return true;
                }
            }
            else if (isInMouth && !canScore && Ball.Height < Pitch.CrossbarHeight)
            {
                // Caught in the net during the celebration.
                position.X = Math.Clamp(position.X, -26f, pitch.Width + 26f);
                velocity *= 0.8f;
            }
            else
            {
                if (isInMouth && !_shotOverPublished && Ball is { IsShot: true, LastTouch: { } shooter } && shooter == (isLeftEnd ? Side.Right : Side.Left))
                {
                    _shotOverPublished = true;
                    _events.Publish(new ShotOver(shooter));
                    Chaos.OnShotOver(Ball.LastKicker);
                }

                BounceSound(MathF.Abs(velocity.X));
                velocity.X = isLeftEnd ? MathF.Abs(velocity.X) * bounce : -MathF.Abs(velocity.X) * bounce;
                position.X = Math.Clamp(position.X, Ball.Radius, pitch.Width - Ball.Radius);
            }
        }

        Ball.Position = position;
        Ball.Velocity = velocity;
        return false;
    }

    /// <summary>Bounces the ball off the cows, the ambulance, and what is left of a pig.</summary>
    private void HitCows()
    {
        if (Ball.Height < 20f && Chaos.SolidAt(Ball.Position) is { } solid)
        {
            var side = SafeNormalize(Ball.Position - solid.Center, Vector2.UnitY);
            Ball.Position = solid.Center + side * (solid.Radius + Ball.Radius);
            var speed = Vector2.Dot(Ball.Velocity, side);
            if (speed < 0f)
            {
                BounceSound(-speed);
                Ball.Velocity -= side * speed * 1.6f;
                Ball.IsShot = false;
            }
        }

        foreach (var cow in _cows)
        {
            var delta = Ball.Position - cow.Position;
            var distance = delta.Length();
            if (Ball.Height > 45f || distance >= Cow.Radius + Ball.Radius)
            {
                continue;
            }

            var normal = SafeNormalize(delta, Vector2.UnitY);
            Ball.Position = cow.Position + normal * (Cow.Radius + Ball.Radius);
            var into = Vector2.Dot(Ball.Velocity, normal);
            if (into < 0f)
            {
                BounceSound(-into);
                Ball.Velocity -= normal * into * 1.7f;
                Ball.IsShot = false;
            }
        }
    }

    /// <summary>A fast ball against a body: saves, and shots in the face.</summary>
    /// <returns>True if somebody kept the ball.</returns>
    private bool HitPlayers()
    {
        if (Ball.Speed < 330f)
        {
            return false;
        }

        foreach (var player in Everybody)
        {
            // Two arms reach farther than one belly, above all in the air.
            var isDiving = player.IsKeeper && player.State == BodyState.Sliding;
            var reach = isDiving ? 22f : player.IsKeeper && player.PhoneSeconds <= 0f ? 13f : 10f;
            if (!(player.CanPlay || isDiving) || player.KickCooldown > 0f || Ball.Height > (player.IsKeeper ? 58f : 34f)
                || Vector2.Distance(player.Position, Ball.Position) > reach + Ball.Radius)
            {
                continue;
            }

            // Theirs or ours, it is not going in.
            if (player.IsKeeper && Ball.LastKicker != player)
            {
                return Save(player);
            }

            // Teammates let a shot pass; opponents block it with whatever they have.
            if (Ball.LastTouch == player.Side || !Ball.IsShot || Ball.Speed < KnockdownSpeed)
            {
                continue;
            }

            var direction = SafeNormalize(Ball.Velocity, player.Facing);
            if (KnockDown(player, direction * 170f, FallCause.Ball))
            {
                Ball.Velocity = Rotate(direction * -170f, Range(-0.9f, 0.9f));
                Ball.Climb = 160f;
                Ball.IsShot = false;
                return false;
            }
        }

        return false;
    }

    /// <summary>The goalkeeper holds the ball or, if it is too fast, pushes it away.</summary>
    /// <returns>True if they kept it.</returns>
    private bool Save(Footballer keeper)
    {
        if (IsBackPassTo(keeper))
        {
            Clear(keeper);
            return false;
        }

        var isPhone = keeper.PhoneSeconds > 0f;
        if (Ball.Speed <= HoldSpeed && !isPhone)
        {
            GiveBall(keeper);
            _events.Publish(new BallSaved(keeper, IsHeld: true));
            return true;
        }

        var away = new Vector2(keeper.Side.Attack(), Range(-1.4f, 1.4f));
        Ball.Velocity = SafeNormalize(away, Vector2.UnitX) * Ball.Speed * 0.4f;
        Ball.Climb = 120f;
        Ball.IsShot = false;
        Ball.LastTouch = keeper.Side;
        Ball.LastKicker = keeper;
        keeper.KickCooldown = 0.45f;
        keeper.PhoneSeconds = 0f;
        _events.Publish(new BallSaved(keeper, IsHeld: false));
        return false;
    }

    /// <summary>Somebody close to a slow ball takes it.</summary>
    private void ReachForBall()
    {
        if (Ball.Height > 28f || Ball is { IsLofted: true, Climb: > 0f })
        {
            return;
        }

        var closest = Everybody
            .Where(player => player.CanPlay && player.KickCooldown <= 0f && player.PhoneSeconds <= 0f && player.FooledSeconds <= 0f && player.DummySeconds <= 0f)
            .Where(player => !Ball.IsShot || Ball.Speed < 330f || player.Side != Ball.LastTouch)
            .Where(player => !player.IsKeeper || Ball.Speed < 330f) // Faster than this it is a save, or it is not.
            .Where(player => Vector2.Distance(player.Position, Ball.Position) < Footballer.Radius + Ball.Radius + 3f)
            .MinBy(player => Vector2.DistanceSquared(player.Position, Ball.Position));

        if (closest is not null && (!Ball.IsShot || Ball.Speed < KnockdownSpeed))
        {
            if (IsBackPassTo(closest))
            {
                Clear(closest);
            }
            else
            {
                GiveBall(closest);
            }
        }
    }

    /// <summary>
    /// The only rule that anybody remembers: a goalkeeper cannot hold a ball that comes from a
    /// teammate, on purpose or not. There is no referee to ask.
    /// </summary>
    private bool IsBackPassTo(Footballer player) =>
        player.IsKeeper && Ball.LastTouch == player.Side && Ball.LastKicker is { IsKeeper: false };

    /// <summary>Hits the ball away, forward and high, to whoever wants it.</summary>
    private void Clear(Footballer keeper)
    {
        var direction = Vector2.Normalize(new Vector2(keeper.Side.Attack(), Range(-0.55f, 0.55f)));
        Kick(keeper, direction * Range(430f, 540f), climb: Range(170f, 220f), isShot: false, power: 0.7f);
    }

    /// <summary>Counts a goal.</summary>
    private void Score(Side side)
    {
        if (side == Side.Left)
        {
            LeftGoals++;
        }
        else
        {
            RightGoals++;
        }

        Phase = MatchPhase.Celebration;
        _phaseSeconds = CelebrationSeconds;
        _kickoffSide = side.Opponent();
        _events.Publish(new GoalScored(side, Ball.LastTouch == side.Opponent(), Ball.Kind));
    }

    /// <summary>Half time, or the end.</summary>
    private void EndHalf()
    {
        SecondsLeft = 0f;
        var isLevel = LeftGoals == RightGoals;
        if (Half == 3 || (Half == 2 && !(Rules.NeedsWinner && isLevel)))
        {
            Finish();
            return;
        }

        Phase = MatchPhase.HalfTime;
        _phaseSeconds = HalfTimeSeconds;
        if (Half == 2)
        {
            _events.Publish(new GoldenGoalStarted());
        }
        else
        {
            _events.Publish(new HalfTimeReached());
        }
    }

    /// <summary>Ends the match.</summary>
    private void Finish()
    {
        Phase = MatchPhase.Finished;
        _events.Publish(new MatchFinished(LeftGoals, RightGoals, IsGolden: Half == 3 && LeftGoals != RightGoals));
    }

    /// <summary>Everybody back to their places.</summary>
    private void SetUpKickoff(Side side)
    {
        Phase = MatchPhase.Kickoff;
        _phaseSeconds = KickoffSeconds;
        _kickoffSide = side;
        _cowAttempt = null;
        Carrier = null;
        Receiver = null;
        Chaos.SendCreaturesHome();
        Ball.Position = Rules.Pitch.Center;
        Ball.Velocity = Vector2.Zero;
        Ball.Height = 0f;
        Ball.Climb = 0f;
        Ball.IsShot = false;
        Ball.LastTouch = null;
        Ball.LastKicker = null;

        foreach (var player in Everybody)
        {
            player.Reset(Formation.Position(Rules.Pitch, player.Side, player.Index, Rules.PlayersPerSide));
        }

        // The last player of the formation takes the kickoff.
        Team(side)[^1].Position = Rules.Pitch.Center - new Vector2(side.Attack() * (Footballer.Radius + 6f), 0f);
        foreach (var rival in Team(side.Opponent()))
        {
            // Out of the center circle, or the kickoff would be stolen before the first pass.
            var room = (rival.Position.X - Rules.Pitch.Center.X) * side.Attack();
            if (Vector2.Distance(rival.Position, Rules.Pitch.Center) < KickoffRadius && room < KickoffRadius)
            {
                rival.Position = new Vector2(Rules.Pitch.Center.X + side.Attack() * KickoffRadius, rival.Position.Y);
            }
        }

        SeparateBodies();
    }

    /// <summary>Publishes a bounce only if it is loud enough to matter.</summary>
    private void BounceSound(float speed)
    {
        if (speed > 60f)
        {
            _events.Publish(new BallBounced(Ball.Position, speed));
        }
    }

    /// <summary>Random number in a range.</summary>
    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();

    /// <summary>Z of the cross product: positive if <paramref name="b"/> is clockwise from <paramref name="a"/> on the screen.</summary>
    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    /// <summary>Distance from a point to a segment: how close a rival is to a passing lane.</summary>
    internal static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
    {
        var lane = to - from;
        var along = Math.Clamp(Vector2.Dot(point - from, lane) / MathF.Max(1f, lane.LengthSquared()), 0f, 1f);
        return Vector2.Distance(point, from + lane * along);
    }

    /// <summary>Rotates a vector.</summary>
    private static Vector2 Rotate(Vector2 vector, float angle) => Vector2.Transform(vector, Matrix3x2.CreateRotation(angle));

    /// <summary>Unit vector, or a fallback when the length is zero.</summary>
    internal static Vector2 SafeNormalize(Vector2 vector, Vector2 fallback) =>
        vector.LengthSquared() > 0.0001f ? Vector2.Normalize(vector) : fallback;
}
