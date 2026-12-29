using System;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Settings;
using Xunit;

namespace VarzeaSoccer.Tests;

/// <summary>The grounds: data that every rule has to survive.</summary>
public class PitchTests
{
    /// <summary>One case per ground.</summary>
    public static TheoryData<PitchId> Grounds() => new(Enum.GetValues<PitchId>());

    private static Lab On(PitchId id) => new(MatchRules.Default with { Chaos = ChaosLevel.Serious, Pitch = Pitch.Of(id) with { Cows = 0 } });

    [Fact]
    public void The_list_is_in_the_order_of_the_names()
    {
        Assert.Equal(Enum.GetValues<PitchId>(), Pitch.All.Select(pitch => pitch.Id));
    }

    [Theory]
    [MemberData(nameof(Grounds))]
    public void A_ground_fits_on_the_screen_and_a_match_can_start_on_it(PitchId id)
    {
        var pitch = Pitch.Of(id);

        // 1280x720, centered at y = 380, below the scoreboard and above the fans.
        Assert.InRange(pitch.Width, 600f, 1220f);
        Assert.InRange(pitch.Height, 300f, 550f);
        Assert.False(pitch.IsWet(pitch.Center));
        Assert.False(pitch.IsWet(pitch.GoalOf(Side.Left)));
        Assert.False(pitch.IsWet(pitch.GoalOf(Side.Right)));
        Assert.All(pitch.Puddles, puddle =>
        {
            Assert.InRange(puddle.Center.X, puddle.RadiusX, pitch.Width - puddle.RadiusX);
            Assert.InRange(puddle.Center.Y, puddle.RadiusY, pitch.Height - puddle.RadiusY);
        });
    }

    [Theory]
    [MemberData(nameof(Grounds))]
    public void Computers_finish_a_match_and_score_on_every_ground(PitchId id)
    {
        var goals = 0;
        foreach (var size in new[] { MatchRules.MinPlayers, MatchRules.MaxPlayers })
        {
            for (var seed = 0; seed < 4; seed++)
            {
                var rules = MatchRules.Default with { Pitch = Pitch.Of(id), PlayersPerSide = size, HalfSeconds = 30f };
                var lab = new Lab(rules, new CpuSquad(CpuProfile.Regular, seed), new CpuSquad(CpuProfile.Regular, seed + 50));
                lab.Run(240f, () => lab.Match.Phase == MatchPhase.Finished);

                Assert.Equal(MatchPhase.Finished, lab.Match.Phase);
                goals += lab.Goals.Count;
            }
        }

        Assert.True(goals >= 4, $"Only {goals} goals in 8 matches.");
    }

    [Fact]
    public void A_puddle_stops_the_ball()
    {
        float Roll(PitchId id)
        {
            var lab = On(id);
            lab.Start();
            lab.Match.LoseBall(new Vector2(300f, 0f));
            lab.Match.Ball.Position = new Vector2(320f, 385f);
            lab.Run(0.8f);
            return lab.Match.Ball.Position.X;
        }

        Assert.True(Roll(PitchId.Flood) < Roll(PitchId.Dirt) - 60f);
    }

    [Fact]
    public void Some_of_the_people_who_run_into_a_puddle_fall_and_dry_ground_is_safe()
    {
        int Slips(PitchId id)
        {
            var lab = On(id);
            var player = lab.Start();
            for (var i = 0; i < 60; i++)
            {
                player.Reset(new Vector2(290f, 385f));
                lab.Commands[player] = new PlayerCommand(Vector2.UnitX);
                lab.Run(0.6f);
            }

            return lab.Falls.Count(fall => fall.Cause == FallCause.Mud);
        }

        Assert.InRange(Slips(PitchId.Flood), 1, 25);
        Assert.Equal(0, Slips(PitchId.Dirt));
    }

    [Fact]
    public void The_quick_match_is_played_on_the_chosen_ground()
    {
        var quick = new QuickMatchSettings { Ground = PitchId.Cage };
        Assert.Equal(PitchId.Cage, quick.ToRules().Pitch.Id);

        quick.Ground = (PitchId)99;
        quick.Sanitize();
        Assert.Equal(PitchId.Dirt, quick.Ground);
    }

    [Fact]
    public void Home_grounds_belong_to_teams_that_exist()
    {
        Assert.All(HomeGrounds.Special, tag => Assert.NotNull(TeamCatalog.Find(tag)));
        Assert.Equal(PitchId.Flood, HomeGrounds.Of("ALT"));
        Assert.Equal(PitchId.Dirt, HomeGrounds.Of("BAI"));
    }

    [Fact]
    public void A_national_championship_visits_every_ground()
    {
        foreach (var country in TeamCatalog.Originals.GroupBy(team => team.Country).Where(country => country.Count() == 20))
        {
            Assert.All(Enum.GetValues<PitchId>(), id => Assert.InRange(country.Count(team => HomeGrounds.Of(team.Tag) == id), 2, 4));
        }
    }
}
