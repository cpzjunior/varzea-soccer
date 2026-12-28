using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Core.Championships;

/// <summary>Identifies a championship in the saves.</summary>
public enum ChampionshipId
{
    /// <summary>Copa Várzea do Brasil.</summary>
    CopaBrasil,

    /// <summary>Campeonato de Várzea Brasileiro.</summary>
    Brasileiro,

    /// <summary>Copa Várzea das Américas.</summary>
    Americas,

    /// <summary>Liga dos Campinhos da Várzea.</summary>
    Campinhos,

    /// <summary>Copa Libera Dores da Várzea.</summary>
    LiberaDores,

    /// <summary>Mundial Intervárzeas.</summary>
    Mundial,

    /// <summary>Torneio do Churrasco, where Brazilian careers begin.</summary>
    Churrasco,

    /// <summary>Torneo del Asado, where Argentine careers begin.</summary>
    Asado,

    /// <summary>Copa Potrero Argentina.</summary>
    CopaArgentina,

    /// <summary>Campeonato de Potrero Argentino.</summary>
    Argentino,

    /// <summary>Copa Várzea da Europa.</summary>
    Europa,

    /// <summary>Torneo della Grigliata, where Italian careers begin.</summary>
    Grigliata,

    /// <summary>Coppa del Campetto.</summary>
    CoppaCampetto,

    /// <summary>Campionato del Campetto.</summary>
    CampionatoCampetto,

    /// <summary>Sunday Roast Trophy, where English careers begin.</summary>
    SundayRoast,

    /// <summary>Muddy Pitch Cup.</summary>
    MuddyPitch,

    /// <summary>Sunday League Championship.</summary>
    SundayLeague,

    /// <summary>Torneo de la Paella, where Spanish careers begin.</summary>
    Paella,

    /// <summary>Copa del Descampado.</summary>
    CopaDescampado,

    /// <summary>Liga del Descampado.</summary>
    LigaDescampado,

    /// <summary>Torneio da Sardinhada, where Portuguese careers begin.</summary>
    Sardinhada,

    /// <summary>Taça do Pelado.</summary>
    TacaPelado,

    /// <summary>Campeonato do Pelado.</summary>
    CampeonatoPelado,

    /// <summary>Tournoi du Saucisson, where French careers begin.</summary>
    Saucisson,

    /// <summary>Coupe du Terrain Vague.</summary>
    CoupeTerrainVague,

    /// <summary>Championnat du Terrain Vague.</summary>
    ChampionnatTerrainVague,

    /// <summary>Bratwurst-Turnier, where German careers begin.</summary>
    Bratwurst,

    /// <summary>Bolzplatz-Pokal.</summary>
    BolzplatzPokal,

    /// <summary>Bolzplatz-Liga.</summary>
    BolzplatzLiga,

    /// <summary>Bitterballentoernooi, where Dutch careers begin.</summary>
    Bitterballen,

    /// <summary>Trapveldbeker.</summary>
    Trapveldbeker,

    /// <summary>Trapveldcompetitie.</summary>
    Trapveldcompetitie,
}

/// <summary>Places for the teams of some countries.</summary>
/// <param name="Places">How many.</param>
/// <param name="Countries">Two-letter codes.</param>
public sealed record Quota(int Places, params string[] Countries);

/// <summary>
/// A championship, as data. Teams do not know where they play: the quotas say which countries
/// enter, so a new team in the catalog is a candidate without changing anything here.
/// </summary>
/// <param name="Id">Identifies it.</param>
/// <param name="Name">A proper name: the same in every translation. The national ones use the language of the country.</param>
/// <param name="Groups">Groups where everybody plays everybody once, or 0 for none.</param>
/// <param name="HasKnockout">True if it ends with knockout rounds.</param>
/// <param name="Quotas">Who enters.</param>
public sealed record Championship(ChampionshipId Id, string Name, int Groups, bool HasKnockout, params Quota[] Quotas)
{
    /// <summary>Teams of each group that go on to the knockout rounds.</summary>
    public const int QualifiedPerGroup = 2;

    private static readonly string[] Neighbors = { "PY", "UY", "CL", "BO", "PE", "EC", "VE", "CO" };

    private static readonly string[] SouthAmerica = Neighbors.Prepend("AR").Prepend("BR").ToArray();

    private static readonly string[] Europe = { "ES", "FR", "DE", "IT", "EN", "NL", "PT" };

    /// <summary>All championships, in menu order.</summary>
    public static IReadOnlyList<Championship> All { get; } = new Championship[]
    {
        new(ChampionshipId.CopaBrasil, "Copa Várzea do Brasil", 0, true, new Quota(16, "BR")),
        new(ChampionshipId.Brasileiro, "Campeonato de Várzea Brasileiro", 1, false, new Quota(20, "BR")),
        new(ChampionshipId.CopaArgentina, "Copa Potrero Argentina", 0, true, new Quota(16, "AR")),
        new(ChampionshipId.Argentino, "Campeonato de Potrero Argentino", 1, false, new Quota(20, "AR")),
        new(ChampionshipId.CoppaCampetto, "Coppa del Campetto", 0, true, new Quota(16, "IT")),
        new(ChampionshipId.CampionatoCampetto, "Campionato del Campetto", 1, false, new Quota(20, "IT")),
        new(ChampionshipId.MuddyPitch, "Muddy Pitch Cup", 0, true, new Quota(16, "EN")),
        new(ChampionshipId.SundayLeague, "Sunday League Championship", 1, false, new Quota(20, "EN")),
        new(ChampionshipId.CopaDescampado, "Copa del Descampado", 0, true, new Quota(16, "ES")),
        new(ChampionshipId.LigaDescampado, "Liga del Descampado", 1, false, new Quota(20, "ES")),
        new(ChampionshipId.TacaPelado, "Taça do Pelado", 0, true, new Quota(16, "PT")),
        new(ChampionshipId.CampeonatoPelado, "Campeonato do Pelado", 1, false, new Quota(20, "PT")),
        new(ChampionshipId.CoupeTerrainVague, "Coupe du Terrain Vague", 0, true, new Quota(16, "FR")),
        new(ChampionshipId.ChampionnatTerrainVague, "Championnat du Terrain Vague", 1, false, new Quota(20, "FR")),
        new(ChampionshipId.BolzplatzPokal, "Bolzplatz-Pokal", 0, true, new Quota(16, "DE")),
        new(ChampionshipId.BolzplatzLiga, "Bolzplatz-Liga", 1, false, new Quota(20, "DE")),
        new(ChampionshipId.Trapveldbeker, "Trapveldbeker", 0, true, new Quota(16, "NL")),
        new(ChampionshipId.Trapveldcompetitie, "Trapveldcompetitie", 1, false, new Quota(20, "NL")),
        new(ChampionshipId.Americas, "Copa Várzea das Américas", 0, true, new Quota(32, SouthAmerica.Append("US").Append("MX").ToArray())),
        new(ChampionshipId.Europa, "Copa Várzea da Europa", 0, true, new Quota(32, Europe)),
        new(ChampionshipId.Campinhos, "Liga dos Campinhos da Várzea", 8, true, new Quota(32, Europe)),
        new(ChampionshipId.LiberaDores, "Copa Libera Dores da Várzea", 8, true, new Quota(11, "BR"), new Quota(5, "AR"), new Quota(16, Neighbors)),
        new(ChampionshipId.Mundial, "Mundial Intervárzeas", 8, true, new Quota(17, Europe), new Quota(7, "MA", "ZA", "SA", "KR", "US", "MX", "NZ"), new Quota(8, SouthAmerica)),
        new(ChampionshipId.Churrasco, "Torneio do Churrasco", 0, true, new Quota(8, "BR")) { IsCareerOnly = true },
        new(ChampionshipId.Asado, "Torneo del Asado", 0, true, new Quota(8, "AR")) { IsCareerOnly = true },
        new(ChampionshipId.Grigliata, "Torneo della Grigliata", 0, true, new Quota(8, "IT")) { IsCareerOnly = true },
        new(ChampionshipId.SundayRoast, "Sunday Roast Trophy", 0, true, new Quota(8, "EN")) { IsCareerOnly = true },
        new(ChampionshipId.Paella, "Torneo de la Paella", 0, true, new Quota(8, "ES")) { IsCareerOnly = true },
        new(ChampionshipId.Sardinhada, "Torneio da Sardinhada", 0, true, new Quota(8, "PT")) { IsCareerOnly = true },
        new(ChampionshipId.Saucisson, "Tournoi du Saucisson", 0, true, new Quota(8, "FR")) { IsCareerOnly = true },
        new(ChampionshipId.Bratwurst, "Bratwurst-Turnier", 0, true, new Quota(8, "DE")) { IsCareerOnly = true },
        new(ChampionshipId.Bitterballen, "Bitterballentoernooi", 0, true, new Quota(8, "NL")) { IsCareerOnly = true },
    };

    /// <summary>True if the menu does not offer it.</summary>
    public bool IsCareerOnly { get; init; }

    /// <summary>Number of teams.</summary>
    public int Size => Quotas.Sum(quota => quota.Places);

    /// <summary>Finds a championship.</summary>
    /// <param name="id">Which one.</param>
    public static Championship Of(ChampionshipId id) => All.First(championship => championship.Id == id);

    /// <summary>True if a team may enter.</summary>
    /// <param name="team">The team.</param>
    public bool Accepts(Team team) => Quotas.Any(quota => quota.Countries.Contains(team.Country));
}
