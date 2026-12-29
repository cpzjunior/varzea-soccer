using System;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core.Chaos;

namespace VarzeaSoccer.Core.Ai;

/// <summary>
/// Plays a whole team. Each player thinks a few times per second and, between thoughts,
/// keeps running to the last place they decided on. That delay is most of the difficulty.
/// </summary>
/// <remarks>
/// Without the ball, the closest ones chase it and the others keep the formation, which
/// slides with the ball. With it, the carrier shoots, passes or runs at the goal.
/// </remarks>
public sealed class CpuSquad : ISquadController
{
    private const float ShootRange = 390f;
    private const float KeeperHoldSeconds = 0.8f;

    /// <summary>With a laser in the eyes, a goalkeeper reacts this much later and errs this much more.</summary>
    private const float DazzledFactor = 1.7f;

    /// <summary>A goalkeeper who watches a shot for this long keeps about a third of the first mistake.</summary>
    private const float KeeperFocusSeconds = 0.6f;

    /// <summary>The goalkeeper kicks to somebody at least this part of the pitch ahead.</summary>
    private const float KeeperKickReach = 0.3f;

    /// <summary>Beyond this part of the pitch, more distance does not make a teammate a better target.</summary>
    private const float KeeperKickFar = 0.5f;

    /// <summary>How much each unit ahead is worth, against a unit of room around the teammate.</summary>
    private const float KeeperKickAhead = 0.2f;

    /// <summary>The small area, as drawn on the ground: how far it goes from the goal line, and half of its width.</summary>
    private const float SmallAreaDepth = 120f;

    private const float SmallAreaHalfWidth = 140f;

    /// <summary>Directions a teammate looks in for a free spot, and how far, around the place in the formation.</summary>
    private const int FreeDirections = 8;

    private static readonly float[] FreeSteps = { 60f, 110f };

    /// <summary>More room than this around a spot, on the way of the pass or to a teammate, is not better.</summary>
    private const float EnoughRoom = 130f;

    private const float EnoughLane = 60f;
    private const float EnoughSpacing = 110f;

    /// <summary>A defender this far ahead of the ball has no reason to run back.</summary>
    private const float HoldDistance = 110f;

    private readonly CpuProfile _profile;
    private readonly Random _random;
    private Mind[] _minds = Array.Empty<Mind>();

    /// <summary>What one player decided the last time they thought.</summary>
    private sealed class Mind
    {
        public float NextThought;
        public Vector2 Target;
        public bool WantsPass;
        public bool WantsCross;
        public bool WantsCut;
        public Footballer? SeenSlider;
        public bool WantsHeader;
        public bool HasJudgedHighBall;
        public Vector2 PassTarget;
        public bool WantsSlide;
        public float ShotCharge;
        public Vector2 ShotTarget;
        public float CarrySeconds;
        public float ShotSeconds;
        public float? ShotError;
        public float? SideGuess;
        public Vector2? Dive;
    }

    /// <summary>Creates a computer team.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="seed">Seed of its decisions.</param>
    public CpuSquad(CpuProfile profile, int seed)
    {
        _profile = profile;
        _random = new Random(seed);
    }

    /// <inheritdoc />
    public void Decide(IMatchView match, Side side, float deltaSeconds, PlayerCommand[] commands)
    {
        var team = match.Team(side);
        if (_minds.Length != team.Count)
        {
            _minds = team.Select(_ => new Mind { NextThought = _profile.ThinkSeconds * (float)_random.NextDouble() }).ToArray();
        }

        for (var i = 0; i < team.Count; i++)
        {
            var player = team[i];
            var mind = _minds[i];
            var hasBall = match.Carrier == player;
            mind.CarrySeconds = hasBall ? mind.CarrySeconds + deltaSeconds : 0f;
            if (!hasBall)
            {
                mind.ShotCharge = 0f;
                mind.WantsPass = false;
                mind.WantsCross = false;
                mind.WantsCut = false;
            }

            JudgeHighBall(match, player, mind);
            JudgeSlide(match, player, mind);
            mind.NextThought -= deltaSeconds;
            if (mind.NextThought <= 0f)
            {
                mind.NextThought = _profile.ThinkSeconds * (0.7f + 0.6f * (float)_random.NextDouble());
                Think(match, player, mind);
            }

            if (player.IsKeeper)
            {
                JudgeShot(match, player, mind, deltaSeconds);
            }

            commands[i] = Act(match, player, mind);
        }
    }

    /// <summary>Turns the last decision into a command.</summary>
    private PlayerCommand Act(IMatchView match, Footballer player, Mind mind)
    {
        var pace = player.IsKeeper ? _profile.KeeperPace : match.Carrier == player ? 1f : _profile.Pace;
        var move = Arrive(player.Position, mind.Target) * pace;

        if (match.Carrier == player)
        {
            if (mind.WantsPass)
            {
                mind.WantsPass = false;
                return new PlayerCommand(move, Pass: true, AimAt: mind.PassTarget);
            }

            if (mind.WantsCut)
            {
                mind.WantsCut = false;
                return new PlayerCommand(move, Cut: true);
            }

            if (mind.WantsCross)
            {
                mind.WantsCross = false;
                return new PlayerCommand(move, Cross: true);
            }

            if (mind.ShotCharge > 0f)
            {
                // Hold until the wanted charge, then let go: the same buttons a person has.
                var isReady = player.Charge >= mind.ShotCharge;
                if (isReady)
                {
                    mind.ShotCharge = 0f;
                }

                return new PlayerCommand(move, ShootHeld: !isReady, AimAt: mind.ShotTarget);
            }

            return new PlayerCommand(GoAround(match, player, move));
        }

        if (mind.Dive is { } dive)
        {
            mind.Dive = null;
            return new PlayerCommand(dive, Slide: true);
        }

        if (mind.WantsHeader && match.Ball.Climb < 0f && match.Ball.Height < 58f && Vector2.Distance(match.Ball.Position, player.Position) < 38f)
        {
            mind.WantsHeader = false;
            return new PlayerCommand(move, ShootHeld: true, AimAt: mind.ShotTarget);
        }

        if (mind.WantsSlide)
        {
            mind.WantsSlide = false;
            return new PlayerCommand(Match.SafeNormalize(match.Ball.Position - player.Position, player.Facing), Slide: true);
        }

        return new PlayerCommand(GoAround(match, player, move));
    }

    /// <summary>Decides once per cross whether to head it, and where.</summary>
    private void JudgeHighBall(IMatchView match, Footballer player, Mind mind)
    {
        if (!match.Ball.IsLofted || match.Receiver != player)
        {
            mind.HasJudgedHighBall = false;
            mind.WantsHeader = false;
            return;
        }

        if (mind.HasJudgedHighBall)
        {
            return;
        }

        mind.HasJudgedHighBall = true;
        var goal = match.Rules.Pitch.GoalOf(player.Side.Opponent());
        mind.WantsHeader = Vector2.Distance(match.Ball.Landing, goal) < 330f && _random.NextDouble() < _profile.HeaderChance;
        mind.ShotTarget = RandomCorner(match, goal, 0.8f);
    }

    /// <summary>
    /// Decides once per slide whether to get out of the way. Slides cannot be the answer to
    /// everything: whoever only slides ends up sliding past.
    /// </summary>
    private void JudgeSlide(IMatchView match, Footballer player, Mind mind)
    {
        if (match.Carrier != player || player.IsKeeper)
        {
            mind.SeenSlider = null;
            return;
        }

        var slider = match.Team(player.Side.Opponent()).FirstOrDefault(rival => rival.State == BodyState.Sliding && !rival.IsKeeper
            && Vector2.Distance(rival.Position, player.Position) < 95f);
        if (slider is null || slider == mind.SeenSlider)
        {
            mind.SeenSlider = slider;
            return;
        }

        mind.SeenSlider = slider;
        mind.WantsCut = player.CutCooldown <= 0f && _random.NextDouble() < _profile.DodgeChance;
    }

    /// <summary>A corner of the goal, missed by up to the aim error of the profile.</summary>
    private Vector2 RandomCorner(IMatchView match, Vector2 goal, float errorScale)
    {
        var corner = (_random.Next(2) == 0 ? -1f : 1f) * (match.Rules.Pitch.GoalWidth / 2f - 24f);
        var error = ((float)_random.NextDouble() * 2f - 1f) * _profile.AimError * errorScale;
        return goal + new Vector2(0f, corner + error);
    }

    /// <summary>Decides again.</summary>
    private void Think(IMatchView match, Footballer player, Mind mind)
    {
        if (player.IsKeeper)
        {
            ThinkAsKeeper(match, player, mind);
        }
        else if (match.Carrier == player)
        {
            ThinkWithBall(match, player, mind);
        }
        else
        {
            ThinkWithoutBall(match, player, mind);
        }
    }

    /// <summary>Stays between the ball and the goal, dives for shots, and gives the ball back to the game.</summary>
    private void ThinkAsKeeper(IMatchView match, Footballer keeper, Mind mind)
    {
        var pitch = match.Rules.Pitch;
        var ball = match.Ball;
        var goal = pitch.GoalOf(keeper.Side);
        var attack = keeper.Side.Attack();

        if (match.Carrier == keeper)
        {
            mind.Target = keeper.Position;
            if (mind.CarrySeconds >= KeeperHoldSeconds)
            {
                // The ball goes over everybody, so what matters is how far it takes the team and the
                // room around who gets it. A short one only gives the rival another shot.
                float Ahead(Footballer other) => (other.Position.X - keeper.Position.X) * attack;
                var rivals = match.Team(keeper.Side.Opponent());
                var mate = match.Team(keeper.Side)
                    .Where(other => other != keeper && other.CanPlay && Ahead(other) > pitch.Width * KeeperKickReach)
                    .MaxBy(other => MathF.Min(140f, rivals.Min(rival => Vector2.Distance(rival.Position, other.Position)))
                        + MathF.Min(Ahead(other), pitch.Width * KeeperKickFar) * KeeperKickAhead);
                mind.WantsPass = true;
                mind.PassTarget = mate?.Position ?? pitch.Center;
            }

            return;
        }

        // On the way from the ball to the goal, and a few steps out when it is close: the nearer
        // the keeper is to the ball, the less goal the shooter sees.
        var fromGoal = ball.Position - goal;
        var distance = fromGoal.Length();
        var steps = 30f + 22f * Math.Clamp((420f - distance) / 250f, 0f, 1f);
        var spot = goal + Match.SafeNormalize(fromGoal, new Vector2(attack, 0f)) * steps;
        var half = pitch.GoalWidth / 2f - 10f;
        mind.Target = new Vector2(
            goal.X + attack * MathF.Max(20f, (spot.X - goal.X) * attack),
            Math.Clamp(goal.Y + (spot.Y - goal.Y) * 0.5f + (ball.Position.Y - goal.Y) * 0.22f, goal.Y - half, goal.Y + half));

        // Leave the line for a slow ball nearby, or for a rival who is alone in front of the goal.
        var mates = match.Team(keeper.Side).Where(mate => mate != keeper && mate.CanPlay);
        var isLoose = match.Carrier is null && ball.Speed < 300f && distance < 190f;
        var isAlone = match.Carrier is { } rival && rival.Side != keeper.Side && distance < 150f
            && !mates.Any(mate => Vector2.Distance(mate.Position, ball.Position) < 45f);
        if (isLoose || isAlone)
        {
            mind.Target = ball.Position;
        }

        // This close there is no time to read the shot: pick a side, and leave the other one open.
        var isInSmallArea = MathF.Abs(fromGoal.X) < SmallAreaDepth && MathF.Abs(fromGoal.Y) < SmallAreaHalfWidth;
        if (!isAlone || !isInSmallArea)
        {
            mind.SideGuess = null;
            return;
        }

        mind.SideGuess ??= _random.Next(2) == 0 ? -1f : 1f;
        mind.Target += new Vector2(0f, mind.SideGuess.Value * _profile.KeeperError);
    }

    /// <summary>
    /// Reads a ball that comes fast to the goal: after the reaction time, once per shot, steps
    /// aside or dives to where it will pass. A bad keeper reads it late and wrong, but the longer
    /// the ball takes to arrive, the smaller the mistake.
    /// </summary>
    private void JudgeShot(IMatchView match, Footballer keeper, Mind mind, float deltaSeconds)
    {
        var ball = match.Ball;
        var closing = -ball.Velocity.X * keeper.Side.Attack();
        if (match.Carrier is not null || closing < 300f || ball.LastKicker == keeper)
        {
            mind.ShotSeconds = 0f;
            mind.ShotError = null;
            return;
        }

        var dazzle = keeper.DazzledSeconds > 0f ? DazzledFactor : 1f;
        mind.ShotSeconds += deltaSeconds;
        mind.ShotError ??= ((float)_random.NextDouble() * 2f - 1f) * _profile.KeeperError * dazzle;
        var seconds = (ball.Position.X - keeper.Position.X) * keeper.Side.Attack() / closing;
        if (mind.ShotSeconds < _profile.ThinkSeconds * dazzle || seconds <= 0f || !keeper.CanPlay || keeper.PhoneSeconds > 0f)
        {
            return;
        }

        var goal = match.Rules.Pitch.GoalOf(keeper.Side);
        var y = ball.Position.Y + ball.Velocity.Y * seconds;
        if (MathF.Abs(y - goal.Y) > match.Rules.Pitch.GoalWidth / 2f + 20f)
        {
            return;
        }

        var watched = mind.ShotSeconds - _profile.ThinkSeconds * dazzle;
        var error = mind.ShotError.Value * MathF.Exp(-watched / KeeperFocusSeconds);
        var gap = y + error - keeper.Position.Y;
        mind.Target = new Vector2(keeper.Position.X, keeper.Position.Y + gap);
        if (MathF.Abs(gap) > 16f && seconds < 0.34f)
        {
            mind.Dive = new Vector2(0f, Math.Clamp(gap / (seconds * Match.DiveSpeed), -1f, 1f));
        }
    }

    /// <summary>Shoot, pass or run, in this order.</summary>
    private void ThinkWithBall(IMatchView match, Footballer player, Mind mind)
    {
        if (mind.ShotCharge > 0f)
        {
            return;
        }

        var pitch = match.Rules.Pitch;
        var goal = pitch.GoalOf(player.Side.Opponent());
        var distance = Vector2.Distance(player.Position, goal);
        var closest = match.Team(player.Side.Opponent())
            .Where(rival => rival.CanPlay && !rival.IsKeeper)
            .Select(rival => Vector2.Distance(rival.Position, player.Position))
            .DefaultIfEmpty(999f)
            .Min();

        // From the corner of the pitch the mouth is a slit: better to look for the middle.
        var isCentral = MathF.Abs(player.Position.Y - goal.Y) < MathF.Abs(player.Position.X - goal.X) * 1.3f;
        if (distance < ShootRange && isCentral && (distance < ShootRange * 0.55f || _random.NextDouble() < 0.22 || mind.CarrySeconds > 5f))
        {
            mind.ShotCharge = 0.3f + 0.5f * (float)_random.NextDouble();
            mind.ShotTarget = RandomCorner(match, goal, 0.35f + 0.65f * distance / ShootRange);
            mind.Target = goal;
            return;
        }

        // From the wing, with somebody in front of the goal, a cross is better than a dribble.
        var isOnWing = !isCentral && MathF.Abs(player.Position.X - goal.X) < 330f;
        if (isOnWing && _random.NextDouble() < 0.5 && match.Team(player.Side).Any(mate =>
            mate != player && !mate.IsKeeper && mate.CanPlay && Vector2.Distance(mate.Position, goal) < 330f))
        {
            mind.WantsCross = true;
            return;
        }

        if ((closest < 70f && mind.CarrySeconds > 0.45f && _random.NextDouble() < _profile.PassChance) || mind.CarrySeconds > 6f)
        {
            if (MostOpenMate(match, player) is { } mate)
            {
                mind.WantsPass = true;
                mind.PassTarget = mate.Position + mate.Velocity * 0.4f;
                return;
            }
        }

        // Unlike people, the computer knows when to stop.
        mind.WantsCut = closest < 58f && player.CutCooldown <= 0f && _random.NextDouble() < _profile.CutChance * _profile.ThinkSeconds;

        // Run at the goal, bending away from whoever is in front.
        var direction = Match.SafeNormalize(goal - player.Position, player.Facing);
        foreach (var rival in match.Team(player.Side.Opponent()))
        {
            var delta = rival.Position - player.Position;
            var gap = delta.Length();
            if (rival.IsKeeper || !rival.CanPlay || gap > 120f || Vector2.Dot(delta, direction) <= 0f)
            {
                continue;
            }

            var across = new Vector2(-direction.Y, direction.X);
            var away = Vector2.Dot(delta, across) > 0f ? -1f : 1f;
            direction += across * away * (1f - gap / 120f) * 1.3f;
        }

        mind.Target = pitch.Clamp(player.Position + Match.SafeNormalize(direction, player.Facing) * 140f, 30f);
    }

    /// <summary>Chase the ball or keep the formation.</summary>
    private void ThinkWithoutBall(IMatchView match, Footballer player, Mind mind)
    {
        var ball = match.Ball;
        var teamHasBall = match.Carrier?.Side == player.Side;
        if (match.Receiver == player)
        {
            mind.Target = Intercept(player, ball);
            return;
        }

        if (match.Ambulance is { State: AmbulanceState.Broken, StateSeconds: > 1.2f } ambulance && ShouldPush(match, player, ambulance))
        {
            mind.Target = PushSpot(match, player, ambulance);
            return;
        }

        var rank = teamHasBall ? int.MaxValue : RankToBall(match, player);
        if (rank < _profile.Chasers || (rank == _profile.Chasers && !IsAnybodyElseClosing(match, player)))
        {
            mind.Target = Intercept(player, ball);
            var isClose = match.Carrier is { IsKeeper: false } && Vector2.Distance(player.Position, ball.Position) < 62f;
            mind.WantsSlide = isClose && player.CanPlay && _random.NextDouble() < _profile.TackleChance * _profile.ThinkSeconds;
            return;
        }

        if (match.Carrier is { IsKeeper: false } rivalCarrier && !teamHasBall && Defend(match, player, rivalCarrier, rank) is { } spot)
        {
            mind.Target = spot;
            return;
        }

        // The formation slides with the ball: open and forward in attack; in defense it closes in
        // front of the goal and holds the line, instead of running all the way back to it.
        var pitch = match.Rules.Pitch;
        var home = Formation.Position(pitch, player.Side, player.Index, match.Rules.PlayersPerSide);
        var attack = player.Side.Attack();
        var isDefending = !teamHasBall && match.Carrier is not null;
        var advance = (ball.Position.X - pitch.Width / 2f) * (isDefending ? 0.3f : 0.62f) + attack * pitch.Width * (teamHasBall ? 0.2f : -0.02f);
        var width = isDefending ? 0.36f : 1f;
        var target = new Vector2(
            home.X + advance,
            pitch.Height / 2f + (home.Y - pitch.Height / 2f) * width + (ball.Position.Y - pitch.Height / 2f) * (isDefending ? 0.45f : 0.25f));
        if (isDefending && (ball.Position.X - player.Position.X) * attack > HoldDistance && (player.Position.X - target.X) * attack > 0f)
        {
            // Already between the ball and the goal, with time: wait here and only close the middle.
            target.X = player.Position.X;
        }

        target = pitch.Clamp(target, 36f);
        mind.Target = teamHasBall ? FreeSpot(match, player, target) : target;
    }

    /// <summary>
    /// Gets away from the markers: of the spots around the place in the formation, the one with the
    /// most room, a clear way for the pass and no teammate already there.
    /// </summary>
    /// <param name="match">The match; somebody of the team has the ball.</param>
    /// <param name="player">Who is looking for it.</param>
    /// <param name="home">The place in the formation.</param>
    private static Vector2 FreeSpot(IMatchView match, Footballer player, Vector2 home)
    {
        var pitch = match.Rules.Pitch;
        var carrier = match.Carrier!;
        var rivals = match.Team(player.Side.Opponent()).Where(rival => !rival.IsKeeper && rival.CanPlay).ToArray();
        var mates = match.Team(player.Side).Where(mate => mate != player && !mate.IsKeeper).ToArray();
        if (rivals.Length == 0)
        {
            return home;
        }

        float Score(Vector2 spot)
        {
            // Where the markers are going, and not where they are: they are running too.
            var room = rivals.Min(rival => Vector2.Distance(rival.Position + rival.Velocity * 0.3f, spot));
            var lane = rivals.Min(rival => Match.DistanceToSegment(rival.Position, carrier.Position, spot));
            var spacing = mates.Min(mate => Vector2.Distance(mate.Position, spot));
            return MathF.Min(room, EnoughRoom)
                + MathF.Min(lane, EnoughLane) * 1.2f
                + MathF.Min(spacing, EnoughSpacing) * 0.5f
                + (spot.X - home.X) * player.Side.Attack() * 0.15f
                - Vector2.Distance(spot, player.Position) * 0.15f;
        }

        var spots = FreeSteps.SelectMany(step => Enumerable.Range(0, FreeDirections).Select(i =>
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / FreeDirections);
            return pitch.Clamp(home + new Vector2(cos, sin) * step, 36f);
        }));
        return spots.Prepend(home).MaxBy(Score);
    }

    /// <summary>
    /// What to do near the ball without chasing it: nobody close to the play turns their back on
    /// it. The next in line covers the way to the goal; the others stick to the rival at hand.
    /// </summary>
    /// <returns>Where to stand, or null for somebody too far away to matter.</returns>
    private Vector2? Defend(IMatchView match, Footballer player, Footballer carrier, int rank)
    {
        var pitch = match.Rules.Pitch;
        var goal = pitch.GoalOf(player.Side);
        if (rank == _profile.Chasers)
        {
            var toGoal = Match.SafeNormalize(goal - carrier.Position, Vector2.UnitX);

            // Wait for the carrier instead of running back in front of them: between these two
            // distances, only step to the side that closes the way.
            var cover = Math.Clamp(Vector2.Dot(player.Position - carrier.Position, toGoal), _profile.CoverDistance * 0.5f, _profile.CoverDistance * 1.7f);
            return pitch.Clamp(carrier.Position + carrier.Velocity * 0.25f + toGoal * cover, 24f);
        }

        if (Vector2.Distance(player.Position, match.Ball.Position) > 300f)
        {
            return null;
        }

        var rival = match.Team(player.Side.Opponent())
            .Where(other => other != carrier && !other.IsKeeper && other.CanPlay)
            .MinBy(other => Vector2.DistanceSquared(other.Position, player.Position));
        if (rival is null || Vector2.Distance(rival.Position, player.Position) > 190f)
        {
            return null;
        }

        return pitch.Clamp(rival.Position + Match.SafeNormalize(goal - rival.Position, Vector2.UnitX) * 34f, 24f);
    }

    /// <summary>
    /// Place in the line to the ball: 0 is the closest. Keepers do not count, and whoever is on
    /// the ground goes to the end of the line.
    /// </summary>
    private static int RankToBall(IMatchView match, Footballer player)
    {
        var own = Vector2.DistanceSquared(player.Position, match.Ball.Position);
        return player.CanPlay
            ? match.Team(player.Side).Count(mate => mate != player && !mate.IsKeeper && mate.CanPlay
                && Vector2.DistanceSquared(mate.Position, match.Ball.Position) < own)
            : int.MaxValue;
    }

    /// <summary>
    /// True if another player of the team is on the ball or running to it. The closest one may be in
    /// the hands of a person who is looking elsewhere: then the next one has to go.
    /// </summary>
    private static bool IsAnybodyElseClosing(IMatchView match, Footballer self) => match.Team(self.Side)
        .Where(player => player != self && !player.IsKeeper && player.CanPlay)
        .Any(player =>
        {
            var delta = match.Ball.Position - player.Position;
            var distance = delta.Length();
            return distance < 38f || (distance < 260f && Vector2.Dot(player.Velocity, delta / distance) > 70f);
        });

    /// <summary>Where to run to meet a moving ball: farther ahead the farther it is.</summary>
    private static Vector2 Intercept(Footballer player, Ball ball)
    {
        if (ball.IsLofted)
        {
            return ball.Landing;
        }

        var seconds = Math.Clamp(Vector2.Distance(player.Position, ball.Position) / 320f, 0f, 0.9f);
        return ball.Position + ball.Velocity * seconds;
    }

    /// <summary>Teammate with room, preferring the ones ahead.</summary>
    private static Footballer? MostOpenMate(IMatchView match, Footballer player)
    {
        var attack = player.Side.Attack();
        var rivals = match.Team(player.Side.Opponent());
        return match.Team(player.Side)
            .Where(mate => mate != player && !mate.IsKeeper && mate.CanPlay)
            .Where(mate => Vector2.Distance(mate.Position, player.Position) > 70f)
            .MaxBy(mate =>
            {
                var room = rivals.Min(rival => Match.DistanceToSegment(rival.Position, player.Position, mate.Position));
                var progress = (mate.Position.X - player.Position.X) * attack;
                return MathF.Min(room, 90f) + progress * 0.18f;
            });
    }

    /// <summary>
    /// Shoulder to the metal, at the rear: the volunteers of a team stay above the axis of the
    /// ambulance and the others below, in an arc. Whoever is beside it or ahead goes around first.
    /// </summary>
    private static Vector2 PushSpot(IMatchView match, Footballer player, Ambulance ambulance)
    {
        const float reach = Ambulance.Radius + Footballer.Radius;
        if ((ambulance.Rear.X - player.Position.X) * ambulance.Heading < 2f)
        {
            var isAbove = player.Position.Y < ambulance.Position.Y;
            var lane = ambulance.Position.Y + (isAbove ? -1f : 1f) * (reach + 8f);
            var isInLane = MathF.Abs(player.Position.Y - ambulance.Position.Y) > reach + 2f;
            return new Vector2(isInLane ? ambulance.Rear.X - ambulance.Heading * reach : player.Position.X, lane);
        }

        var angle = PushRank(match, player, ambulance) == 0 ? 0.42f : 1.2f;
        return ambulance.Rear + new Vector2(-ambulance.Heading * MathF.Cos(angle), (player.Side == Side.Left ? -1f : 1f) * MathF.Sin(angle)) * (reach - 3f);
    }

    /// <summary>
    /// True for the volunteers: the two closest of each team, or one in the smallest teams.
    /// Whoever is controlled by a person may be one of them, and is free to ignore it.
    /// </summary>
    private static bool ShouldPush(IMatchView match, Footballer player, Ambulance ambulance)
    {
        var volunteers = match.Rules.PlayersPerSide > 3 ? 2 : 1;
        return player != match.Carrier && PushRank(match, player, ambulance) < volunteers;
    }

    /// <summary>How many teammates are closer to the ambulance.</summary>
    private static int PushRank(IMatchView match, Footballer player, Ambulance ambulance)
    {
        var own = Vector2.DistanceSquared(player.Position, ambulance.Rear);
        return match.Team(player.Side).Count(mate => mate != player && !mate.IsKeeper && mate.CanPlay
            && mate != match.Carrier && Vector2.DistanceSquared(mate.Position, ambulance.Rear) < own);
    }

    /// <summary>Goes around a cow, or a broken ambulance, instead of insisting.</summary>
    private static Vector2 GoAround(IMatchView match, Footballer player, Vector2 move)
    {
        var obstacles = match.Cows.Select(cow => (cow.Position, Cow.Radius));
        if (match.Ambulance is { } ambulance && !(ambulance.State == AmbulanceState.Broken && ShouldPush(match, player, ambulance)))
        {
            obstacles = obstacles.Append((ambulance.AxisPointNear(player.Position), Ambulance.Radius));
        }

        foreach (var (position, radius) in obstacles)
        {
            var delta = position - player.Position;
            var gap = delta.Length();
            if (gap < radius + 50f && Vector2.Dot(delta, move) > 0f)
            {
                var across = new Vector2(-delta.Y, delta.X) / MathF.Max(gap, 1f);
                var side = Vector2.Dot(across, move) >= 0f ? 1f : -1f;
                return Match.SafeNormalize(move + across * side * 1.6f, move) * move.Length();
            }
        }

        return move;
    }

    /// <summary>Full speed far from the target, slowing down in the last steps.</summary>
    private static Vector2 Arrive(Vector2 from, Vector2 to)
    {
        var delta = to - from;
        var distance = delta.Length();
        return distance < 3f ? Vector2.Zero : delta / distance * MathF.Min(1f, distance / 24f);
    }
}
