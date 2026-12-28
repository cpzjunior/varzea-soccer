using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Teams;
using Xunit;

namespace VarzeaSoccer.Tests;

public class TeamCatalogTests
{
    [Fact]
    public void Tags_are_unique_and_have_three_letters()
    {
        Assert.Equal(TeamCatalog.All.Count, TeamCatalog.All.Select(team => team.Tag).Distinct().Count());
        Assert.All(TeamCatalog.All, team => Assert.Matches("^[A-Z]{3}$", team.Tag));
    }

    [Fact]
    public void There_are_203_teams_and_the_ones_of_a_country_are_together()
    {
        Assert.Equal(203, TeamCatalog.All.Count);
        Assert.Equal(24, TeamCatalog.Countries.Count);
        Assert.Equal(20, TeamCatalog.Of("BR").Count());
        Assert.Equal(20, TeamCatalog.Of("AR").Count());
        Assert.Equal(20, TeamCatalog.Of("IT").Count());
        Assert.Equal(20, TeamCatalog.Of("EN").Count());
        Assert.Equal(20, TeamCatalog.Of("ES").Count());
        Assert.Equal(20, TeamCatalog.Of("PT").Count());
        Assert.Equal(20, TeamCatalog.Of("FR").Count());
        Assert.Equal(20, TeamCatalog.Of("DE").Count());
        Assert.Equal(20, TeamCatalog.Of("NL").Count());
        Assert.Equal(TeamCatalog.All, TeamCatalog.Countries.SelectMany(TeamCatalog.Of));
    }

    [Fact]
    public void In_every_match_the_kits_can_be_told_apart()
    {
        foreach (var home in TeamCatalog.All)
        {
            foreach (var away in TeamCatalog.All.Where(team => team != home))
            {
                var kits = Kit.Choose(home, away);
                Assert.Equal(home.FirstKit, kits.Home);
                Assert.False(Kit.Clash(kits.Home, kits.Away), $"{home.Tag} x {away.Tag}: {kits}");
            }
        }
    }

    [Fact]
    public void Visitors_only_change_when_they_have_to()
    {
        var lampreia = TeamCatalog.Find("LAM")!;
        var riverLeche = TeamCatalog.Find("LEC")!;
        var pinscher = TeamCatalog.Find("PIN")!;

        Assert.Equal((KitColor.White, KitColor.Red), Kit.Choose(lampreia, riverLeche));
        Assert.Equal((KitColor.White, KitColor.Black), Kit.Choose(riverLeche, lampreia));
        Assert.Equal((KitColor.White, KitColor.Blue), Kit.Choose(lampreia, pinscher));
    }
}

public class FormationTests
{
    [Fact]
    public void Both_teams_mirror_each_other_in_every_size()
    {
        for (var size = MatchRules.MinPlayers; size <= MatchRules.MaxPlayers; size++)
        {
            for (var i = 0; i < size; i++)
            {
                var left = Formation.Position(Pitch.Dirt, Side.Left, i, size);
                var right = Formation.Position(Pitch.Dirt, Side.Right, i, size);
                Assert.Equal(Pitch.Dirt.Width, left.X + right.X, 2);
                Assert.Equal(left.Y, right.Y);
                Assert.True(left.X < Pitch.Dirt.Width / 2f);
            }
        }
    }
}

public class SquadTests
{
    [Fact]
    public void Control_follows_the_ball_and_the_pass_button_changes_player()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        var player = lab.Start();
        lab.Run(Lab.Step);
        Assert.Equal(player, squad.Selected);

        lab.Match.GiveBall(lab.Match.Team(Side.Right)[1]);
        lab.Run(Lab.Step);
        var before = squad.Selected;
        input = default(HumanInput) with { PassPressed = true };
        lab.Run(Lab.Step);

        Assert.NotEqual(before, squad.Selected);
        Assert.False(squad.Selected!.IsKeeper);
    }

    [Fact]
    public void Each_press_goes_to_another_player_until_everybody_had_a_turn()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        lab.Match.GiveBall(lab.Match.Team(Side.Right)[1]);
        lab.Run(Lab.Step);

        var turns = new List<Footballer> { squad.Selected! };
        var outfield = lab.Match.Team(Side.Left).Count - 1;
        for (var i = 1; i < outfield; i++)
        {
            input = default(HumanInput) with { PassPressed = true };
            lab.Run(Lab.Step);
            turns.Add(squad.Selected!);
            input = default;
            lab.Run(Lab.Step * 6f);
        }

        Assert.Equal(outfield, turns.Distinct().Count());
    }

    [Fact]
    public void Control_leaves_a_player_on_the_ground()
    {
        var squad = new HumanSquad(() => default, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        lab.Match.GiveBall(lab.Match.Team(Side.Right)[1]);
        lab.Run(Lab.Step);
        var fallen = squad.Selected!;
        fallen.State = BodyState.Down;
        fallen.StateSeconds = 1f;
        lab.Run(Lab.Step);

        Assert.NotEqual(fallen, squad.Selected);
    }

    [Fact]
    public void Control_jumps_to_somebody_much_closer_but_never_right_after_the_button()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        var rival = lab.Match.Team(Side.Right)[1];
        lab.Give(rival, new Vector2(700f, 260f));
        lab.Run(Lab.Step);
        input = default(HumanInput) with { PassPressed = true };
        lab.Run(Lab.Step);
        input = default;
        var chosen = squad.Selected!;
        var other = lab.Match.Team(Side.Left).First(player => !player.IsKeeper && player != chosen);
        void Place()
        {
            chosen.Position = new Vector2(120f, 60f);
            other.Position = new Vector2(600f, 260f);
            rival.Position = new Vector2(700f, 260f);
        }

        Place();
        lab.Run(0.5f, () => { Place(); return false; });
        Assert.Equal(chosen, squad.Selected);
        lab.Run(1.5f, () => { Place(); return squad.Selected != chosen; });
        Assert.NotEqual(chosen, squad.Selected);
    }

    [Fact]
    public void Two_defenders_react_to_a_rival_running_at_them()
    {
        var lab = new Lab(right: new CpuSquad(CpuProfile.Regular, 3));
        var player = lab.Start();
        var rivals = lab.Match.Team(Side.Right);
        lab.Give(player, new Vector2(500f, 260f));
        rivals[1].Position = new Vector2(700f, 220f);
        rivals[2].Position = new Vector2(760f, 330f);
        rivals[3].Position = new Vector2(1000f, 60f);
        rivals[4].Position = new Vector2(1000f, 460f);
        lab.Run(0.9f);

        // One goes for the ball, and the next one steps up to cover instead of running home.
        Assert.True(Vector2.Distance(rivals[1].Position, player.Position) < 70f);
        Assert.True(rivals[2].Position.X < 700f);
    }

    [Fact]
    public void Somebody_else_goes_when_the_controlled_player_stands_still()
    {
        var squad = new HumanSquad(() => default, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        lab.Give(lab.Match.Team(Side.Right)[1], new Vector2(500f, 300f));
        lab.Match.Team(Side.Left)[1].Position = new Vector2(400f, 300f);
        lab.Match.Team(Side.Left)[2].Position = new Vector2(330f, 200f);
        lab.Run(3f, () => lab.Match.Carrier?.Side == Side.Left);

        Assert.Equal(Side.Left, lab.Match.Carrier?.Side);
    }

    [Fact]
    public void Defenders_ahead_of_a_far_ball_do_not_run_back()
    {
        var lab = new Lab(left: new CpuSquad(CpuProfile.Regular, 1));
        lab.Start();
        lab.Give(lab.Match.Team(Side.Right)[1], new Vector2(900f, 300f));
        var defenders = lab.Match.Team(Side.Left).Skip(1).ToArray();
        for (var i = 0; i < defenders.Length; i++)
        {
            defenders[i].Position = new Vector2(420f, 60f + i * 130f);
        }

        lab.Run(1f);

        Assert.All(defenders, defender => Assert.True(defender.Position.X > 410f));
        Assert.True(defenders.Max(defender => defender.Position.Y) - defenders.Min(defender => defender.Position.Y) < 330f);
    }

    [Fact]
    public void The_receiver_meets_the_pass_even_if_the_stick_points_away()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        var player = lab.Match.Team(Side.Left)[1];
        var mate = lab.Match.Team(Side.Left)[2];
        lab.Give(player, new Vector2(300f, 300f));
        mate.Position = new Vector2(560f, 240f);
        input = new HumanInput(Vector2.UnitX, PassPressed: true, ShootHeld: false, CrossPressed: false);
        lab.Match.Step(Lab.Step);
        input = input with { PassPressed = false };
        lab.Run(2f, () => lab.Match.Carrier is not null);

        Assert.Equal(mate, lab.Match.Carrier);
    }

    [Fact]
    public void After_a_dummy_the_person_controls_who_gets_the_ball()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        var team = lab.Match.Team(Side.Left);
        lab.Give(team[1], new Vector2(300f, 260f));
        team[2].Position = new Vector2(480f, 260f);
        team[3].Position = new Vector2(720f, 280f);
        input = new HumanInput(Vector2.UnitX, PassPressed: true, ShootHeld: false, CrossPressed: false);
        lab.Match.Step(Lab.Step);
        Assert.Equal(team[2], lab.Match.Receiver);

        input = default(HumanInput) with { DummyPressed = true };
        lab.Run(2f, () => lab.Match.Receiver != team[2]);
        input = default;
        lab.Run(2f, () => lab.Match.Carrier is not null);

        Assert.Equal(team[3], lab.Match.Carrier);
        Assert.Equal(team[3], squad.Selected);
    }

    [Fact]
    public void Marking_chases_and_steals_but_does_not_turn_into_a_shot()
    {
        var input = default(HumanInput);
        var squad = new HumanSquad(() => input, new CpuSquad(CpuProfile.Regular, 1));
        var lab = new Lab(left: squad);
        lab.Start();
        var rival = lab.Match.Team(Side.Right)[1];
        lab.Give(rival, new Vector2(600f, 300f));
        foreach (var mate in lab.Match.Team(Side.Left).Skip(2))
        {
            mate.Position = new Vector2(80f, 60f + mate.Index * 50f);
        }

        var marker = lab.Match.Team(Side.Left)[1];
        marker.Position = new Vector2(480f, 300f);
        input = default(HumanInput) with { ShootHeld = true };
        lab.Run(3f, () => lab.Match.Carrier?.Side == Side.Left);
        Assert.Equal(marker, lab.Match.Carrier);

        // Still holding the button: no charge until it is released and pressed again.
        lab.Run(0.3f);
        Assert.Equal(0f, marker.Charge);
        input = default;
        lab.Run(Lab.Step * 2f);
        Assert.Equal(marker, lab.Match.Carrier);
        input = default(HumanInput) with { ShootHeld = true };
        lab.Run(0.2f);
        Assert.True(marker.Charge > 0f);
    }

    [Fact]
    public void Better_profiles_win_more()
    {
        static int Difference(CpuProfile left, CpuProfile right)
        {
            var total = 0;
            for (var seed = 0; seed < 8; seed++)
            {
                var lab = new Lab(MatchRules.Default with { HalfSeconds = 60f }, new CpuSquad(left, seed), new CpuSquad(right, seed + 50));
                lab.Run(400f, () => lab.Match.Phase == MatchPhase.Finished);
                total += lab.Match.LeftGoals - lab.Match.RightGoals;
            }

            return total;
        }

        Assert.True(Difference(CpuProfile.Regular, CpuProfile.Rookie) > 5);
        Assert.True(Difference(CpuProfile.Legend, CpuProfile.Regular) > 5);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    public void Every_team_size_plays_a_whole_match(int size)
    {
        var lab = new Lab(MatchRules.Default with { PlayersPerSide = size, HalfSeconds = 30f }, new CpuSquad(CpuProfile.Regular, 1), new CpuSquad(CpuProfile.Regular, 2));
        lab.Run(200f, () => lab.Match.Phase == MatchPhase.Finished);

        Assert.Equal(MatchPhase.Finished, lab.Match.Phase);
        Assert.All(lab.Match.Team(Side.Left), player => Assert.False(float.IsNaN(player.Position.X)));
    }
}
