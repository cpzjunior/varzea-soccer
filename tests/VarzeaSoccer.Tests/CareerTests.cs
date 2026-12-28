using System;
using System.IO;
using System.Linq;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Career;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Settings;
using Xunit;

namespace VarzeaSoccer.Tests;

public class CareerTests
{
    [Fact]
    public void Every_stage_accepts_every_team_of_its_country()
    {
        foreach (var country in CareerPath.Countries)
        {
            Assert.True(TeamCatalog.Of(country).All(CareerPath.Accepts));
            Assert.All(CareerPath.Of(country), stage => Assert.True(TeamCatalog.Of(country).All(Championship.Of(stage.Id).Accepts)));
        }

        Assert.DoesNotContain(TeamCatalog.Of("KR"), CareerPath.Accepts);
        Assert.Throws<ArgumentException>(() => new CareerProgress().Begin(TeamCatalog.Of("KR").First()));
    }

    [Fact]
    public void Stages_get_harder_and_need_more_reputation()
    {
        foreach (var path in CareerPath.Countries.Select(CareerPath.Of))
        {
            Assert.Equal(0, path[0].RequiredReputation);
            Assert.False(path[0].NeedsInvitation);
            foreach (var (easy, hard) in path.Zip(path.Skip(1)))
            {
                Assert.True(hard.RequiredReputation > easy.RequiredReputation);
                Assert.True(hard.RivalLevel > easy.RivalLevel);
                Assert.True(hard.Multiplier >= easy.Multiplier);
            }
        }
    }

    [Fact]
    public void Winning_the_first_tournament_opens_the_second()
    {
        var career = NewCareer();
        Assert.True(career.IsOpen(career.Stages()[0]));
        Assert.False(career.IsOpen(career.Stages()[1]));

        // The worst way to be champion: conceding in every match.
        career.Enter(career.Stages()[0], new Random(1));
        var reports = Enumerable.Range(0, 3).Select(_ => career.Record(new PlayerScore(2, 1), new Random(1))).ToArray();

        Assert.Equal(new[] { ChampionshipId.Churrasco }, career.Titles);
        Assert.Equal(55, career.Reputation);
        Assert.Equal(25, reports[2].Gain.Title);
        Assert.Equal(CareerRank.Baker, reports[2].NewRank);
        Assert.Equal(ChampionshipId.CopaBrasil, reports[2].Opened);
        Assert.Null(reports[0].Opened);
    }

    [Fact]
    public void The_last_stage_needs_the_title_of_the_one_before()
    {
        var career = NewCareer();
        var last = career.Stages()[^1];
        career.Reputation = 5000;
        Assert.True(career.LacksInvitation(last));
        Assert.False(career.IsOpen(last));

        career.Titles.Add(career.StageBefore(last).Id);
        Assert.True(career.IsOpen(last));
        Assert.False(career.DeservesEnding());

        career.Titles.Add(last.Id);
        Assert.True(career.DeservesEnding());
    }

    [Fact]
    public void A_shootout_counts_as_a_victory_or_a_defeat()
    {
        Assert.Equal(1, new PlayerScore(1, 1, false, 4, 3).Difference);
        Assert.Equal(-2, new PlayerScore(1, 1, false, 1, 3).Difference);
        Assert.Equal(0, new PlayerScore(1, 1).Difference);

        // Level without conceding, and then the penalties: the clean sheet is worth something.
        Assert.Equal(30, Reputation.ForMatch(1, 0, false, 2).Total);
        Assert.Equal(8, Reputation.ForMatch(0, 0, false, 2).Total);
        Assert.Equal(2, Reputation.ForMatch(-1, 3, false, 1).Total);
    }

    [Fact]
    public void Ranks_follow_the_reputation()
    {
        Assert.Equal(CareerRank.Unknown, Reputation.RankOf(0));
        Assert.Equal(CareerRank.Unknown, Reputation.RankOf(49));
        foreach (var rank in Enum.GetValues<CareerRank>())
        {
            Assert.Equal(rank, Reputation.RankOf(Reputation.PointsOf(rank)));
        }

        Assert.Null(Reputation.NextRankAt(CareerRank.Legend));
    }

    [Theory]
    [InlineData("BR", 45)]
    [InlineData("BR", 85)]
    [InlineData("AR", 45)]
    [InlineData("AR", 85)]
    [InlineData("IT", 45)]
    [InlineData("IT", 85)]
    [InlineData("EN", 45)]
    [InlineData("EN", 85)]
    [InlineData("ES", 45)]
    [InlineData("ES", 85)]
    [InlineData("PT", 45)]
    [InlineData("PT", 85)]
    [InlineData("FR", 45)]
    [InlineData("FR", 85)]
    [InlineData("DE", 45)]
    [InlineData("DE", 85)]
    [InlineData("NL", 45)]
    [InlineData("NL", 85)]
    public void Every_career_reaches_the_end_sooner_or_later(string country, int winChance)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            Assert.InRange(PlayWholeCareer(country, seed, winChance), 30, 3000);
        }
    }

    [Fact]
    public void A_career_survives_saving_and_loading()
    {
        var folder = Path.Combine(Path.GetTempPath(), "varzea-soccer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var store = new JsonFileStore<CareerSave>(new FileSaves(new SaveFolder(folder, IsTemporary: false)), "career.json", save => save.Sanitize());
            Assert.Null(store.Load().Progress.Team);

            var saved = new CareerSave { Progress = NewCareer() };
            saved.Progress.Enter(saved.Progress.Stages()[0], new Random(1));
            saved.Progress.Record(new PlayerScore(2, 0), new Random(1));
            saved.Progress.SeenChapters.Add(ChampionshipId.Churrasco);
            store.Save(saved);
            var loaded = store.Load().Progress;
            Assert.Equal(saved.Progress.Team, loaded.Team);
            Assert.Equal(15, loaded.Reputation);
            Assert.Equal(1, loaded.Run!.CurrentRound);
            Assert.Equal(saved.Progress.SeenChapters, loaded.SeenChapters);

            // A team without a career takes its championship away.
            saved.Progress.Team = TeamCatalog.Of("KR").First().Tag;
            store.Save(saved);
            loaded = store.Load().Progress;
            Assert.Null(loaded.Team);
            Assert.Null(loaded.Run);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Levels_in_between_mix_the_two_nearest_profiles()
    {
        Assert.Equal(CpuProfile.Rookie, CpuProfile.At(0f));
        Assert.Equal(CpuProfile.Regular, CpuProfile.At(1f));
        Assert.Equal(CpuProfile.Legend, CpuProfile.At(2f));
        Assert.InRange(CpuProfile.At(0.5f).Pace, CpuProfile.Rookie.Pace, CpuProfile.Regular.Pace);
        Assert.InRange(CpuProfile.At(1.6f).KeeperError, CpuProfile.Legend.KeeperError, CpuProfile.Regular.KeeperError);
        Assert.True(CpuProfile.At(-0.3f).AimError > CpuProfile.Rookie.AimError);
        Assert.True(CpuProfile.At(2.3f).AimError < CpuProfile.Legend.AimError);
        Assert.InRange(CpuProfile.At(9f).Pace, CpuProfile.Legend.Pace, 1f);
    }

    private static CareerProgress NewCareer(string country = "BR")
    {
        var career = new CareerProgress();
        career.Begin(TeamCatalog.Of(country).First());
        return career;
    }

    /// <summary>Always plays the last open stage. Returns the matches played.</summary>
    private static int PlayWholeCareer(string country, int seed, int winChance)
    {
        var random = new Random(seed);
        var career = NewCareer(country);
        var matches = 0;
        while (!career.DeservesEnding() && matches < 5000)
        {
            career.Enter(career.Stages().Last(career.IsOpen), random);
            while (!career.Run!.IsOver())
            {
                career.Record(random.Next(100) < winChance ? new PlayerScore(2, random.Next(2)) : new PlayerScore(0, 1), random);
                matches++;
            }

            career.Run = null;
        }

        return matches;
    }
}
