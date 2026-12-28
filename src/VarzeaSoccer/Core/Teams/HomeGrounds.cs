using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Teams;

/// <summary>
/// Where each team plays at home in the championships. It is a table, and not a property of
/// <see cref="Team"/>, because the player may edit a team but not move its ground.
/// </summary>
public static class HomeGrounds
{
    // Whoever is not here plays on dirt, like most of the world.
    private static readonly Dictionary<PitchId, string> Tags = new()
    {
        [PitchId.Pasture] = "GAZ MRG LEC SUC LIM NIL EZL JIR WOL REN TOR KAA LAN AUU AVE FIO GRR MYO",
        [PitchId.Cage] = "PIN BEB NIC BRR SHH EGO UPS LEK CHV VNL KOE HAM AWK QUE SCF MEL MNS CUN",
        [PitchId.Flood] = "REM LEO LAM LOD ALT SUB ENJ SAR SEA ZWM DIJ ILE EST SND HRZ KLN VIN LTL",
        [PitchId.Concrete] = "SHO TVE CHQ SON WAL BAN PKT TWH CAL ROT UHD STU FTS BRM CPL COD TAS MAG",
        [PitchId.Ruin] = "GIG UBS ROV MUS PSA OLI BEA GHO ONE LON FRS DRT NEV EMP CAS CIN VER MAL",
    };

    private static readonly Dictionary<string, PitchId> ByTag =
        Tags.SelectMany(entry => entry.Value.Split(' ').Select(tag => (tag, entry.Key))).ToDictionary(pair => pair.tag, pair => pair.Key);

    /// <summary>Teams that do not play on dirt, for the tests.</summary>
    public static IEnumerable<string> Special => ByTag.Keys;

    /// <summary>Home ground of a team.</summary>
    /// <param name="tag">Its tag.</param>
    public static PitchId Of(string tag) => ByTag.GetValueOrDefault(tag, PitchId.Dirt);
}
