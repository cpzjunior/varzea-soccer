using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core.Championships;

/// <summary>How a match of the player ended.</summary>
/// <param name="Mine">Goals of the player's team.</param>
/// <param name="Rival">Goals of the rival.</param>
/// <param name="IsGolden">True if a golden goal decided it.</param>
/// <param name="MyPenalties">Penalties scored by the player's team.</param>
/// <param name="RivalPenalties">Penalties scored by the rival.</param>
public sealed record PlayerScore(int Mine, int Rival, bool IsGolden = false, int MyPenalties = 0, int RivalPenalties = 0)
{
    /// <summary>Above 0 if the player won, counting the penalties.</summary>
    public int Difference => Mine != Rival ? Mine - Rival : MyPenalties - RivalPenalties;
}

/// <summary>
/// A championship being played. It only has data that can be saved; everything else (table,
/// champion, next match) is worked out from it.
/// </summary>
public sealed class ChampionshipRun
{
    /// <summary>Which championship.</summary>
    public ChampionshipId Id { get; set; }

    /// <summary>Tag of the player's team.</summary>
    public string MyTeam { get; set; } = string.Empty;

    /// <summary>Tags of every team, in the order of the draw.</summary>
    public List<string> Teams { get; set; } = new();

    /// <summary>Tags of each group, or empty.</summary>
    public List<List<string>> Groups { get; set; } = new();

    /// <summary>Every round known so far: the knockout ones appear as the teams qualify.</summary>
    public List<Round> Rounds { get; set; } = new();

    /// <summary>Round to be played; equal to the number of rounds when it is over.</summary>
    public int CurrentRound { get; set; }

    /// <summary>The championship.</summary>
    /// <remarks>A method, and not a property, so the save does not include it.</remarks>
    public Championship Championship() => Championships.Championship.Of(Id);

    /// <summary>True when there is a champion.</summary>
    public bool IsOver() => CurrentRound >= Rounds.Count;

    /// <summary>The next match of the player, or null when it is over for them.</summary>
    public Fixture? MyFixture() => IsOver() ? null : Rounds[CurrentRound].Fixtures.FirstOrDefault(fixture => fixture.Has(MyTeam));

    /// <summary>True if the current match cannot end in a draw.</summary>
    public bool NeedsWinner() => !IsOver() && Rounds[CurrentRound].Stage != Stage.Group;

    /// <summary>Draws the teams and the first matches.</summary>
    /// <param name="championship">Which one.</param>
    /// <param name="myTeam">The player's team, which always gets a place.</param>
    /// <param name="random">The luck.</param>
    public static ChampionshipRun Start(Championship championship, Team myTeam, Random random)
    {
        if (!championship.Accepts(myTeam))
        {
            throw new ArgumentException($"{myTeam.Tag} cannot enter {championship.Name}.", nameof(myTeam));
        }

        var run = new ChampionshipRun { Id = championship.Id, MyTeam = myTeam.Tag };
        var chosen = new List<Team>();
        var hasMine = false;
        foreach (var quota in championship.Quotas)
        {
            var isMine = !hasMine && quota.Countries.Contains(myTeam.Country);
            hasMine |= isMine;
            chosen.AddRange(TeamCatalog.All
                .Where(team => quota.Countries.Contains(team.Country) && (team != myTeam || isMine))
                .OrderBy(team => team == myTeam ? -1 : random.Next())
                .Take(quota.Places));
        }

        run.Teams = chosen.OrderBy(_ => random.Next()).Select(team => team.Tag).ToList();
        if (championship.Groups == 0)
        {
            run.Rounds.Add(Schedule.Knockout(run.Teams, random));
            return run;
        }

        run.DrawGroups(championship.Groups);
        return run;
    }

    /// <summary>
    /// Writes the result of the player's match, plays the others, and prepares the next round.
    /// Once the player is out, the rest of the championship happens at once.
    /// </summary>
    /// <param name="score">How the player's match ended.</param>
    /// <param name="random">The luck of the others.</param>
    public void Complete(PlayerScore score, Random random)
    {
        var fixture = MyFixture() ?? throw new InvalidOperationException("There is no match to complete.");
        var isHome = fixture.Home == MyTeam;
        fixture.HomeGoals = isHome ? score.Mine : score.Rival;
        fixture.AwayGoals = isHome ? score.Rival : score.Mine;
        fixture.HomePenalties = isHome ? score.MyPenalties : score.RivalPenalties;
        fixture.AwayPenalties = isHome ? score.RivalPenalties : score.MyPenalties;
        fixture.IsGolden = score.IsGolden;
        fixture.IsPlayed = true;
        if (NeedsWinner() && fixture.Winner() is null)
        {
            throw new ArgumentException("A knockout match needs a winner.");
        }

        do
        {
            PlayTheOthers(random);
        }
        while (!IsOver() && MyFixture() is null);
    }

    /// <summary>Tag of the champion, or null while nobody is.</summary>
    public string? Champion() =>
        !IsOver() || Rounds.Count == 0 ? null
        : Rounds[^1].Stage == Stage.Final ? Rounds[^1].Fixtures[0].Winner()
        : TableOf(0)[0].Tag;

    /// <summary>Table of a group.</summary>
    /// <param name="group">Number of the group.</param>
    public IReadOnlyList<TableRow> TableOf(int group) =>
        Table.Of(Groups[group], Rounds.Where(round => round.Stage == Stage.Group).SelectMany(round => round.Fixtures).Where(fixture => fixture.Group == group));

    /// <summary>Last stage where the player's team appears.</summary>
    public Stage MyLastStage() => Rounds.Last(round => round.Fixtures.Any(fixture => fixture.Has(MyTeam))).Stage;

    /// <summary>
    /// True if a loaded save makes sense: teams that exist, and a round to play or a champion.
    /// </summary>
    public bool IsValid() =>
        Enum.IsDefined(Id) && Teams.Count == Championship().Size && Teams.Contains(MyTeam) && Teams.All(tag => TeamCatalog.Find(tag) is not null)
        && Rounds.Count > 0 && CurrentRound >= 0 && CurrentRound <= Rounds.Count
        && Rounds.All(round => round.Fixtures.Count > 0 && round.Fixtures.All(fixture => Teams.Contains(fixture.Home) && Teams.Contains(fixture.Away)))
        && Groups.Count == Championship().Groups && (IsOver() || MyFixture() is not null);

    /// <summary>
    /// Deals the teams like cards, one per group, country by country: two teams of the same
    /// country only meet in a group when there are more of them than groups.
    /// </summary>
    private void DrawGroups(int count)
    {
        var byCountry = Teams.GroupBy(tag => TeamCatalog.Find(tag)!.Country).OrderByDescending(country => country.Count()).SelectMany(country => country).ToArray();
        Groups = Enumerable.Range(0, count).Select(group => byCountry.Where((_, i) => i % count == group).ToList()).ToList();
        foreach (var group in Groups)
        {
            // Back to the order of the draw, which also breaks ties.
            group.Sort((a, b) => Teams.IndexOf(a).CompareTo(Teams.IndexOf(b)));
        }

        var schedules = Groups.Select(Schedule.RoundRobin).ToArray();
        for (var i = 0; i < schedules[0].Count; i++)
        {
            Rounds.Add(new Round { Stage = Stage.Group, Fixtures = schedules.SelectMany(schedule => schedule[i]).ToList() });
        }
    }

    /// <summary>Finishes the current round and draws the next one if there is one.</summary>
    private void PlayTheOthers(Random random)
    {
        var round = Rounds[CurrentRound];
        foreach (var fixture in round.Fixtures.Where(fixture => !fixture.IsPlayed))
        {
            ScoreSimulator.Play(fixture, round.Stage != Stage.Group, random, TeamCatalog.Find(fixture.Home)!.Strength, TeamCatalog.Find(fixture.Away)!.Strength);
        }

        CurrentRound++;
        if (CurrentRound < Rounds.Count || round.Stage == Stage.Final || !Championship().HasKnockout)
        {
            return;
        }

        var qualified = round.Stage == Stage.Group ? Qualified() : round.Fixtures.Select(fixture => fixture.Winner()!).ToArray();
        Rounds.Add(Schedule.Knockout(qualified, random));
    }

    /// <summary>
    /// First of a group against the second of its neighbor. The two teams of a group go to
    /// opposite halves of the bracket, so they can only meet again in the final.
    /// </summary>
    private string[] Qualified()
    {
        var tables = Enumerable.Range(0, Groups.Count).Select(TableOf).ToArray();
        var firstHalf = new List<string>();
        var secondHalf = new List<string>();
        for (var i = 0; i < tables.Length; i += 2)
        {
            firstHalf.Add(tables[i][0].Tag);
            firstHalf.Add(tables[i + 1][1].Tag);
            secondHalf.Add(tables[i + 1][0].Tag);
            secondHalf.Add(tables[i][1].Tag);
        }

        return firstHalf.Concat(secondHalf).ToArray();
    }
}
