using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core.Career;

/// <summary>What a match changed in the career.</summary>
/// <param name="Gain">Reputation earned.</param>
/// <param name="NewRank">The new rank, or null if it is the same.</param>
/// <param name="Opened">A stage that has just opened, or null.</param>
public sealed record CareerReport(ReputationGain Gain, CareerRank? NewRank, ChampionshipId? Opened);

/// <summary>Everything the career remembers. A plain class, because it is saved as JSON.</summary>
public sealed class CareerProgress
{
    /// <summary>Tag of the team, or null before it is chosen.</summary>
    public string? Team { get; set; }

    /// <summary>Reputation; it only grows.</summary>
    public int Reputation { get; set; }

    /// <summary>Titles won, in order, repeated ones included.</summary>
    public List<ChampionshipId> Titles { get; set; } = new();

    /// <summary>Stages whose chapter was already read.</summary>
    public List<ChampionshipId> SeenChapters { get; set; } = new();

    /// <summary>True after reading the end of the story.</summary>
    public bool HasSeenEnding { get; set; }

    /// <summary>The championship in progress, or null.</summary>
    public ChampionshipRun? Run { get; set; }

    /// <summary>Stages of the team, in order.</summary>
    public IReadOnlyList<CareerStage> Stages() =>
        TeamCatalog.Find(Team) is { } team ? CareerPath.Of(team.Country) : Array.Empty<CareerStage>();

    /// <summary>Current rank.</summary>
    public CareerRank Rank() => Career.Reputation.RankOf(Reputation);

    /// <summary>True if the title of the previous stage is still missing.</summary>
    /// <param name="stage">A stage of this career.</param>
    public bool LacksInvitation(CareerStage stage) => stage.NeedsInvitation && !Titles.Contains(StageBefore(stage).Id);

    /// <summary>The stage that comes before another.</summary>
    /// <param name="stage">Any stage but the first one.</param>
    public CareerStage StageBefore(CareerStage stage) => Stages().TakeWhile(other => other != stage).Last();

    /// <summary>True if a stage can be played.</summary>
    /// <param name="stage">A stage of this career.</param>
    public bool IsOpen(CareerStage stage) => Reputation >= stage.RequiredReputation && !LacksInvitation(stage);

    /// <summary>True if the story is over but was not told yet.</summary>
    public bool DeservesEnding() => !HasSeenEnding && Stages().Count > 0 && Titles.Contains(Stages()[^1].Id);

    /// <summary>Starts from nothing with a team.</summary>
    /// <param name="team">The team.</param>
    public void Begin(Team team)
    {
        if (!CareerPath.Accepts(team))
        {
            throw new ArgumentException($"There is no career for {team.Country}.", nameof(team));
        }

        Team = team.Tag;
        Reputation = 0;
        Titles.Clear();
        SeenChapters.Clear();
        HasSeenEnding = false;
        Run = null;
    }

    /// <summary>Draws the championship of a stage.</summary>
    /// <param name="stage">An open stage.</param>
    /// <param name="random">The luck.</param>
    public void Enter(CareerStage stage, Random random)
    {
        if (!IsOpen(stage) || Run is not null)
        {
            throw new InvalidOperationException($"{stage.Id} cannot start now.");
        }

        Run = ChampionshipRun.Start(Championship.Of(stage.Id), TeamCatalog.Find(Team)!, random);
    }

    /// <summary>Records the match of the player in the championship and in the career.</summary>
    /// <param name="score">How it ended.</param>
    /// <param name="random">The luck of the other matches.</param>
    public CareerReport Record(PlayerScore score, Random random)
    {
        var run = Run ?? throw new InvalidOperationException("There is no championship in progress.");
        var stage = Stages().First(other => other.Id == run.Id);
        var oldRank = Rank();
        var alreadyOpen = Stages().Where(IsOpen).ToArray();

        run.Complete(score, random);
        var wonTitle = run.Champion() == Team;
        var gain = Career.Reputation.ForMatch(score.Difference, score.Rival, wonTitle, stage.Multiplier);
        Reputation += gain.Total;
        if (wonTitle)
        {
            Titles.Add(run.Id);
        }

        var opened = Stages().LastOrDefault(other => IsOpen(other) && !alreadyOpen.Contains(other));
        return new CareerReport(gain, Rank() == oldRank ? null : Rank(), opened?.Id);
    }

    /// <summary>Drops whatever does not make sense in a loaded save.</summary>
    public void Sanitize()
    {
        Titles = Titles?.Where(Enum.IsDefined).ToList() ?? new();
        SeenChapters = SeenChapters?.Where(Enum.IsDefined).ToList() ?? new();
        Reputation = Math.Max(0, Reputation);
        if (Stages().Count == 0)
        {
            Team = null;
        }

        // A finished championship was only waiting for somebody to look at it.
        if (Run is { } run && (Team is null || !run.IsValid() || run.IsOver() || run.MyTeam != Team || Stages().All(stage => stage.Id != run.Id)))
        {
            Run = null;
        }
    }
}
