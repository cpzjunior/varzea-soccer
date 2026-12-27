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

    private readonly CpuProfile _profile;
    private readonly Random _random;
    private Mind[] _minds = Array.Empty<Mind>();

    /// <summary>What one player decided the last time they thought.</summary>
    private sealed class Mind
    {
        public float NextThought;
        public Vector2 Target;
        public bool Sprint;
        public bool WantsPass;
        public bool WantsCross;
        public bool WantsHeader;
        public bool HasJudgedHighBall;
        public Vector2 PassTarget;
        public bool WantsSlide;
        public float ShotCharge;
        public Vector2 ShotTarget;
        public float CarrySeconds;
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
            }

            JudgeHighBall(match, player, mind);
            mind.NextThought -= deltaSeconds;
            if (mind.NextThought <= 0f)
            {
                mind.NextThought = _profile.ThinkSeconds * (0.7f + 0.6f * (float)_random.NextDouble());
                Think(match, player, mind);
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

            return new PlayerCommand(AvoidCows(match, player, move), mind.Sprint);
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

        return new PlayerCommand(AvoidCows(match, player, move), mind.Sprint);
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
                var mate = MostOpenMate(match, keeper);
                mind.WantsPass = true;
                mind.PassTarget = mate?.Position ?? pitch.Center;
            }

            return;
        }

        // Aim for where the ball will cross the keeper's line, if it is coming.
        var line = goal.X + attack * 24f;
        var y = ball.Position.Y;
        if (ball.Velocity.X * attack < -120f)
        {
            y += ball.Velocity.Y * Math.Clamp((line - ball.Position.X) / ball.Velocity.X, 0f, 1.2f);
        }
        else
        {
            y = goal.Y + (ball.Position.Y - goal.Y) * 0.35f;
        }

        var half = pitch.GoalWidth / 2f;
        mind.Target = new Vector2(line, Math.Clamp(y, goal.Y - half, goal.Y + half));

        // A slow ball close to the goal is worth leaving the line for.
        var isLoose = match.Carrier is null && ball.Speed < 260f;
        if (isLoose && Vector2.Distance(ball.Position, goal) < 130f)
        {
            mind.Target = ball.Position;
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
        mind.Sprint = closest > 110f;
    }

    /// <summary>Chase the ball or keep the formation.</summary>
    private void ThinkWithoutBall(IMatchView match, Footballer player, Mind mind)
    {
        var ball = match.Ball;
        var teamHasBall = match.Carrier?.Side == player.Side;
        if (match.Receiver == player)
        {
            mind.Target = Intercept(player, ball);
            mind.Sprint = true;
            return;
        }

        var rank = teamHasBall ? int.MaxValue : RankToBall(match, player);
        if (rank < _profile.Chasers || (rank == _profile.Chasers && !IsAnybodyClosing(match, player.Side)))
        {
            mind.Target = Intercept(player, ball);
            mind.Sprint = Vector2.Distance(player.Position, ball.Position) > 60f;
            var isClose = match.Carrier is { IsKeeper: false } && Vector2.Distance(player.Position, ball.Position) < 62f;
            mind.WantsSlide = isClose && player.CanPlay && _random.NextDouble() < _profile.TackleChance * _profile.ThinkSeconds;
            return;
        }

        if (match.Carrier is { IsKeeper: false } rivalCarrier && !teamHasBall && Defend(match, player, rivalCarrier, rank) is { } spot)
        {
            mind.Target = spot;
            mind.Sprint = Vector2.Distance(player.Position, spot) > 70f;
            return;
        }

        // The formation slides with the ball: forward in attack, back in defense.
        var pitch = match.Rules.Pitch;
        var home = Formation.Position(pitch, player.Side, player.Index, match.Rules.PlayersPerSide);
        var attack = player.Side.Attack();
        var advance = (ball.Position.X - pitch.Width / 2f) * 0.62f + attack * pitch.Width * (teamHasBall ? 0.2f : -0.02f);
        var target = new Vector2(home.X + advance, home.Y + (ball.Position.Y - pitch.Height / 2f) * 0.25f);
        mind.Target = pitch.Clamp(target, 36f);
        mind.Sprint = Vector2.Distance(player.Position, mind.Target) > 130f;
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
            return pitch.Clamp(carrier.Position + carrier.Velocity * 0.25f + toGoal * _profile.CoverDistance, 24f);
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
    /// True if a player of the team is on the ball or running to it. The closest one may be in
    /// the hands of a person who is looking elsewhere: then the next one has to go.
    /// </summary>
    private static bool IsAnybodyClosing(IMatchView match, Side side) => match.Team(side)
        .Where(player => !player.IsKeeper && player.CanPlay)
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
                var room = rivals.Min(rival => DistanceToSegment(rival.Position, player.Position, mate.Position));
                var progress = (mate.Position.X - player.Position.X) * attack;
                return MathF.Min(room, 90f) + progress * 0.18f;
            });
    }

    /// <summary>Goes around a cow instead of insisting.</summary>
    private static Vector2 AvoidCows(IMatchView match, Footballer player, Vector2 move)
    {
        foreach (var cow in match.Cows)
        {
            var delta = cow.Position - player.Position;
            var gap = delta.Length();
            if (gap < Cow.Radius + 50f && Vector2.Dot(delta, move) > 0f)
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

    /// <summary>Distance from a point to a segment: how close a rival is to a passing lane.</summary>
    private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
    {
        var lane = to - from;
        var along = Math.Clamp(Vector2.Dot(point - from, lane) / MathF.Max(1f, lane.LengthSquared()), 0f, 1f);
        return Vector2.Distance(point, from + lane * along);
    }
}
