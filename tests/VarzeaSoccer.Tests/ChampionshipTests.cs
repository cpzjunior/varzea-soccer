using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using Xunit;

namespace VarzeaSoccer.Tests;

public class ChampionshipTests
{
    private const int Repetitions = 100;

    public static TheoryData<ChampionshipId> Ids => new(Enum.GetValues<ChampionshipId>());

    [Theory]
    [MemberData(nameof(Ids))]
    public void The_draw_fills_every_place_without_repeating_a_team(ChampionshipId id)
    {
        var championship = Championship.Of(id);
        foreach (var mine in TeamCatalog.All.Where(championship.Accepts))
        {
            var run = ChampionshipRun.Start(championship, mine, new Random(3));

            Assert.Equal(championship.Size, run.Teams.Distinct().Count());
            Assert.Contains(mine.Tag, run.Teams);
            Assert.NotNull(run.MyFixture());
            Assert.True(run.IsValid());
            foreach (var quota in championship.Quotas)
            {
                Assert.True(run.Teams.Count(tag => quota.Countries.Contains(TeamCatalog.Find(tag)!.Country)) >= quota.Places);
            }
        }
    }

    [Theory]
    [InlineData(ChampionshipId.Churrasco, 8)]
    [InlineData(ChampionshipId.CopaBrasil, 16)]
    [InlineData(ChampionshipId.CopaArgentina, 16)]
    [InlineData(ChampionshipId.Argentino, 20)]
    [InlineData(ChampionshipId.Asado, 8)]
    [InlineData(ChampionshipId.CoppaCampetto, 16)]
    [InlineData(ChampionshipId.CampionatoCampetto, 20)]
    [InlineData(ChampionshipId.Grigliata, 8)]
    [InlineData(ChampionshipId.MuddyPitch, 16)]
    [InlineData(ChampionshipId.SundayLeague, 20)]
    [InlineData(ChampionshipId.SundayRoast, 8)]
    [InlineData(ChampionshipId.CopaDescampado, 16)]
    [InlineData(ChampionshipId.LigaDescampado, 20)]
    [InlineData(ChampionshipId.Paella, 8)]
    [InlineData(ChampionshipId.TacaPelado, 16)]
    [InlineData(ChampionshipId.CampeonatoPelado, 20)]
    [InlineData(ChampionshipId.Sardinhada, 8)]
    [InlineData(ChampionshipId.CoupeTerrainVague, 16)]
    [InlineData(ChampionshipId.ChampionnatTerrainVague, 20)]
    [InlineData(ChampionshipId.Saucisson, 8)]
    [InlineData(ChampionshipId.BolzplatzPokal, 16)]
    [InlineData(ChampionshipId.BolzplatzLiga, 20)]
    [InlineData(ChampionshipId.Bratwurst, 8)]
    [InlineData(ChampionshipId.Trapveldbeker, 16)]
    [InlineData(ChampionshipId.Trapveldcompetitie, 20)]
    [InlineData(ChampionshipId.Bitterballen, 8)]
    [InlineData(ChampionshipId.Brasileiro, 20)]
    [InlineData(ChampionshipId.Americas, 32)]
    [InlineData(ChampionshipId.Campinhos, 32)]
    [InlineData(ChampionshipId.Europa, 32)]
    [InlineData(ChampionshipId.LiberaDores, 32)]
    [InlineData(ChampionshipId.Mundial, 32)]
    public void Every_championship_has_the_agreed_size(ChampionshipId id, int size) => Assert.Equal(size, Championship.Of(id).Size);

    [Fact]
    public void Every_championship_has_its_own_trophy()
    {
        Assert.All(Enum.GetValues<ChampionshipId>(), id => Assert.True(TrophyArt.Has(id), $"{id} has no trophy."));
    }

    [Fact]
    public void Brazilians_enter_the_cup_of_the_Americas_and_Europeans_do_not()
    {
        var americas = Championship.Of(ChampionshipId.Americas);

        Assert.True(TeamCatalog.Of("BR").All(americas.Accepts));
        Assert.True(TeamCatalog.Of("MX").All(americas.Accepts));
        Assert.DoesNotContain(TeamCatalog.Of("IT"), americas.Accepts);
        Assert.Throws<ArgumentException>(() => ChampionshipRun.Start(americas, TeamCatalog.Of("IT").First(), new Random(1)));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(20)]
    public void In_a_round_robin_everybody_meets_once_and_plays_at_home_about_half_the_time(int size)
    {
        var teams = Enumerable.Range(0, size).Select(i => $"T{i}").ToArray();
        var rounds = Schedule.RoundRobin(teams, 0);

        Assert.Equal(size - 1, rounds.Count);
        Assert.All(rounds, round => Assert.Equal(size, round.SelectMany(f => new[] { f.Home, f.Away }).Distinct().Count()));
        var pairs = rounds.SelectMany(round => round).Select(f => string.CompareOrdinal(f.Home, f.Away) < 0 ? f.Home + f.Away : f.Away + f.Home);
        Assert.Equal(size * (size - 1) / 2, pairs.Distinct().Count());
        Assert.All(teams, tag => Assert.InRange(rounds.SelectMany(round => round).Count(f => f.Home == tag), size / 2 - 1, size / 2));
    }

    [Fact]
    public void The_table_breaks_ties_by_victories_then_difference_then_goals_then_the_draw()
    {
        static Fixture Match(string home, int homeGoals, int awayGoals, string away) =>
            new() { Home = home, Away = away, HomeGoals = homeGoals, AwayGoals = awayGoals, IsPlayed = true };

        var fixtures = new[]
        {
            // WIN: 3 points and 1 victory. DRW: 3 points and none.
            Match("WIN", 1, 0, "X"), Match("X", 1, 0, "WIN"), Match("Y", 1, 0, "WIN"),
            Match("DRW", 0, 0, "X"), Match("DRW", 0, 0, "Y"), Match("DRW", 0, 0, "Z"),
        };
        Assert.Equal(new[] { "WIN", "DRW" }, Table.Of(new[] { "DRW", "WIN" }, fixtures).Select(row => row.Tag));

        fixtures = new[] { Match("A", 2, 0, "X"), Match("B", 1, 0, "Y"), Match("C", 3, 2, "Z"), Match("D", 1, 0, "W") };
        var table = Table.Of(new[] { "D", "B", "C", "A" }, fixtures);
        Assert.Equal(new[] { "A", "C", "D", "B" }, table.Select(row => row.Tag));
        Assert.Equal(3, table[0].Points);
        Assert.Equal(1, table[1].Difference);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_championship_reaches_a_champion_whatever_happens(ChampionshipId id)
    {
        var championship = Championship.Of(id);
        var candidates = TeamCatalog.All.Where(championship.Accepts).ToArray();
        for (var seed = 0; seed < Repetitions; seed++)
        {
            var random = new Random(seed);
            var run = ChampionshipRun.Start(championship, candidates[seed % candidates.Length], random);
            var matches = 0;
            while (!run.IsOver())
            {
                Assert.True(run.IsValid());
                Win(run, random.Next(3) > 0, random);
                matches++;
            }

            Assert.Contains(run.Champion()!, run.Teams);
            Assert.InRange(matches, 1, 19);
            Assert.All(run.Rounds.SelectMany(round => round.Fixtures), fixture => Assert.True(fixture.IsPlayed));
            Assert.All(run.Rounds.Where(round => round.Stage != Stage.Group).SelectMany(round => round.Fixtures), fixture => Assert.NotNull(fixture.Winner()));
        }
    }

    [Theory]
    [InlineData(ChampionshipId.CopaBrasil, 4)]
    [InlineData(ChampionshipId.Brasileiro, 19)]
    [InlineData(ChampionshipId.Americas, 5)]
    [InlineData(ChampionshipId.LiberaDores, 7)]
    public void Winning_every_match_makes_a_champion(ChampionshipId id, int matches)
    {
        var championship = Championship.Of(id);
        var random = new Random(9);
        var run = ChampionshipRun.Start(championship, TeamCatalog.Of("BR").First(), random);
        for (var i = 0; i < matches; i++)
        {
            Assert.False(run.IsOver());
            Win(run, true, random);
        }

        Assert.Equal(run.MyTeam, run.Champion());
    }

    [Fact]
    public void Losing_a_knockout_match_ends_the_championship()
    {
        var run = ChampionshipRun.Start(Championship.Of(ChampionshipId.CopaBrasil), TeamCatalog.Of("BR").First(), new Random(2));
        Win(run, false, new Random(2));

        Assert.True(run.IsOver());
        Assert.Equal(Stage.RoundOf16, run.MyLastStage());
        Assert.NotEqual(run.MyTeam, run.Champion());
    }

    [Fact]
    public void Teams_of_the_same_group_can_only_meet_again_in_the_final()
    {
        for (var seed = 0; seed < Repetitions; seed++)
        {
            var random = new Random(seed);
            var run = ChampionshipRun.Start(Championship.Of(ChampionshipId.LiberaDores), TeamCatalog.Of("AR").First(), random);
            while (!run.IsOver())
            {
                Win(run, true, random);
            }

            var knockouts = run.Rounds.Where(round => round.Stage is not Stage.Group and not Stage.Final).SelectMany(round => round.Fixtures);
            Assert.All(knockouts, fixture => Assert.DoesNotContain(run.Groups, group => group.Contains(fixture.Home) && group.Contains(fixture.Away)));
        }
    }

    [Fact]
    public void A_knockout_match_cannot_be_recorded_as_a_draw()
    {
        var run = ChampionshipRun.Start(Championship.Of(ChampionshipId.CopaBrasil), TeamCatalog.Of("BR").First(), new Random(2));

        Assert.Throws<ArgumentException>(() => run.Complete(new PlayerScore(1, 1), new Random(1)));
    }

    [Fact]
    public void A_championship_in_progress_survives_saving_and_loading()
    {
        var folder = Path.Combine(Path.GetTempPath(), "varzea-soccer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var store = new JsonFileStore<ChampionshipSave>(new FileSaves(new SaveFolder(folder, IsTemporary: false)), "championship.json", save => save.Sanitize());
            var random = new Random(4);
            var saved = new ChampionshipSave { Run = ChampionshipRun.Start(Championship.Of(ChampionshipId.LiberaDores), TeamCatalog.Of("UY").First(), random) };
            Win(saved.Run, true, random);
            store.Save(saved);
            var loaded = store.Load().Run!;

            Assert.Equal(saved.Run.CurrentRound, loaded.CurrentRound);
            Assert.Equal(saved.Run.MyFixture()!.Home, loaded.MyFixture()!.Home);
            for (var group = 0; group < 8; group++)
            {
                Assert.Equal(saved.Run.TableOf(group), loaded.TableOf(group));
            }

            // A save edited by hand, or from a version with other teams, is dropped.
            saved.Run.Teams[0] = "???";
            saved.Championship = ChampionshipId.Campinhos;
            saved.Team = "PIN";
            store.Save(saved);
            var broken = store.Load();
            Assert.Null(broken.Run);
            Assert.True(Championship.Of(ChampionshipId.Campinhos).Accepts(TeamCatalog.Find(broken.Team)!));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The player wins or loses the next match.</summary>
    private static void Win(ChampionshipRun run, bool wins, Random random) =>
        run.Complete(new PlayerScore(wins ? 2 : 0, wins ? 0 : 2), random);
}

public class ShootoutTests
{
    [Fact]
    public void It_always_ends_with_the_score_of_a_winner()
    {
        for (var seed = 0; seed < 500; seed++)
        {
            var random = new Random(seed);
            var shootout = new Shootout(random);
            var kicks = 0;
            while (shootout.Winner is null)
            {
                shootout.Kick(random.Next(-1, 2), random.NextSingle(), random.Next(-1, 2));
                Assert.InRange(shootout.KicksOf(Side.Left).Count - shootout.KicksOf(Side.Right).Count, -1, 1);
                Assert.True(++kicks < 200);
            }

            Assert.True(shootout.GoalsOf(shootout.Winner.Value) > shootout.GoalsOf(shootout.Winner.Value.Opponent()));
            Assert.Throws<InvalidOperationException>(() => shootout.Kick(0, 0.5f, 0));
        }
    }

    [Fact]
    public void It_stops_as_soon_as_nobody_can_catch_up()
    {
        var shootout = new Shootout(new Random(1));
        var first = shootout.Kicker;
        for (var i = 0; i < 6; i++)
        {
            Assert.Null(shootout.Winner);

            // The first team always scores and the second one always kicks it to the street.
            shootout.Kick(-1, shootout.Kicker == first ? 0.6f : 1f, 1);
        }

        Assert.Equal(first, shootout.Winner);
    }

    [Fact]
    public void In_sudden_death_both_teams_kick_before_it_ends()
    {
        var shootout = new Shootout(new Random(1));
        for (var i = 0; i < 10; i++)
        {
            shootout.Kick(-1, 0.6f, 1);
        }

        Assert.True(shootout.IsSuddenDeath);
        Assert.Null(shootout.Winner);
        var first = shootout.Kicker;
        shootout.Kick(-1, 0.6f, 1);
        Assert.Null(shootout.Winner);
        shootout.Kick(-1, 1f, 1);
        Assert.Equal(first, shootout.Winner);
    }

    [Fact]
    public void A_good_shot_to_the_other_corner_is_always_a_goal()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            Assert.Equal(PenaltyOutcome.Goal, new Shootout(new Random(seed)).Kick(-1, 0.6f, 1));
            Assert.Equal(PenaltyOutcome.Saved, new Shootout(new Random(seed)).Kick(0, 0.1f, 0));
            Assert.Equal(PenaltyOutcome.Over, new Shootout(new Random(seed)).Kick(1, 1f, 0));
        }
    }
}
