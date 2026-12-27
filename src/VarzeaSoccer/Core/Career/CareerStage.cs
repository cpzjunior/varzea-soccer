using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core.Career;

/// <summary>A step of the career: a championship and what it takes to enter it.</summary>
/// <param name="Id">The championship.</param>
/// <param name="RequiredReputation">Reputation that opens it.</param>
/// <param name="Multiplier">Multiplies the reputation earned in it.</param>
/// <param name="RivalLevel">How well the rivals play, from 0 (came for the barbecue) to 2 (almost turned professional).</param>
/// <param name="NeedsInvitation">True if it also needs the title of the previous stage.</param>
public sealed record CareerStage(ChampionshipId Id, int RequiredReputation, int Multiplier, float RivalLevel, bool NeedsInvitation = false);

/// <summary>
/// The stages of each country, in order. A country without a path cannot start a career: it
/// needs enough teams first. Adding one here (and its chapters) is all it takes.
/// </summary>
public static class CareerPath
{
    private static readonly Dictionary<string, CareerStage[]> Paths = new()
    {
        ["BR"] = new CareerStage[]
        {
            new(ChampionshipId.Churrasco, 0, 1, 0f),
            new(ChampionshipId.CopaBrasil, 50, 2, 0.5f),
            new(ChampionshipId.Brasileiro, 150, 2, 0.9f),
            new(ChampionshipId.Americas, 400, 3, 1.3f),
            new(ChampionshipId.LiberaDores, 800, 4, 1.6f),
            new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
        },
    };

    /// <summary>Countries whose teams may have a career.</summary>
    public static IReadOnlyCollection<string> Countries => Paths.Keys;

    /// <summary>Stages of a country, or none.</summary>
    /// <param name="country">Two-letter code.</param>
    public static IReadOnlyList<CareerStage> Of(string country) => Paths.GetValueOrDefault(country) ?? Array.Empty<CareerStage>();

    /// <summary>True if a team may start a career.</summary>
    /// <param name="team">The team.</param>
    public static bool Accepts(Team team) => Of(team.Country).Count > 0;

    /// <summary>Every championship used by some path.</summary>
    public static IEnumerable<ChampionshipId> Championships => Paths.Values.SelectMany(path => path).Select(stage => stage.Id).Distinct();
}
