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

    /// <summary>Torneio do Churrasco, where careers begin.</summary>
    Churrasco,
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
/// <param name="Name">A proper name: the same in every language.</param>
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
        new(ChampionshipId.Americas, "Copa Várzea das Américas", 0, true, new Quota(32, SouthAmerica.Append("US").Append("MX").ToArray())),
        new(ChampionshipId.Campinhos, "Liga dos Campinhos da Várzea", 0, true, new Quota(16, Europe)),
        new(ChampionshipId.LiberaDores, "Copa Libera Dores da Várzea", 8, true, new Quota(11, "BR"), new Quota(5, "AR"), new Quota(16, Neighbors)),
        new(ChampionshipId.Mundial, "Mundial Intervárzeas", 8, true, new Quota(17, Europe), new Quota(7, "MA", "ZA", "SA", "KR", "US", "MX", "NZ"), new Quota(8, SouthAmerica)),
        new(ChampionshipId.Churrasco, "Torneio do Churrasco", 0, true, new Quota(8, "BR")),
    };

    /// <summary>Number of teams.</summary>
    public int Size => Quotas.Sum(quota => quota.Places);

    /// <summary>Finds a championship.</summary>
    /// <param name="id">Which one.</param>
    public static Championship Of(ChampionshipId id) => All.First(championship => championship.Id == id);

    /// <summary>True if a team may enter.</summary>
    /// <param name="team">The team.</param>
    public bool Accepts(Team team) => Quotas.Any(quota => quota.Countries.Contains(team.Country));
}
