using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Scenes;
using VarzeaSoccer.Settings;
using Xunit;

namespace VarzeaSoccer.Tests;

/// <summary>Better and worse teams, and the newspaper that notices.</summary>
public class StrengthTests
{
    [Fact]
    public void Every_team_has_a_strength_and_they_are_not_all_the_same()
    {
        Assert.All(TeamCatalog.Originals, team => Assert.InRange(team.Strength, 20, TeamStrength.Max));
        Assert.True(TeamCatalog.Originals.Max(team => team.Strength) - TeamCatalog.Originals.Min(team => team.Strength) > 40);
        Assert.InRange(TeamCatalog.Originals.Average(team => team.Strength), TeamStrength.Average - 5, TeamStrength.Average + 5);
    }

    [Fact]
    public void Strength_changes_the_body_a_little_and_an_average_team_not_at_all()
    {
        Assert.Equal(1f, TeamStrength.Body(TeamStrength.Average));
        Assert.Equal(0f, TeamStrength.Skill(TeamStrength.Average));
        Assert.InRange(TeamStrength.Body(100), 1.01f, 1.07f);
        Assert.InRange(TeamStrength.Body(0), 0.93f, 0.99f);
    }

    [Fact]
    public void A_strong_team_runs_faster()
    {
        float Run(int strength)
        {
            var lab = new Lab(MatchRules.Default with { Chaos = ChaosLevel.Serious, Pitch = Pitch.Dirt with { Cows = 0 }, LeftStrength = strength });
            var player = lab.Start();
            player.Position = new Vector2(100f, 300f);
            lab.Commands[player] = new PlayerCommand(Vector2.UnitX);
            lab.Run(1f);
            return player.Position.X;
        }

        Assert.True(Run(100) > Run(60));
        Assert.True(Run(60) > Run(20));
    }

    [Fact]
    public void The_favorite_usually_wins_but_not_always()
    {
        var random = new Random(4);
        var wins = 0;
        for (var i = 0; i < 1000; i++)
        {
            var fixture = new Fixture { Home = "A", Away = "B" };
            ScoreSimulator.Play(fixture, needsWinner: true, random, 90, 60);
            wins += fixture.Winner() == "A" ? 1 : 0;
        }

        Assert.InRange(wins, 650, 930);
    }

    [Fact]
    public void The_player_can_edit_a_strength_and_nonsense_is_fixed()
    {
        var edits = new TeamEdits { Teams = { ["TAP"] = new TeamEdit { Strength = 400 } } };
        edits.Sanitize();
        Assert.Equal(TeamStrength.Max, edits.EditedTeams().First(team => team.Tag == "TAP").Strength);
    }

    [Theory]
    [InlineData(1, false, false, 0, HeadlineKind.Won)]
    [InlineData(-1, false, false, 0, HeadlineKind.Lost)]
    [InlineData(4, false, false, 0, HeadlineKind.BigWin)]
    [InlineData(-4, false, false, 0, HeadlineKind.BigLoss)]
    [InlineData(1, true, false, 0, HeadlineKind.GoldenWon)]
    [InlineData(-1, false, true, 0, HeadlineKind.PenaltiesLost)]
    [InlineData(1, false, false, -30, HeadlineKind.UpsetWon)]
    [InlineData(-1, false, false, 30, HeadlineKind.UpsetLost)]
    public void The_newspaper_notices_what_was_special(int difference, bool isGolden, bool hadPenalties, int gap, HeadlineKind expected)
    {
        var news = new MatchNews(difference, false, isGolden, hadPenalties, gap, false, PitchId.Dirt);
        Assert.Contains(expected, Kinds(news));
    }

    [Fact]
    public void A_title_is_always_the_story_and_a_ground_only_sometimes()
    {
        Assert.Equal(new[] { HeadlineKind.Title }, Kinds(new MatchNews(5, false, false, false, -40, true, PitchId.Cage)));
        Assert.Equal(new[] { HeadlineKind.Draw, HeadlineKind.Goalless, HeadlineKind.Flood }, Kinds(new MatchNews(0, true, false, false, 0, false, PitchId.Flood)));
    }

    private static IEnumerable<HeadlineKind> Kinds(MatchNews news)
    {
        var random = new Random(1);
        return Enumerable.Range(0, 200).Select(_ => Headlines.Choose(news, random)).Distinct().Order();
    }
}
