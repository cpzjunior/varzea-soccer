using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using Xunit;

namespace VarzeaSoccer.Tests;

/// <summary>A match where the test moves one player and everybody else stands still.</summary>
internal sealed class Lab
{
    public const float Step = 1f / 60f;

    public Lab(MatchRules? rules = null, ISquadController? left = null, ISquadController? right = null)
    {
        var quiet = MatchRules.Default with { Chaos = ChaosLevel.Serious, Pitch = Pitch.Dirt with { Cows = 0 } };
        Match = new Match(rules ?? quiet, left ?? new Puppet(this, Side.Left), right ?? new Puppet(this, Side.Right), Bus, seed: 7);
        Bus.Subscribe<GoalScored>(Goals.Add);
        Bus.Subscribe<PlayerFell>(Falls.Add);
        Bus.Subscribe<CowDribbled>(CowDribbles.Add);
        Bus.Subscribe<BallSaved>(Saves.Add);
        Bus.Subscribe<ShotOver>(Overs.Add);
        Bus.Subscribe<GagStarted>(Gags.Add);
    }

    public EventBus Bus { get; } = new();

    public Match Match { get; }

    public Dictionary<Footballer, PlayerCommand> Commands { get; } = new();

    public List<GoalScored> Goals { get; } = new();

    public List<PlayerFell> Falls { get; } = new();

    public List<CowDribbled> CowDribbles { get; } = new();

    public List<BallSaved> Saves { get; } = new();

    public List<ShotOver> Overs { get; } = new();

    public List<GagStarted> Gags { get; } = new();

    /// <summary>Starts playing with everybody parked far from the action.</summary>
    public Footballer Start()
    {
        Match.StartPlay();
        for (var i = 1; i < Match.Rules.PlayersPerSide; i++)
        {
            Match.Team(Side.Left)[i].Position = new Vector2(60f + i * 40f, 30f);
            Match.Team(Side.Right)[i].Position = new Vector2(860f + i * 40f, 30f);
        }

        return Match.Team(Side.Left)[^1];
    }

    public void Give(Footballer player, Vector2 position)
    {
        player.Position = position;
        Match.GiveBall(player);
        Match.Ball.Position = position + player.Facing * 19f;
    }

    public void Run(float seconds, Func<bool>? until = null)
    {
        for (var time = 0f; time < seconds && !(until?.Invoke() ?? false); time += Step)
        {
            Match.Step(Step);
        }
    }

    private sealed class Puppet(Lab lab, Side team) : ISquadController
    {
        public void Decide(IMatchView match, Side side, float deltaSeconds, PlayerCommand[] commands)
        {
            for (var i = 0; i < commands.Length; i++)
            {
                commands[i] = lab.Commands.GetValueOrDefault(match.Team(team)[i]);
            }
        }
    }
}

public class MatchTests
{
    /// <summary>Two halves of two seconds.</summary>
    private static MatchRules Short(bool needsWinner) => MatchRules.Default with
    {
        Chaos = ChaosLevel.Serious,
        Pitch = Pitch.Dirt with { Cows = 0 },
        HalfSeconds = 2f,
        NeedsWinner = needsWinner,
    };

    [Fact]
    public void The_whistle_gives_the_ball_to_the_team_that_kicks_off()
    {
        var lab = new Lab();
        lab.Run(2f);

        Assert.Equal(MatchPhase.Playing, lab.Match.Phase);
        Assert.Equal(Side.Left, lab.Match.Carrier!.Side);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void Rivals_wait_away_from_the_ball_before_a_kickoff(int size)
    {
        var lab = new Lab(MatchRules.Default with { PlayersPerSide = size });

        Assert.All(lab.Match.Team(Side.Right), rival =>
            Assert.True(Vector2.Distance(rival.Position, lab.Match.Rules.Pitch.Center) > 80f));
    }

    [Fact]
    public void A_charged_shot_at_an_empty_goal_scores()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1080f, 480f);
        lab.Give(player, new Vector2(900f, 260f));

        lab.Commands[player] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(0.4f);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(1.5f, () => lab.Goals.Count > 0);

        Assert.Equal(new GoalScored(Side.Left, IsOwnGoal: false, BallKind.Football), Assert.Single(lab.Goals));
        Assert.Equal(1, lab.Match.LeftGoals);
    }

    [Fact]
    public void A_match_that_needs_a_winner_goes_on_until_the_next_goal()
    {
        var lab = new Lab(Short(needsWinner: true));
        var ends = new List<MatchFinished>();
        var warnings = 0;
        lab.Bus.Subscribe<MatchFinished>(ends.Add);
        lab.Bus.Subscribe<GoldenGoalStarted>(_ => warnings++);
        lab.Run(30f, () => lab.Match is { Half: 3, Phase: MatchPhase.Playing });

        Assert.Equal(1, warnings);
        Assert.Empty(ends);
        lab.Give(lab.Match.Team(Side.Left)[^1], new Vector2(lab.Match.Rules.Pitch.Width - 60f, 30f));
        lab.Match.Ball.Position = new Vector2(lab.Match.Rules.Pitch.Width - 30f, lab.Match.Rules.Pitch.Height / 2f);
        lab.Match.Team(Side.Right)[0].Position = new Vector2(600f, 30f);
        var player = lab.Match.Team(Side.Left)[^1];
        player.Position = new Vector2(lab.Match.Rules.Pitch.Width - 60f, lab.Match.Rules.Pitch.Height / 2f);
        lab.Commands[player] = new PlayerCommand(Vector2.UnitX);
        lab.Run(8f, () => ends.Count > 0);

        Assert.Equal(new MatchFinished(1, 0, IsGolden: true), Assert.Single(ends));
    }

    [Fact]
    public void Without_a_golden_goal_the_match_ends_level()
    {
        var lab = new Lab(Short(needsWinner: true));
        var ends = new List<MatchFinished>();
        lab.Bus.Subscribe<MatchFinished>(ends.Add);
        lab.Run(MatchRules.GoldenGoalSeconds + 40f, () => ends.Count > 0);

        Assert.Equal(new MatchFinished(0, 0), Assert.Single(ends));
        Assert.Equal(3, lab.Match.Half);
    }

    [Fact]
    public void A_normal_match_may_end_level_after_two_halves()
    {
        var lab = new Lab(Short(needsWinner: false));
        lab.Run(30f, () => lab.Match.Phase == MatchPhase.Finished);

        Assert.Equal(MatchPhase.Finished, lab.Match.Phase);
        Assert.Equal(2, lab.Match.Half);
    }

    [Fact]
    public void A_goalkeeper_in_the_way_stops_it()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1076f, 260f);
        lab.Give(player, new Vector2(900f, 260f));

        lab.Commands[player] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(0.2f);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(0.6f);

        Assert.Empty(lab.Goals);
        Assert.NotEmpty(lab.Saves);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void The_computer_goalkeeper_dives_to_the_corner_of_the_shot(float corner)
    {
        // A perfect eye, so the test does not depend on luck.
        var lab = new Lab(right: new CpuSquad(CpuProfile.Regular with { KeeperError = 0f }, 3));
        var player = lab.Start();
        var keeper = lab.Match.Team(Side.Right)[0];
        lab.Give(player, new Vector2(700f, 260f));
        lab.Run(0.1f);
        lab.Match.LoseBall(Vector2.Normalize(new Vector2(1100f, 260f + corner * 70f) - lab.Match.Ball.Position) * 620f);
        lab.Match.Ball.IsShot = true;

        var hasDived = false;
        lab.Run(1f, () =>
        {
            hasDived |= keeper.State == BodyState.Sliding;
            return lab.Saves.Count > 0;
        });

        Assert.True(hasDived);
        Assert.NotEmpty(lab.Saves);
        Assert.Empty(lab.Goals);
    }

    /// <summary>Goals in 100 shots against a computer goalkeeper, with nobody else around.</summary>
    /// <param name="distance">From the ball to the goal line.</param>
    private static int GoalsFrom(float distance)
    {
        var goals = 0;
        for (var seed = 0; seed < 100; seed++)
        {
            var lab = new Lab(right: new CpuSquad(CpuProfile.Regular, seed));
            var player = lab.Start();
            for (var i = 1; i < lab.Match.Rules.PlayersPerSide; i++)
            {
                lab.Match.Team(Side.Right)[i].State = BodyState.Down;
                lab.Match.Team(Side.Right)[i].StateSeconds = 60f;
            }

            lab.Give(player, new Vector2(1100f - distance - 19f, 260f));
            lab.Run(0.5f);
            var target = new Vector2(1100f, 260f + (seed % 21 - 10) * 7f);
            lab.Match.LoseBall(Vector2.Normalize(target - lab.Match.Ball.Position) * 790f, climb: 80f);
            lab.Match.Ball.IsShot = true;
            lab.Match.Ball.LastTouch = Side.Left;
            lab.Match.Ball.LastKicker = player;
            lab.Run(3f, () => lab.Goals.Count > 0 || lab.Saves.Count > 0);
            goals += lab.Goals.Count;
        }

        return goals;
    }

    [Fact]
    public void A_shot_from_far_away_gives_the_goalkeeper_time_to_correct_the_guess()
    {
        Assert.InRange(GoalsFrom(800f), 0, 10);
        Assert.True(GoalsFrom(350f) > GoalsFrom(800f));
    }

    [Fact]
    public void A_goalkeeper_kicks_to_somebody_far_ahead()
    {
        var lab = new Lab(right: new CpuSquad(CpuProfile.Regular, 3));
        lab.Start();
        var team = lab.Match.Team(Side.Right);
        lab.Give(team[0], new Vector2(1060f, 260f));

        // The closest one is free, and it still is not a good idea.
        team[1].Position = new Vector2(900f, 260f);
        var kicks = new List<BallKicked>();
        lab.Bus.Subscribe<BallKicked>(kicks.Add);
        lab.Run(3f, () => kicks.Count > 0);

        Assert.Same(team[0], Assert.Single(kicks).Player);
        Assert.True(lab.Match.Ball.Landing.X < 1060f - 1100f * 0.25f, $"It lands at {lab.Match.Ball.Landing.X}.");
    }

    [Fact]
    public void A_teammate_without_the_ball_gets_away_from_the_marker()
    {
        var lab = new Lab(left: new Statue(new CpuSquad(CpuProfile.Regular, 3)));
        var carrier = lab.Start();
        var mate = lab.Match.Team(Side.Left)[3];
        var marker = lab.Match.Team(Side.Right)[1];
        lab.Give(carrier, new Vector2(500f, 390f));
        lab.Run(6f); // Enough to arrive and stop.

        // Somebody comes to stand on the very place the teammate chose.
        marker.Position = mate.Position + new Vector2(35f, 0f);
        var place = marker.Position;
        lab.Run(2f);

        Assert.Same(carrier, lab.Match.Carrier);
        Assert.True(Vector2.Distance(mate.Position, place) > 60f, $"Only {Vector2.Distance(mate.Position, place)} away.");
    }

    /// <summary>A computer team whose last player stands still with the ball.</summary>
    private sealed class Statue(ISquadController squad) : ISquadController
    {
        public void Decide(IMatchView match, Side side, float deltaSeconds, PlayerCommand[] commands)
        {
            squad.Decide(match, side, deltaSeconds, commands);
            commands[^1] = PlayerCommand.Idle;
        }
    }

    [Fact]
    public void In_the_small_area_the_goalkeeper_picks_a_side()
    {
        var sides = new HashSet<int>();
        for (var seed = 0; seed < 20; seed++)
        {
            var lab = new Lab(right: new CpuSquad(CpuProfile.Regular, seed));
            var player = lab.Start();
            var keeper = lab.Match.Team(Side.Right)[0];
            keeper.Position = new Vector2(1070f, 260f);
            lab.Give(player, new Vector2(990f, 260f));
            lab.Run(0.35f);
            sides.Add(MathF.Abs(keeper.Position.Y - 260f) < 5f ? 0 : MathF.Sign(keeper.Position.Y - 260f));
        }

        Assert.Equal(new[] { -1, 1 }, sides.Order());
    }

    [Theory]
    [InlineData(-0.7f)]
    [InlineData(0.7f)]
    public void A_cut_goes_to_the_side_of_the_stick_and_leaves_the_marker_behind(float side)
    {
        var lab = new Lab();
        var cuts = new List<BallCut>();
        lab.Bus.Subscribe<BallCut>(cuts.Add);
        var player = lab.Start();
        var marker = lab.Match.Team(Side.Right)[1];
        lab.Give(player, new Vector2(500f, 260f));
        marker.Position = new Vector2(540f, 260f);

        lab.Commands[player] = new PlayerCommand(new Vector2(0.7f, side), Cut: true);
        lab.Match.Step(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(0.2f);

        Assert.Equal(1, Assert.Single(cuts).Fooled);
        Assert.True((player.Position.Y - 260f) * side > 0f && MathF.Abs(player.Position.Y - 260f) > 35f);
        Assert.Equal(player, lab.Match.Carrier);
    }

    [Fact]
    public void Insisting_on_cuts_ends_on_the_ground()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Give(player, new Vector2(500f, 260f));

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Cut: true);
        lab.Match.Step(Lab.Step);
        lab.Match.Step(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(0.5f);
        Assert.Empty(lab.Falls);

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Cut: true);
        lab.Match.Step(Lab.Step);
        Assert.Equal(new PlayerFell(player, FallCause.OwnBall), Assert.Single(lab.Falls));
        Assert.Null(lab.Match.Carrier);
    }

    [Fact]
    public void A_dummy_sends_the_pass_to_the_next_teammate()
    {
        var lab = new Lab();
        var dummies = new List<DummyPlayed>();
        lab.Bus.Subscribe<DummyPlayed>(dummies.Add);
        var player = lab.Start();
        var artist = lab.Match.Team(Side.Left)[1];
        var next = lab.Match.Team(Side.Left)[2];
        lab.Give(player, new Vector2(300f, 260f));
        artist.Position = new Vector2(480f, 260f);
        next.Position = new Vector2(700f, 300f);

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Pass: true, AimAt: artist.Position);
        lab.Match.Step(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Commands[artist] = new PlayerCommand(Vector2.Zero, Dummy: true);
        lab.Run(2f, () => lab.Match.Carrier is not null);

        Assert.Equal(new DummyPlayed(artist, next), Assert.Single(dummies));
        Assert.Equal(next, lab.Match.Carrier);
    }

    [Fact]
    public void A_pass_goes_to_where_the_runner_will_be()
    {
        var lab = new Lab();
        var player = lab.Start();
        var mate = lab.Match.Team(Side.Left)[1];
        lab.Give(player, new Vector2(300f, 260f));
        mate.Position = new Vector2(500f, 130f);
        lab.Commands[mate] = new PlayerCommand(Vector2.UnitX);
        lab.Run(0.5f);

        lab.Commands[player] = new PlayerCommand(Vector2.Normalize(mate.Position - player.Position), Pass: true);
        lab.Match.Step(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(1.5f, () => lab.Match.Carrier is not null);

        Assert.Equal(mate, lab.Match.Carrier);
    }

    [Theory]
    [InlineData(260f, true)]
    [InlineData(320f, true)]
    [InlineData(420f, false)]
    public void Walking_into_the_goal_with_the_ball_is_a_goal(float y, bool isGoal)
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1000f, 60f);
        lab.Give(player, new Vector2(1000f, y));
        lab.Commands[player] = new PlayerCommand(Vector2.UnitX);
        lab.Run(1.5f, () => lab.Goals.Count > 0);

        Assert.Equal(isGoal ? 1 : 0, lab.Goals.Count);
        Assert.All(lab.Goals, goal => Assert.Equal(new GoalScored(Side.Left, IsOwnGoal: false, BallKind.Football), goal));
    }

    [Fact]
    public void Walking_into_the_own_goal_is_not_a_goal()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Match.Team(Side.Left)[0].Position = new Vector2(100f, 460f);
        lab.Give(player, new Vector2(90f, 260f));
        lab.Commands[player] = new PlayerCommand(-Vector2.UnitX);
        lab.Run(1.5f);

        Assert.Empty(lab.Goals);
        Assert.Equal(player, lab.Match.Carrier);
    }

    [Fact]
    public void A_cut_at_the_right_moment_beats_a_slide_from_any_side()
    {
        foreach (var angle in new[] { 0f, 0.8f, 1.6f, 2.4f, 3.14f, 4f, 4.7f, 5.5f })
        {
            var lab = new Lab();
            var player = lab.Start();
            var rival = lab.Match.Team(Side.Right)[1];
            var side = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            lab.Give(player, new Vector2(500f, 260f));
            rival.Position = player.Position + side * 75f;
            lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Cut: true);
            lab.Commands[rival] = new PlayerCommand(-side, Slide: true);
            lab.Match.Step(Lab.Step);
            lab.Commands.Clear();
            lab.Run(0.6f);

            Assert.DoesNotContain(lab.Falls, fall => fall.Cause == FallCause.Tackle);
            Assert.Equal(player, lab.Match.Carrier);
        }
    }

    [Fact]
    public void After_a_slide_the_whole_team_needs_a_rest()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.LoseBall(Vector2.Zero);
        lab.Match.Ball.Position = new Vector2(550f, 480f);
        var first = lab.Match.Team(Side.Left)[1];
        var second = lab.Match.Team(Side.Left)[2];
        var rival = lab.Match.Team(Side.Right)[1];
        foreach (var player in new[] { first, second, rival })
        {
            player.Position = new Vector2(300f + player.Index * 100f + (int)player.Side * 300f, 200f);
        }

        lab.Commands[first] = new PlayerCommand(Vector2.UnitX, Slide: true);
        lab.Match.Step(Lab.Step);
        lab.Commands[first] = PlayerCommand.Idle;
        lab.Commands[second] = new PlayerCommand(Vector2.UnitX, Slide: true);
        lab.Commands[rival] = new PlayerCommand(Vector2.UnitX, Slide: true);
        lab.Match.Step(Lab.Step);

        Assert.Equal(BodyState.Sliding, first.State);
        Assert.Equal(BodyState.Standing, second.State);
        Assert.Equal(BodyState.Sliding, rival.State);
        lab.Run(Match.SlideRestSeconds);
        Assert.Equal(BodyState.Sliding, second.State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_slide_towards_the_own_goal_is_not_an_own_goal(bool isLoose)
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.Team(Side.Left)[0].Position = new Vector2(30f, 480f);
        var slider = lab.Match.Team(Side.Left)[1];
        slider.Position = new Vector2(190f, 260f);
        if (isLoose)
        {
            lab.Match.LoseBall(Vector2.Zero);
            lab.Match.Ball.Position = new Vector2(150f, 260f);
        }
        else
        {
            var rival = lab.Match.Team(Side.Right)[1];
            rival.Facing = -Vector2.UnitX;
            lab.Give(rival, new Vector2(142f, 260f));
        }

        lab.Commands[slider] = new PlayerCommand(-Vector2.UnitX, Slide: true);
        lab.Match.Step(Lab.Step);
        lab.Commands[slider] = PlayerCommand.Idle;
        lab.Run(2.5f);

        Assert.Empty(lab.Goals);
    }

    [Theory]
    [InlineData(200f, Side.Left, false)]
    [InlineData(500f, Side.Left, false)]
    [InlineData(200f, Side.Right, true)]
    [InlineData(500f, Side.Right, true)]
    public void A_goalkeeper_holds_what_comes_from_rivals_and_hits_away_what_comes_from_teammates(float speed, Side from, bool canHold)
    {
        var lab = new Lab();
        lab.Start();
        var keeper = lab.Match.Team(Side.Left)[0];
        keeper.Position = new Vector2(40f, 260f);
        lab.Match.LoseBall(new Vector2(-speed, 0f));
        lab.Match.Ball.Position = new Vector2(150f, 260f);
        lab.Match.Ball.LastTouch = from;
        lab.Match.Ball.LastKicker = lab.Match.Team(from)[2];
        lab.Run(1f, () => lab.Match.Carrier is not null || lab.Match.Ball.Velocity.X > 0f);

        Assert.Equal(canHold, lab.Match.Carrier == keeper);
        Assert.Equal(!canHold, lab.Match.Ball.Velocity.X > 0f && lab.Match.Ball.Climb > 0f);
        Assert.Empty(lab.Goals);
    }

    [Fact]
    public void Between_two_teammates_the_pass_prefers_the_free_one()
    {
        var lab = new Lab();
        var player = lab.Start();
        var marked = lab.Match.Team(Side.Left)[1];
        var free = lab.Match.Team(Side.Left)[2];
        lab.Give(player, new Vector2(300f, 260f));
        marked.Position = new Vector2(520f, 250f);
        free.Position = new Vector2(520f, 340f);
        lab.Match.Team(Side.Right)[1].Position = new Vector2(420f, 255f);

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Pass: true);
        lab.Match.Step(Lab.Step);

        Assert.Equal(free, lab.Match.Receiver);
    }

    [Fact]
    public void An_overcharged_shot_goes_over_the_bar()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Give(player, new Vector2(780f, 260f));

        lab.Commands[player] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(1f);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(1f, () => lab.Overs.Count > 0);

        Assert.Empty(lab.Goals);
        Assert.Equal(Side.Left, Assert.Single(lab.Overs).Side);
    }

    [Theory]
    [InlineData(700f, 0f)]
    [InlineData(-650f, 480f)]
    [InlineData(300f, -820f)]
    public void The_ball_bounces_and_never_leaves_the_fences(float vx, float vy)
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.LoseBall(new Vector2(vx, vy));
        lab.Match.Ball.Position = new Vector2(550f, 90f);

        for (var i = 0; i < 300 && lab.Match.Phase == MatchPhase.Playing; i++)
        {
            lab.Match.Step(Lab.Step);
            var ball = lab.Match.Ball.Position;
            Assert.InRange(ball.Y, 0f, lab.Match.Rules.Pitch.Height);
            if (!lab.Match.Rules.Pitch.IsInMouth(ball.Y))
            {
                Assert.InRange(ball.X, 0f, lab.Match.Rules.Pitch.Width);
            }
        }
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void A_slide_from_any_side_is_fair_and_frees_the_ball(float side)
    {
        var lab = new Lab();
        lab.Start();
        var victim = lab.Match.Team(Side.Right)[1];
        var tackler = lab.Match.Team(Side.Left)[1];
        lab.Give(victim, new Vector2(500f, 260f));
        tackler.Position = new Vector2(500f - side * 70f, 260f);

        lab.Commands[tackler] = new PlayerCommand(new Vector2(side, 0f), Slide: true);
        lab.Run(0.3f);

        Assert.Equal(FallCause.Tackle, Assert.Single(lab.Falls).Cause);
        Assert.NotEqual(victim, lab.Match.Carrier);
    }

    [Fact]
    public void Missing_a_slide_costs_a_second_on_the_ground()
    {
        var lab = new Lab();
        lab.Start();
        var tackler = lab.Match.Team(Side.Left)[1];
        tackler.Position = new Vector2(400f, 400f);

        lab.Commands[tackler] = new PlayerCommand(Vector2.UnitX, Slide: true);
        lab.Run(Lab.Step);
        lab.Commands[tackler] = PlayerCommand.Idle;
        lab.Run(0.5f);
        Assert.Equal(BodyState.Down, tackler.State);
        lab.Run(0.6f);
        Assert.Equal(BodyState.Down, tackler.State);
        lab.Run(0.4f);
        Assert.Equal(BodyState.Standing, tackler.State);
    }

    [Fact]
    public void A_pass_reaches_the_teammate_in_that_direction()
    {
        var lab = new Lab();
        var player = lab.Start();
        var mate = lab.Match.Team(Side.Left)[1];
        mate.Position = new Vector2(700f, 300f);
        lab.Give(player, new Vector2(400f, 260f));

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Pass: true);
        lab.Run(Lab.Step);
        Assert.Equal(mate, lab.Match.Receiver);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(2f, () => lab.Match.Carrier is not null);

        Assert.Equal(mate, lab.Match.Carrier);
    }

    [Theory]
    [InlineData(150f, 0.4f)]
    [InlineData(300f, 0.7f)]
    [InlineData(370f, 0.85f)]
    public void A_pass_arrives_quickly_and_faster_than_a_sprint(float distance, float longest)
    {
        var lab = new Lab();
        var player = lab.Start();
        var mate = lab.Match.Team(Side.Left)[1];
        mate.Position = new Vector2(300f + distance, 300f);
        lab.Give(player, new Vector2(300f, 300f));
        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Pass: true);
        lab.Run(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;

        var seconds = 0f;
        var speed = 0f;
        while (lab.Match.Carrier is null && seconds < 3f)
        {
            speed = lab.Match.Ball.Speed;
            lab.Match.Step(Lab.Step);
            seconds += Lab.Step;
        }

        Assert.Equal(mate, lab.Match.Carrier);
        Assert.InRange(seconds, 0f, longest);
        Assert.True(speed > 230f);
    }

    [Fact]
    public void A_full_match_has_two_halves_and_ends()
    {
        var lab = new Lab(MatchRules.Default with { HalfSeconds = 20f }, new CpuSquad(CpuProfile.Regular, 1), new CpuSquad(CpuProfile.Regular, 2));
        var halves = 0;
        lab.Bus.Subscribe<HalfTimeReached>(_ => halves++);
        lab.Run(300f, () => lab.Match.Phase == MatchPhase.Finished);

        Assert.Equal(MatchPhase.Finished, lab.Match.Phase);
        Assert.Equal(1, halves);
    }

    [Fact]
    public void The_same_seed_replays_the_same_match()
    {
        static (int, int, Vector2) Play()
        {
            var lab = new Lab(MatchRules.Default with { HalfSeconds = 30f }, new CpuSquad(CpuProfile.Legend, 1), new CpuSquad(CpuProfile.Rookie, 2));
            lab.Run(45f);
            return (lab.Match.LeftGoals, lab.Match.RightGoals, lab.Match.Ball.Position);
        }

        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void A_new_goal_kickoff_goes_to_the_team_that_conceded()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.LoseBall(new Vector2(700f, 0f));
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1080f, 480f);
        lab.Match.Ball.Position = new Vector2(1000f, 260f);
        lab.Run(8f, () => lab.Match is { Phase: MatchPhase.Playing, LeftGoals: 1 });

        Assert.Equal(Side.Right, lab.Match.Carrier!.Side);
    }
}

public class CrossTests
{
    /// <summary>A cross from the wing to a teammate in front of an empty goal.</summary>
    private static (Lab Lab, Footballer Mate) Cross()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1080f, 480f);
        var mate = lab.Match.Team(Side.Left)[1];
        mate.Position = new Vector2(930f, 260f);
        lab.Give(player, new Vector2(900f, 480f));
        lab.Commands[player] = new PlayerCommand(Vector2.Zero, Cross: true);
        lab.Run(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        return (lab, mate);
    }

    /// <summary>Lets the ball come down to a height.</summary>
    private static void WaitForHeight(Lab lab, float height) =>
        lab.Run(2f, () => lab.Match.Ball.Climb < 0f && lab.Match.Ball.Height < height);

    [Fact]
    public void A_cross_flies_high_to_the_teammate_in_front_of_the_goal()
    {
        var (lab, mate) = Cross();
        Assert.Equal(mate, lab.Match.Receiver);
        Assert.True(lab.Match.Ball.IsLofted);
        Assert.InRange(Vector2.Distance(lab.Match.Ball.Landing, mate.Position), 0f, 45f);

        var highest = 0f;
        lab.Run(2f, () =>
        {
            highest = MathF.Max(highest, lab.Match.Ball.Height);
            return lab.Match.Carrier is not null;
        });

        Assert.True(highest > 50f);
        Assert.Equal(mate, lab.Match.Carrier);
    }

    [Fact]
    public void A_well_timed_header_scores_in_an_empty_goal()
    {
        var (lab, mate) = Cross();
        WaitForHeight(lab, 45f);
        lab.Commands[mate] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(1.5f, () => lab.Goals.Count > 0);

        Assert.Equal(Side.Left, Assert.Single(lab.Goals).Side);
    }

    [Fact]
    public void A_header_pressed_far_too_early_ends_face_down()
    {
        var (lab, mate) = Cross();
        mate.Position = new Vector2(800f, 400f);
        lab.Run(0.25f);
        lab.Commands[mate] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(0.5f);

        Assert.Equal(FallCause.Air, Assert.Single(lab.Falls).Cause);
        Assert.Empty(lab.Goals);
    }

    [Fact]
    public void A_cross_flies_over_a_cow_and_a_rival()
    {
        var lab = new Lab(MatchRules.Default with { Chaos = ChaosLevel.Serious });
        var player = lab.Start();
        var cow = lab.Match.Cows[0];
        cow.Position = new Vector2(560f, 260f);
        cow.Velocity = Vector2.Zero;
        cow.MoodSeconds = 60f;
        lab.Match.Team(Side.Right)[1].Position = new Vector2(620f, 260f);
        lab.Give(player, new Vector2(490f, 260f));
        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Cross: true);
        lab.Run(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        WaitForHeight(lab, 20f);

        Assert.True(lab.Match.Ball.Position.X > 700f);
        Assert.Null(lab.Match.Carrier);
    }
}

public class CowTests
{
    private static (Lab Lab, Footballer Player, Cow Cow) Scene()
    {
        var lab = new Lab(MatchRules.Default with { Chaos = ChaosLevel.Serious });
        var player = lab.Start();
        var cow = lab.Match.Cows[0];
        cow.Position = new Vector2(500f, 260f);
        cow.Velocity = Vector2.Zero;
        cow.MoodSeconds = 60f;
        lab.Give(player, new Vector2(420f, 260f));
        return (lab, player, cow);
    }

    /// <summary>Runs to a list of points, one after the other.</summary>
    private static void RunThrough(Lab lab, Footballer player, params Vector2[] points)
    {
        foreach (var point in points)
        {
            lab.Run(3f, () =>
            {
                var delta = point - player.Position;
                lab.Commands[player] = new PlayerCommand(delta.LengthSquared() < 1f ? Vector2.Zero : Vector2.Normalize(delta));
                return delta.Length() < 14f || lab.Match.Carrier == player;
            });
        }
    }

    [Fact]
    public void Ball_on_one_side_and_player_on_the_other_is_a_cow_dribble()
    {
        var (lab, player, cow) = Scene();

        // Looking a little down, so the ball goes along the bottom of the cow.
        lab.Commands[player] = new PlayerCommand(Vector2.Normalize(new Vector2(1f, 0.15f)), Pass: true);
        lab.Run(Lab.Step);
        Assert.Null(lab.Match.Carrier);

        lab.Commands[player] = PlayerCommand.Idle;
        RunThrough(lab, player, new Vector2(470f, 200f), new Vector2(535f, 205f));
        lab.Run(2f, () =>
        {
            var delta = lab.Match.Ball.Position - player.Position;
            lab.Commands[player] = new PlayerCommand(Vector2.Normalize(delta));
            return lab.Match.Carrier == player;
        });

        Assert.Equal(player, lab.Match.Carrier);
        Assert.Equal(cow, Assert.Single(lab.CowDribbles).Cow);
        Assert.True(cow.OffendedSeconds > 0f);
        Assert.True(player.BoostSeconds > 0f);
    }

    [Fact]
    public void Following_the_ball_on_the_same_side_impresses_nobody()
    {
        var (lab, player, _) = Scene();
        lab.Commands[player] = new PlayerCommand(Vector2.Normalize(new Vector2(1f, 0.15f)), Pass: true);
        lab.Run(Lab.Step);
        lab.Commands[player] = PlayerCommand.Idle;
        RunThrough(lab, player, new Vector2(470f, 322f), new Vector2(560f, 320f), new Vector2(640f, 310f));

        Assert.Equal(player, lab.Match.Carrier);
        Assert.Empty(lab.CowDribbles);
    }

    [Fact]
    public void A_cow_does_not_move_for_anybody_and_the_ball_bounces_off()
    {
        var (lab, _, cow) = Scene();
        lab.Match.LoseBall(new Vector2(500f, 0f));
        lab.Match.Ball.Position = new Vector2(440f, 260f);
        lab.Run(0.2f);

        Assert.True(lab.Match.Ball.Velocity.X < 0f);
        Assert.Equal(new Vector2(500f, 260f), cow.Position);
    }

    [Fact]
    public void Sliding_into_a_cow_ends_as_expected()
    {
        var (lab, player, _) = Scene();
        lab.Match.LoseBall(new Vector2(0f, -200f));
        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Slide: true);
        lab.Run(0.4f);

        Assert.Equal(FallCause.Cow, Assert.Single(lab.Falls).Cause);
    }
}

public class ChaosTests
{
    private static MatchRules Rules(ChaosLevel level) => MatchRules.Default with { Chaos = level, HalfSeconds = 60f };

    private static Lab PlayFull(ChaosLevel level, int seed)
    {
        var lab = new Lab(Rules(level), new CpuSquad(CpuProfile.Regular, seed), new CpuSquad(CpuProfile.Regular, seed + 100));
        lab.Run(400f, () => lab.Match.Phase == MatchPhase.Finished);
        return lab;
    }

    [Theory]
    [InlineData(ChaosLevel.Calm, 1)]
    [InlineData(ChaosLevel.Raiz, 3)]
    [InlineData(ChaosLevel.EndTimes, 8)]
    public void Gags_keep_the_promised_rhythm(ChaosLevel level, int big)
    {
        for (var seed = 0; seed < 5; seed++)
        {
            var lab = PlayFull(level, seed);
            var bigCount = lab.Gags.Count(gag => gag.Gag is GagKind.Stampede or GagKind.PoppedBall or GagKind.Ambulance or GagKind.Bees);

            // The warning of a big gag may delay the next one a little.
            Assert.True(lab.Match.Chaos.LongestQuiet <= ChaosPlan.Of(level).SmallGagSeconds + ChaosDirector.WarningSeconds + 0.1f);
            Assert.InRange(bigCount, 0, big);
            Assert.True(bigCount >= big - 1);
        }
    }

    [Fact]
    public void In_every_raiz_match_there_is_a_cat()
    {
        for (var seed = 0; seed < 12; seed++)
        {
            Assert.Contains(PlayFull(ChaosLevel.Raiz, seed).Gags, gag => gag.Gag == GagKind.Cat);
        }
    }

    [Fact]
    public void Serious_matches_have_no_gags()
    {
        Assert.Empty(PlayFull(ChaosLevel.Serious, 3).Gags);
    }

    [Fact]
    public void The_dog_takes_the_ball_returns_it_and_goes_home()
    {
        var lab = new Lab();
        var player = lab.Start();
        lab.Give(player, new Vector2(300f, 200f));
        lab.Match.Chaos.Start(GagKind.DogThief);

        lab.Run(6f, () => lab.Match.Chaos.Dog is { HasBall: true });
        Assert.Null(lab.Match.Carrier);
        lab.Run(4f, () => lab.Match.Chaos.Dog is not { HasBall: true });
        Assert.InRange(lab.Match.Ball.Position.X, 100f, 1000f);
        lab.Run(6f);

        Assert.Null(lab.Match.Chaos.Dog);
        Assert.Empty(lab.Goals);
    }

    [Fact]
    public void A_flip_flop_knocks_down_whoever_does_not_move()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Slipper);
        lab.Run(2f);

        Assert.Contains(lab.Falls, fall => fall.Cause == FallCause.Slipper);
    }

    [Theory]
    [InlineData(FlyingKind.Clog)]
    [InlineData(FlyingKind.Popcorn)]
    [InlineData(FlyingKind.PigHead)]
    [InlineData(FlyingKind.PaperRoll)]
    [InlineData(FlyingKind.Radio)]
    [InlineData(FlyingKind.Dentures)]
    public void Things_from_the_stands_do_something_to_whoever_does_not_move(FlyingKind kind)
    {
        // The aim of a fan is not perfect: one of ten throws is enough.
        var lab = new Lab();
        lab.Start();
        var victim = lab.Match.Team(Side.Left)[1];
        victim.Position = new Vector2(500f, 300f);
        var hasSuffered = false;
        for (var i = 0; i < 10 && !hasSuffered; i++)
        {
            lab.Match.Chaos.ThrowFromTheStands(kind, victim);
            lab.Run(2f, () => hasSuffered |= kind switch
            {
                FlyingKind.Popcorn => victim.SnackSeconds > 0f,
                FlyingKind.PigHead => victim.FooledSeconds > 0f,
                FlyingKind.PaperRoll => victim.WrappedSeconds > 0f,
                FlyingKind.Dentures => victim.BittenSeconds > 0f,
                _ => lab.Falls.Any(fall => fall.Cause == FallCause.Object),
            });
        }

        Assert.True(hasSuffered);
    }

    [Theory]
    [InlineData(FlyingKind.Cup, FallCause.Puddle)]
    [InlineData(FlyingKind.Hen, FallCause.Hen)]
    public void Running_into_what_was_thrown_ends_on_the_ground(FlyingKind kind, FallCause cause)
    {
        var lab = new Lab();
        lab.Start();
        var runner = lab.Match.Team(Side.Left)[1];
        runner.Position = new Vector2(300f, 300f);
        lab.Match.Chaos.ThrowFromTheStands(kind, null);
        lab.Run(8f, () =>
        {
            if (lab.Match.Chaos.Flying is [{ HasLanded: true } thing, ..])
            {
                lab.Commands[runner] = new PlayerCommand(Vector2.Normalize(thing.Position - runner.Position + new Vector2(0.01f, 0f)));
            }

            return lab.Falls.Count > 0;
        });

        Assert.Equal(new PlayerFell(runner, cause), Assert.Single(lab.Falls));
    }

    [Theory]
    [InlineData(0.35f, 0f, 0f)]
    [InlineData(0.7f, 0f, 0f)]
    [InlineData(1f, 1f, 110f)]
    [InlineData(-0.7f, 0f, -110f)]
    [InlineData(1f, 0.3f, 0f)]
    public void Next_to_the_goal_a_tilted_stick_shoots_at_the_corner_and_not_out(float up, float forward, float offset)
    {
        var lab = new Lab();
        var striker = lab.Start();
        var pitch = lab.Match.Rules.Pitch;
        var goal = pitch.GoalOf(Side.Right);
        lab.Give(striker, goal + new Vector2(-240f, offset));
        var stick = Vector2.Normalize(new Vector2(forward == 0f ? 0.9f : forward, up));
        lab.Commands[striker] = new PlayerCommand(stick, ShootHeld: true);
        lab.Run(0.2f);
        lab.Commands[striker] = new PlayerCommand(stick);
        lab.Run(Lab.Step);

        var ball = lab.Match.Ball;
        var y = ball.Position.Y + ball.Velocity.Y * (goal.X - ball.Position.X) / ball.Velocity.X;
        Assert.True(pitch.IsInMouth(y, Ball.Radius));
        Assert.True((y - goal.Y) * MathF.Sign(up) > pitch.GoalWidth * 0.2f, $"{y - goal.Y} is not a corner.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void The_ambulance_is_pushed_from_behind_and_goes_forward(int seed)
    {
        var rules = MatchRules.Default with { Chaos = ChaosLevel.Serious };
        var lab = new Lab(rules, new CpuSquad(CpuProfile.Regular, seed), new CpuSquad(CpuProfile.Regular, seed + 9));
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Ambulance);
        lab.Run(5f, () => lab.Match.Ambulance is { State: AmbulanceState.Broken });
        var ambulance = lab.Match.Ambulance!;
        var start = ambulance.Position;
        var end = start;
        lab.Run(15f, () =>
        {
            end = ambulance.State == AmbulanceState.Broken ? ambulance.Position : end;
            return ambulance.State != AmbulanceState.Broken;
        });

        Assert.Equal(start.Y, end.Y);
        Assert.True((end.X - start.X) * ambulance.Heading > 0f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void The_ambulance_breaks_down_far_from_the_goals_and_always_leaves(int seed)
    {
        var rules = MatchRules.Default with { Chaos = ChaosLevel.Serious };
        var lab = new Lab(rules, new CpuSquad(CpuProfile.Regular, seed), new CpuSquad(CpuProfile.Regular, seed + 9));
        var breakdowns = new List<AmbulanceBroke>();
        lab.Bus.Subscribe<AmbulanceBroke>(breakdowns.Add);
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Ambulance);
        lab.Run(5f, () => breakdowns.Count > 0);
        Assert.InRange(Assert.Single(breakdowns).Position.X, 400f, 700f);

        lab.Run(20f, () => lab.Match.Ambulance is null);
        Assert.Null(lab.Match.Ambulance);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_fan_with_talent_saves_the_goal_and_one_without_it_does_not(bool isGifted)
    {
        var lab = new Lab();
        var dives = new List<InvaderDived>();
        lab.Bus.Subscribe<InvaderDived>(dives.Add);
        lab.Start();
        lab.Match.Team(Side.Right)[0].Position = new Vector2(1000f, 60f);
        lab.Match.LoseBall(new Vector2(620f, 0f));
        lab.Match.Ball.Position = new Vector2(780f, 220f);
        lab.Match.Ball.IsShot = true;
        lab.Match.Ball.LastTouch = Side.Left;
        lab.Match.Chaos.Invade(Side.Right, isGifted);
        lab.Run(1.5f, () => lab.Goals.Count > 0);

        Assert.Equal(isGifted, Assert.Single(dives).HasSaved);
        Assert.Equal(isGifted ? 0 : 1, lab.Goals.Count);
    }

    [Fact]
    public void Nobody_invades_for_a_shot_that_goes_wide()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.LoseBall(new Vector2(620f, 0f));
        lab.Match.Ball.Position = new Vector2(780f, 460f);
        lab.Match.Chaos.Invade(Side.Right, isGifted: true);

        Assert.Null(lab.Match.Chaos.Invader);
    }

    [Fact]
    public void Bees_chase_two_people_and_leave()
    {
        var lab = new Lab();
        var victims = new List<Footballer>();
        lab.Bus.Subscribe<BeesAttacked>(e => victims.Add(e.Victim));
        var player = lab.Start();
        lab.Give(player, new Vector2(500f, 300f));
        lab.Match.Chaos.Start(GagKind.Bees);
        lab.Run(1.4f);

        Assert.Equal(player, Assert.Single(victims));
        Assert.False(player.CanPlay);
        Assert.NotEqual(player, lab.Match.Carrier);
        lab.Run(17f);
        Assert.Equal(2, victims.Distinct().Count());
        Assert.Null(lab.Match.Chaos.Swarm);
        Assert.True(player.CanPlay);
    }

    [Fact]
    public void The_cat_knocks_down_whoever_is_in_front_and_goes_away()
    {
        var lab = new Lab();
        lab.Start();
        var line = lab.Match.Team(Side.Left).Skip(1).ToArray();
        lab.Match.LoseBall(Vector2.Zero);
        lab.Match.Ball.Position = new Vector2(550f, 80f);
        for (var i = 0; i < line.Length; i++)
        {
            line[i].Position = new Vector2(502f + i * 32f, 260f);
        }

        lab.Match.Chaos.Start(GagKind.Cat);
        lab.Run(4f);

        Assert.Contains(lab.Falls, fall => fall.Cause == FallCause.Cat);
        Assert.Null(lab.Match.Chaos.Cat);
        Assert.Null(lab.Match.Chaos.Dog);
        Assert.Empty(lab.Goals);
    }

    [Fact]
    public void Running_into_the_walker_hurts_only_the_runner()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Shortcut);
        var runner = lab.Match.Team(Side.Left)[1];
        runner.Position = new Vector2(550f, 260f);
        lab.Run(8f, () =>
        {
            if (lab.Match.Chaos.Walker is { } walker)
            {
                lab.Commands[runner] = new PlayerCommand(Vector2.Normalize(walker.Position - runner.Position));
            }

            return lab.Falls.Count > 0;
        });

        Assert.Equal(new PlayerFell(runner, FallCause.Walker), Assert.Single(lab.Falls));
        Assert.NotNull(lab.Match.Chaos.Walker);
    }

    [Fact]
    public void Without_taunts_the_drone_never_comes()
    {
        var lab = new Lab(MatchRules.Default with { Chaos = ChaosLevel.EndTimes, HalfSeconds = 600f });
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Drone);
        Assert.NotNull(lab.Match.Chaos.Drone);

        lab.Match.Chaos.AllowsDrone = false;
        Assert.Null(lab.Match.Chaos.Drone);
        lab.Gags.Clear();
        lab.Run(500f);
        Assert.NotEmpty(lab.Gags);
        Assert.DoesNotContain(lab.Gags, gag => gag.Gag == GagKind.Drone);
    }

    [Fact]
    public void A_high_ball_brings_the_drone_down()
    {
        var lab = new Lab();
        var wrecks = new List<DroneShotDown>();
        lab.Bus.Subscribe<DroneShotDown>(wrecks.Add);
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Drone);
        lab.Run(3f);
        lab.Match.LoseBall(Vector2.Zero);
        lab.Match.Ball.Position = lab.Match.Chaos.Drone!.Position;
        lab.Match.Ball.Height = Drone.Altitude;
        lab.Run(0.1f);
        Assert.Single(wrecks);

        lab.Run(6f);
        Assert.Null(lab.Match.Chaos.Drone);
    }

    [Fact]
    public void A_broken_ambulance_stops_the_ball()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Ambulance);
        lab.Run(5f, () => lab.Match.Ambulance is { State: AmbulanceState.Broken });
        var ambulance = lab.Match.Ambulance!;
        lab.Match.LoseBall(new Vector2(500f, 0f));
        lab.Match.Ball.Position = ambulance.Position - new Vector2(200f, 0f);
        lab.Run(1f);

        Assert.True(lab.Match.Ball.Position.X < ambulance.Position.X);
    }

    [Fact]
    public void The_laser_finds_the_goalkeeper_closest_to_the_ball_or_a_cow()
    {
        var hits = 0;
        for (var i = 0; i < 12; i++)
        {
            var lab = new Lab(MatchRules.Default with { Chaos = ChaosLevel.Serious });
            var player = lab.Start();
            lab.Give(player, new Vector2(800f, 400f));
            for (var skip = 0; skip <= i; skip++)
            {
                lab.Match.Chaos.Start(GagKind.Laser);
            }

            lab.Run(1.2f);
            var isDazzled = lab.Match.Team(Side.Right)[0].DazzledSeconds > 0f;
            Assert.True(isDazzled || lab.Match.Cows.Any(cow => cow.OffendedSeconds > 0f));
            Assert.Equal(0f, lab.Match.Team(Side.Left)[0].DazzledSeconds);
            hits += isDazzled ? 1 : 0;
        }

        Assert.InRange(hits, 1, 12);
    }

    [Fact]
    public void Nobody_takes_the_ball_from_the_hands_of_a_goalkeeper()
    {
        var lab = new Lab(right: new CpuSquad(CpuProfile.Regular, 3));
        lab.Start();
        var keeper = lab.Match.Team(Side.Right)[0];
        var thief = lab.Match.Team(Side.Left)[1];
        lab.Give(keeper, new Vector2(1050f, 260f));
        thief.Position = new Vector2(1015f, 260f);
        lab.Commands[thief] = new PlayerCommand(Vector2.UnitX);
        lab.Run(3f, () => lab.Match.Carrier != keeper);

        // Measured as the ball leaves: after that, anybody may come close again.
        Assert.Null(lab.Match.Carrier);
        Assert.Same(keeper, lab.Match.Ball.LastKicker);
        Assert.True(Vector2.Distance(thief.Position, keeper.Position) > 60f);
    }

    [Fact]
    public void Missing_the_whole_goal_earns_popcorn()
    {
        var lab = new Lab(MatchRules.Default with { Pitch = Pitch.Dirt with { Cows = 0 } });
        var player = lab.Start();
        lab.Give(player, new Vector2(780f, 260f));
        lab.Commands[player] = new PlayerCommand(Vector2.Zero, ShootHeld: true);
        lab.Run(1f);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(1f, () => lab.Overs.Count > 0);

        Assert.Contains(lab.Match.Chaos.Flying, thing => thing.Kind == FlyingKind.Popcorn);
    }

    [Theory]
    [InlineData("pass")]
    [InlineData("shot")]
    [InlineData("cross")]
    public void The_watermelon_explodes_with_the_first_kick(string kick)
    {
        var lab = new Lab();
        var explosions = new List<WatermelonExploded>();
        lab.Bus.Subscribe<WatermelonExploded>(explosions.Add);
        var player = lab.Start();
        lab.Give(player, new Vector2(500f, 300f));
        var victim = lab.Match.Team(Side.Right)[1];
        victim.Position = new Vector2(550f, 320f);
        lab.Match.Chaos.Start(GagKind.PoppedBall);
        Assert.Equal(BallKind.Watermelon, lab.Match.Ball.Kind);

        lab.Commands[player] = new PlayerCommand(Vector2.UnitX, Pass: kick == "pass", ShootHeld: kick == "shot", Cross: kick == "cross");
        lab.Run(0.1f);
        lab.Commands[player] = PlayerCommand.Idle;
        lab.Run(Lab.Step * 2f);

        Assert.Equal(player, Assert.Single(explosions).Player);
        Assert.Equal(BallKind.Sock, lab.Match.Ball.Kind);
        Assert.Contains(lab.Falls, fall => fall.Player == victim && fall.Cause == FallCause.Pulp);
        Assert.DoesNotContain(lab.Falls, fall => fall.Player == player);

        lab.Run(21f);
        Assert.Equal(BallKind.Football, lab.Match.Ball.Kind);
        Assert.Single(explosions);
    }

    [Fact]
    public void A_watermelon_that_nobody_kicks_does_not_wait_forever()
    {
        var lab = new Lab();
        lab.Start();
        lab.Match.Chaos.Start(GagKind.PoppedBall);
        lab.Run(9f);

        Assert.Equal(BallKind.Sock, lab.Match.Ball.Kind);
    }

    [Fact]
    public void The_herd_leaves_and_the_resident_cow_stays()
    {
        var lab = new Lab(Rules(ChaosLevel.Serious));
        lab.Start();
        lab.Match.Chaos.Start(GagKind.Stampede);
        Assert.Equal(6, lab.Match.Cows.Count);
        lab.Run(8f);

        Assert.Single(lab.Match.Cows);
    }
}
