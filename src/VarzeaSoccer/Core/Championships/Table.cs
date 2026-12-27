using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Championships;

/// <summary>A line of the table.</summary>
/// <param name="Tag">The team.</param>
/// <param name="Won">Victories.</param>
/// <param name="Drawn">Draws.</param>
/// <param name="Lost">Defeats.</param>
/// <param name="GoalsFor">Goals scored.</param>
/// <param name="GoalsAgainst">Goals conceded.</param>
public sealed record TableRow(string Tag, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst)
{
    /// <summary>Three for a victory, one for a draw.</summary>
    public int Points => Won * 3 + Drawn;

    /// <summary>Matches played.</summary>
    public int Played => Won + Drawn + Lost;

    /// <summary>Goals scored minus conceded.</summary>
    public int Difference => GoalsFor - GoalsAgainst;
}

/// <summary>Builds the table from the matches. It is never saved: the matches already say everything.</summary>
public static class Table
{
    /// <summary>
    /// The teams from first to last: points, victories, goal difference, goals scored and, if
    /// all that is equal, the order in which the teams were drawn before the championship.
    /// </summary>
    /// <param name="teams">Tags, in the order of the draw.</param>
    /// <param name="fixtures">The matches of these teams.</param>
    public static IReadOnlyList<TableRow> Of(IEnumerable<string> teams, IEnumerable<Fixture> fixtures)
    {
        var played = fixtures.Where(fixture => fixture.IsPlayed).ToArray();

        // OrderBy keeps the original order of equal elements, which is the draw.
        return teams.Select(tag => RowOf(tag, played))
            .OrderByDescending(row => row.Points)
            .ThenByDescending(row => row.Won)
            .ThenByDescending(row => row.Difference)
            .ThenByDescending(row => row.GoalsFor)
            .ToArray();
    }

    /// <summary>Adds up the matches of a team.</summary>
    private static TableRow RowOf(string tag, IEnumerable<Fixture> played)
    {
        var row = new TableRow(tag, 0, 0, 0, 0, 0);
        foreach (var fixture in played.Where(fixture => fixture.Has(tag)))
        {
            var (scored, conceded) = fixture.Home == tag ? (fixture.HomeGoals, fixture.AwayGoals) : (fixture.AwayGoals, fixture.HomeGoals);
            row = row with
            {
                Won = row.Won + (scored > conceded ? 1 : 0),
                Drawn = row.Drawn + (scored == conceded ? 1 : 0),
                Lost = row.Lost + (scored < conceded ? 1 : 0),
                GoalsFor = row.GoalsFor + scored,
                GoalsAgainst = row.GoalsAgainst + conceded,
            };
        }

        return row;
    }
}
