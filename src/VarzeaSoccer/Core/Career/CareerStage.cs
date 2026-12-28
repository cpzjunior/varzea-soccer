using System;
using System.Collections.Generic;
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
        ["BR"] = Path(ChampionshipId.Churrasco, ChampionshipId.CopaBrasil, ChampionshipId.Brasileiro, ChampionshipId.Americas, ChampionshipId.LiberaDores),
        ["AR"] = Path(ChampionshipId.Asado, ChampionshipId.CopaArgentina, ChampionshipId.Argentino, ChampionshipId.Americas, ChampionshipId.LiberaDores),
        ["IT"] = Path(ChampionshipId.Grigliata, ChampionshipId.CoppaCampetto, ChampionshipId.CampionatoCampetto, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["EN"] = Path(ChampionshipId.SundayRoast, ChampionshipId.MuddyPitch, ChampionshipId.SundayLeague, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["ES"] = Path(ChampionshipId.Paella, ChampionshipId.CopaDescampado, ChampionshipId.LigaDescampado, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["PT"] = Path(ChampionshipId.Sardinhada, ChampionshipId.TacaPelado, ChampionshipId.CampeonatoPelado, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["FR"] = Path(ChampionshipId.Saucisson, ChampionshipId.CoupeTerrainVague, ChampionshipId.ChampionnatTerrainVague, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["DE"] = Path(ChampionshipId.Bratwurst, ChampionshipId.BolzplatzPokal, ChampionshipId.BolzplatzLiga, ChampionshipId.Europa, ChampionshipId.Campinhos),
        ["NL"] = Path(ChampionshipId.Bitterballen, ChampionshipId.Trapveldbeker, ChampionshipId.Trapveldcompetitie, ChampionshipId.Europa, ChampionshipId.Campinhos),
    };

    /// <summary>Countries whose teams may have a career.</summary>
    public static IReadOnlyCollection<string> Countries => Paths.Keys;

    /// <summary>Stages of a country, or none.</summary>
    /// <param name="country">Two-letter code.</param>
    public static IReadOnlyList<CareerStage> Of(string country) => Paths.GetValueOrDefault(country) ?? Array.Empty<CareerStage>();

    /// <summary>True if a team may start a career.</summary>
    /// <param name="team">The team.</param>
    public static bool Accepts(Team team) => Of(team.Country).Count > 0;

    /// <summary>The same ladder everywhere: three steps at home, two in the continent, and the world.</summary>
    /// <param name="first">Where it begins, with 8 teams.</param>
    /// <param name="cup">National cup.</param>
    /// <param name="league">National league.</param>
    /// <param name="continentalCup">Cup of the continent.</param>
    /// <param name="continentalLeague">The one whose champion is invited to the last stage.</param>
    private static CareerStage[] Path(ChampionshipId first, ChampionshipId cup, ChampionshipId league, ChampionshipId continentalCup, ChampionshipId continentalLeague) => new CareerStage[]
    {
        new(first, 0, 1, 0f),
        new(cup, 50, 2, 0.5f),
        new(league, 150, 2, 0.9f),
        new(continentalCup, 400, 3, 1.3f),
        new(continentalLeague, 800, 4, 1.6f),
        new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
    };
}
