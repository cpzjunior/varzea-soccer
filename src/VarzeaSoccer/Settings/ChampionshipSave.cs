using System;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Settings;

/// <summary>The championship in progress, if any, and the last choices of its menu.</summary>
public sealed class ChampionshipSave
{
    /// <summary>The one in progress, or null.</summary>
    public ChampionshipRun? Run { get; set; }

    /// <summary>Championship selected in the menu.</summary>
    public ChampionshipId Championship { get; set; } = ChampionshipId.CopaBrasil;

    /// <summary>Team selected in the menu.</summary>
    public string Team { get; set; } = "PIN";

    /// <summary>
    /// Players, length and difficulty. They do not change during a championship. The chaos does:
    /// it comes from the quick match, where it can always be changed.
    /// </summary>
    public QuickMatchSettings Match { get; set; } = new();

    /// <summary>Brings everything back into a valid state.</summary>
    public void Sanitize()
    {
        Championship = Enum.IsDefined(Championship) && !Core.Championships.Championship.Of(Championship).IsCareerOnly ? Championship : ChampionshipId.CopaBrasil;
        Match ??= new QuickMatchSettings();
        Match.Sanitize();
        FixTeam();
        if (Run is { } run && !run.IsValid())
        {
            Run = null;
        }
    }

    /// <summary>Chooses another team if the current one cannot enter the championship.</summary>
    public void FixTeam()
    {
        var championship = Core.Championships.Championship.Of(Championship);
        if (TeamCatalog.Find(Team) is not { } team || !championship.Accepts(team))
        {
            Team = TeamCatalog.All.First(championship.Accepts).Tag;
        }
    }
}
