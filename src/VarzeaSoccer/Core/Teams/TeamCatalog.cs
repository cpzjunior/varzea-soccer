using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Teams;

/// <summary>
/// A club. Only data: every team plays by the same rules, so a new one is a new line in
/// <see cref="TeamCatalog"/> plus its <c>team.TAG.about</c> text in every language.
/// </summary>
/// <param name="Tag">Three unique letters for the scoreboard; they identify the team in saves.</param>
/// <param name="Name">Full name, in the language of its country.</param>
/// <param name="Country">Two-letter code of the country; its name is the text <c>country.XX</c>.</param>
/// <param name="FirstKit">Color of the first kit.</param>
/// <param name="SecondKit">Color of the second kit.</param>
/// <param name="Strength">From 0 to 100, on one scale for the whole world. See <see cref="TeamStrength"/>.</param>
public sealed record Team(string Tag, string Name, string Country, KitColor FirstKit, KitColor SecondKit, int Strength = TeamStrength.Average)
{
    /// <summary>Letters shown on the scoreboard. The player may change them; the tag, never.</summary>
    public string Initials { get; init; } = Tag;
}

/// <summary>Every club of the game: 203, from 24 countries.</summary>
public static class TeamCatalog
{
    /// <summary>The teams as they came, in menu order. The ones of a country are together.</summary>
    public static IReadOnlyList<Team> Originals { get; } = new Team[]
    {
        // Brazil.
        new("BAI", "Bairro FR", "BR", KitColor.Black, KitColor.White, 55),
        new("CHE", "CR Cheirinho", "BR", KitColor.Red, KitColor.Black, 81),
        new("GIG", "CR Gigante em Coma", "BR", KitColor.Black, KitColor.White, 64),
        new("TAP", "Tapetense Football Club", "BR", KitColor.Garnet, KitColor.Green, 67),
        new("CAL", "SC Caloteiro Paulista", "BR", KitColor.White, KitColor.Black, 62),
        new("PAS", "SE Passa Calor", "BR", KitColor.Green, KitColor.White, 73),
        new("LAM", "Lampreia FC", "BR", KitColor.White, KitColor.Black, 65),
        new("GAZ", "Gazelas FC", "BR", KitColor.White, KitColor.Red, 60),
        new("JEQ", "Clube Amantes do Maicon Jéquisom", "BR", KitColor.Black, KitColor.White, 59),
        new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White, 73),
        new("MOR", "Morreu, Mas Passa Bem FBPA", "BR", KitColor.LightBlue, KitColor.Black, 58),
        new("MRG", "SC Moranguinhos", "BR", KitColor.Red, KitColor.White, 56),
        new("CIN", "EC Cinderela Baiana", "BR", KitColor.White, KitColor.Blue, 63),
        new("EMP", "EC Empate", "BR", KitColor.Red, KitColor.Black, 55),
        new("LEO", "SC Leão de Aquário", "BR", KitColor.Red, KitColor.Yellow, 42),
        new("HHH", "Club Cthulhu Pahrahnaense", "BR", KitColor.Red, KitColor.Black, 60),
        new("SER", "Sertanejo Universitário EC", "BR", KitColor.Green, KitColor.White, 53),
        new("REM", "Clube da Remada", "BR", KitColor.Navy, KitColor.White, 49),
        new("GAT", "Gato de Schrödinger FBC", "BR", KitColor.White, KitColor.Green, 53),
        new("TVE", "TV Energético", "BR", KitColor.White, KitColor.Red, 61),

        // The rest of South America.
        new("FRI", "Pecho Frío Club", "AR", KitColor.LightBlue, KitColor.Black, 56),
        new("BOC", "CA Boca Abierta", "AR", KitColor.Blue, KitColor.Yellow, 71),
        new("LEC", "CA River Leche", "AR", KitColor.White, KitColor.Red, 66),
        new("PAR", "CA Independiente Parcero", "AR", KitColor.Red, KitColor.White, 60),
        new("SHH", "CA San Silencio", "AR", KitColor.Blue, KitColor.Red, 53),
        new("UFA", "CA Huracansado", "AR", KitColor.White, KitColor.Red, 56),
        new("SIN", "Club Estudiantes Sin Plata", "AR", KitColor.Red, KitColor.White, 59),
        new("VEJ", "CA Vejez Sarcástica", "AR", KitColor.White, KitColor.Blue, 60),
        new("ZZZ", "Gimnasia y Siesta", "AR", KitColor.White, KitColor.Navy, 61),
        new("DEF", "Club Defensa Propia", "AR", KitColor.Yellow, KitColor.Green, 56),
        new("DES", "CA Desunión", "AR", KitColor.Red, KitColor.Blue, 55),
        new("GRR", "Tigre de Peluche", "AR", KitColor.Blue, KitColor.Red, 55),
        new("LAN", "CA Lanudos", "AR", KitColor.Garnet, KitColor.White, 60),
        new("TAL", "CA Tallarines", "AR", KitColor.Navy, KitColor.White, 52),
        new("ROS", "Rosario Sin Central", "AR", KitColor.Yellow, KitColor.Blue, 68),
        new("EGO", "Argentinos Humildes", "AR", KitColor.Red, KitColor.White, 62),
        new("UPS", "CA Lo Siento Mucho", "AR", KitColor.Green, KitColor.White, 53),
        new("EXC", "Arsenal de Excusas", "AR", KitColor.LightBlue, KitColor.Red, 45),
        new("CHA", "Chancletita Juniors", "AR", KitColor.Black, KitColor.White, 41),
        new("NOV", "Novatos Old Boys", "AR", KitColor.Red, KitColor.Black, 54),
        new("OLI", "Club Olimpianos Sin Monte", "PY", KitColor.White, KitColor.Black, 59),
        new("LOD", "Club Cerro de Lodo", "PY", KitColor.Red, KitColor.Blue, 55),
        new("MUS", "CA Museo Carbonero", "UY", KitColor.Yellow, KitColor.Black, 58),
        new("ROT", "Club Nacional de Bolsillo Roto", "UY", KitColor.White, KitColor.Blue, 56),
        new("COL", "CSD Colon-Colon", "CL", KitColor.White, KitColor.Black, 58),
        new("FAC", "CD Facultad Católica", "CL", KitColor.White, KitColor.Blue, 56),
        new("OXI", "Club Balones de Oxígeno", "BO", KitColor.LightBlue, KitColor.Black, 61),
        new("WEA", "Club The Weakest", "BO", KitColor.Yellow, KitColor.Black, 56),
        new("LIM", "Club Alianza del Limón", "PE", KitColor.Blue, KitColor.White, 59),
        new("VAS", "Club Sporting Vaso", "PE", KitColor.LightBlue, KitColor.Black, 53),
        new("COP", "Barcecopia SC", "EC", KitColor.Yellow, KitColor.Black, 54),
        new("SUC", "Independiente del Jugo", "EC", KitColor.Blue, KitColor.White, 68),
        new("AYC", "Ay Caramba FC", "VE", KitColor.Red, KitColor.Yellow, 48),
        new("TAS", "Deportivo Tasa FC", "VE", KitColor.Yellow, KitColor.Black, 48),
        new("MAG", "Magnates de Papel FC", "CO", KitColor.Blue, KitColor.White, 56),
        new("FAL", "Once Faldas", "CO", KitColor.White, KitColor.Black, 53),

        // Europe.
        new("SHO", "Real Shopping Center CF", "ES", KitColor.White, KitColor.Purple, 93),
        new("LON", "FC Bar Sin Lona", "ES", KitColor.Blue, KitColor.Garnet, 97),
        new("SCI", "Real Suciedad", "ES", KitColor.Blue, KitColor.White, 62),
        new("CUN", "Deportivo El Cuñado", "ES", KitColor.Blue, KitColor.White, 57),
        new("CHQ", "Cheque Sin Fondos CF", "ES", KitColor.Green, KitColor.White, 58),
        new("RAY", "Rayo Va Lento", "ES", KitColor.White, KitColor.Red, 62),
        new("GAN", "Mala Gana CF", "ES", KitColor.LightBlue, KitColor.Black, 44),
        new("REV", "Deportivo Al Revés", "ES", KitColor.Navy, KitColor.Yellow, 65),
        new("SRV", "Servilleta FC", "ES", KitColor.White, KitColor.Red, 66),
        new("LVT", "Levántate UD", "ES", KitColor.Garnet, KitColor.White, 57),
        new("SUB", "Submarino Averiado", "ES", KitColor.Yellow, KitColor.Blue, 74),
        new("BRR", "Athletic de Mi Barrio", "ES", KitColor.Red, KitColor.Black, 68),
        new("BEB", "Real Bebés", "ES", KitColor.Pink, KitColor.LightBlue, 76),
        new("MYO", "RCD Mayonesa", "ES", KitColor.White, KitColor.Yellow, 62),
        new("PLL", "CF Paella Mixta", "ES", KitColor.Red, KitColor.Yellow, 64),
        new("JAM", "Sporting de Jamón", "ES", KitColor.Red, KitColor.White, 53),
        new("MUD", "Atlético de Mudanzas", "ES", KitColor.Red, KitColor.Blue, 80),
        new("OSA", "CA Osamenta", "ES", KitColor.White, KitColor.Black, 58),
        new("PAL", "UD Las Palmaditas", "ES", KitColor.Yellow, KitColor.Blue, 53),
        new("JIR", "CF Jirafa", "ES", KitColor.Yellow, KitColor.Black, 61),
        new("GAS", "Paris Sans Gaspiller", "FR", KitColor.Navy, KitColor.Red, 97),
        new("GRV", "FC En Grève", "FR", KitColor.Red, KitColor.White, 50),
        new("ETI", "AS Sans Étienne", "FR", KitColor.Green, KitColor.White, 48),
        new("ILE", "L'Île Déserte FC", "FR", KitColor.Yellow, KitColor.Blue, 68),
        new("ERR", "AJ Aux Erreurs", "FR", KitColor.Blue, KitColor.White, 55),
        new("RAT", "Tout Loupé FC", "FR", KitColor.White, KitColor.Red, 62),
        new("ORI", "FC Désorienté", "FR", KitColor.Black, KitColor.Yellow, 62),
        new("SAR", "Olympique de la Sardine", "FR", KitColor.LightBlue, KitColor.Black, 68),
        new("BOU", "FC Bouchon", "FR", KitColor.Garnet, KitColor.White, 47),
        new("MON", "AS Monocle", "FR", KitColor.White, KitColor.Red, 70),
        new("ADD", "Stade Restaurant", "FR", KitColor.White, KitColor.Black, 60),
        new("RIM", "Stade de Rimes", "FR", KitColor.Red, KitColor.White, 52),
        new("REN", "Stade du Renne", "FR", KitColor.Red, KitColor.Black, 67),
        new("NIC", "OGC Niche", "FR", KitColor.Black, KitColor.Red, 58),
        new("LTL", "RC Lentilles", "FR", KitColor.Green, KitColor.Yellow, 67),
        new("STR", "Strass et Paillettes", "FR", KitColor.Pink, KitColor.Blue, 59),
        new("GUI", "En Avant Guinguette", "FR", KitColor.Red, KitColor.Blue, 47),
        new("MOU", "Moutarde FC", "FR", KitColor.Yellow, KitColor.Black, 41),
        new("QMM", "FC Quand Même", "FR", KitColor.Blue, KitColor.Red, 45),
        new("FLM", "Grosse Flemme FC", "FR", KitColor.LightBlue, KitColor.Navy, 42),
        new("RES", "FC Bierkater München", "DE", KitColor.Red, KitColor.White, 88),
        new("BAN", "BV Talentbank", "DE", KitColor.Yellow, KitColor.Black, 82),
        new("BIR", "SC Freibier", "DE", KitColor.Yellow, KitColor.White, 76),
        new("PCH", "Fortuna Pech", "DE", KitColor.Black, KitColor.White, 56),
        new("HOF", "TSG Hoffentlich", "DE", KitColor.Blue, KitColor.White, 69),
        new("MNS", "FSV Meins", "DE", KitColor.Red, KitColor.White, 62),
        new("BRM", "Werder Bremse", "DE", KitColor.Green, KitColor.White, 61),
        new("UBS", "Union Baustelle", "DE", KitColor.Yellow, KitColor.Black, 52),
        new("HOK", "Hamburger ohne Käse", "DE", KitColor.Red, KitColor.Yellow, 58),
        new("PKT", "TSV Pünktlich", "DE", KitColor.White, KitColor.Black, 48),
        new("SOS", "SV Socken in Sandalen", "DE", KitColor.White, KitColor.Navy, 45),
        new("AUG", "FC Augenringe", "DE", KitColor.Navy, KitColor.White, 67),
        new("STU", "VfB Stau", "DE", KitColor.White, KitColor.Red, 67),
        new("WOL", "VfL Wolfshunger", "DE", KitColor.Green, KitColor.Black, 57),
        new("WRS", "Eintracht Würstchen", "DE", KitColor.Red, KitColor.Black, 64),
        new("KSM", "1. FC Kaiserschmarrn", "DE", KitColor.Yellow, KitColor.Blue, 47),
        new("LBK", "SV Leberkäse", "DE", KitColor.Pink, KitColor.Black, 79),
        new("SCH", "FC Schal", "DE", KitColor.Blue, KitColor.Yellow, 55),
        new("KLN", "1. FC Kölnisch Wasser", "DE", KitColor.LightBlue, KitColor.Red, 60),
        new("HRZ", "Herzschmerz BSC", "DE", KitColor.Garnet, KitColor.White, 52),
        new("MAN", "SSC Mano di Dio", "IT", KitColor.LightBlue, KitColor.Black, 71),
        new("ELE", "FC Elenchi Internazionale", "IT", KitColor.Blue, KitColor.White, 85),
        new("COD", "Codice Penale FC", "IT", KitColor.Black, KitColor.White, 76),
        new("MIL", "AC Milanese vs Parmigiana", "IT", KitColor.Red, KitColor.Black, 77),
        new("LEN", "Atalenta BC", "IT", KitColor.Blue, KitColor.Black, 71),
        new("TOR", "Toro Seduto FC", "IT", KitColor.Garnet, KitColor.White, 62),
        new("VER", "Vergogna FC", "IT", KitColor.Yellow, KitColor.Navy, 48),
        new("SCF", "Sasso, Carta, Forbici", "IT", KitColor.Green, KitColor.Black, 57),
        new("LEK", "US Lecca-Lecca", "IT", KitColor.Yellow, KitColor.Red, 54),
        new("PSA", "AC Pisa Storta", "IT", KitColor.Blue, KitColor.Black, 45),
        new("ROV", "AS Rovina", "IT", KitColor.Red, KitColor.Yellow, 77),
        new("ALT", "Acqua Alta FC", "IT", KitColor.Black, KitColor.Green, 49),
        new("CAF", "AC Barista", "IT", KitColor.White, KitColor.Red, 45),
        new("FIO", "Fiorellina", "IT", KitColor.Pink, KitColor.Green, 57),
        new("SAM", "Sambadoria", "IT", KitColor.Blue, KitColor.White, 46),
        new("NER", "Udinervosi Calcio", "IT", KitColor.White, KitColor.Black, 58),
        new("STA", "Come Stai FC", "IT", KitColor.Navy, KitColor.White, 82),
        new("MRT", "AC Mortadella", "IT", KitColor.Red, KitColor.Blue, 71),
        new("GEL", "Gelato CFC", "IT", KitColor.Pink, KitColor.Navy, 58),
        new("OZI", "Polisportiva Ozio", "IT", KitColor.LightBlue, KitColor.Black, 80),
        new("SON", "Tax Dodge City FC", "EN", KitColor.LightBlue, KitColor.Black, 85),
        new("BEA", "Beat Alls FC", "EN", KitColor.Red, KitColor.White, 80),
        new("BTL", "Bottle FC", "EN", KitColor.Red, KitColor.White, 93),
        new("GHO", "Red Ghost FC", "EN", KitColor.Red, KitColor.Black, 69),
        new("SND", "Sandcastle United", "EN", KitColor.Black, KitColor.White, 76),
        new("HAM", "Ham & Cheese United", "EN", KitColor.Garnet, KitColor.LightBlue, 67),
        new("VNL", "Aston Vanilla", "EN", KitColor.Garnet, KitColor.Yellow, 80),
        new("NEV", "Neverton FC", "EN", KitColor.Blue, KitColor.White, 68),
        new("ONE", "Just Once City", "EN", KitColor.Blue, KitColor.Yellow, 51),
        new("HOT", "Hot Soup FC", "EN", KitColor.White, KitColor.Navy, 70),
        new("FRG", "Fragile Palace", "EN", KitColor.Red, KitColor.Blue, 63),
        new("AUU", "Werewolf Wanderers", "EN", KitColor.Yellow, KitColor.Black, 57),
        new("NIL", "Nothing Forest", "EN", KitColor.Red, KitColor.White, 72),
        new("SUN", "Bright Side FC", "EN", KitColor.LightBlue, KitColor.Navy, 79),
        new("MIS", "Misleeds United", "EN", KitColor.White, KitColor.Yellow, 76),
        new("WAL", "Brick Wall FC", "EN", KitColor.Navy, KitColor.White, 49),
        new("WED", "Only Wednesdays FC", "EN", KitColor.Blue, KitColor.White, 42),
        new("TEA", "Tea Time Rangers", "EN", KitColor.Green, KitColor.White, 48),
        new("QUE", "Orderly Queue FC", "EN", KitColor.Black, KitColor.Yellow, 49),
        new("SEA", "Cheap Sea FC", "EN", KitColor.Blue, KitColor.Pink, 73),
        new("COF", "AFC Coffeeshop", "NL", KitColor.White, KitColor.Red, 68),
        new("VEN", "Prima Spelers Verkocht", "NL", KitColor.Red, KitColor.White, 76),
        new("FTS", "Fietsenoord", "NL", KitColor.Red, KitColor.White, 61),
        new("DIJ", "Vinger in de Dijk", "NL", KitColor.Blue, KitColor.Yellow, 39),
        new("KOE", "Eén Koekje FC", "NL", KitColor.Yellow, KitColor.Garnet, 41),
        new("SPS", "Sparta Spaart", "NL", KitColor.Green, KitColor.White, 44),
        new("NEE", "N.E.E.", "NL", KitColor.Black, KitColor.Red, 59),
        new("WIE", "Willem Wie", "NL", KitColor.White, KitColor.Blue, 35),
        new("EZL", "Go Ahead Ezels", "NL", KitColor.Yellow, KitColor.Red, 48),
        new("TGW", "SV Tegenwind", "NL", KitColor.LightBlue, KitColor.Navy, 45),
        new("TWH", "FC Tweedehands", "NL", KitColor.Garnet, KitColor.Yellow, 64),
        new("HST", "ADO Den Haast", "NL", KitColor.Green, KitColor.Yellow, 37),
        new("SPP", "Herakles Spierpijn", "NL", KitColor.Black, KitColor.White, 36),
        new("ZWM", "PEC Zwemles", "NL", KitColor.LightBlue, KitColor.Red, 46),
        new("GRN", "FC Grinniken", "NL", KitColor.Pink, KitColor.Green, 50),
        new("ONT", "FC Onterecht", "NL", KitColor.Red, KitColor.Black, 53),
        new("HTV", "SC Heren Te Veel", "NL", KitColor.Blue, KitColor.White, 60),
        new("ZIT", "Fortuna Zit Hard", "NL", KitColor.Navy, KitColor.Yellow, 48),
        new("KAA", "AZ Kaasplankje", "NL", KitColor.Yellow, KitColor.Green, 60),
        new("KLP", "FC Klompendans", "NL", KitColor.Red, KitColor.Yellow, 37),
        new("VIN", "FC do Vinho", "PT", KitColor.Blue, KitColor.White, 79),
        new("MAL", "SL Malvai", "PT", KitColor.Red, KitColor.White, 80),
        new("NAD", "Pastéis de Nada FC", "PT", KitColor.Yellow, KitColor.Garnet, 42),
        new("DRT", "Derrota SC", "PT", KitColor.White, KitColor.Black, 50),
        new("VST", "Vista Cansada FC", "PT", KitColor.Black, KitColor.White, 39),
        new("FRS", "Farsense SC", "PT", KitColor.White, KitColor.Red, 43),
        new("CHV", "GD Sem Chaves", "PT", KitColor.Blue, KitColor.Garnet, 41),
        new("CPL", "Nacional do Contraplacado", "PT", KitColor.Black, KitColor.Yellow, 44),
        new("VID", "Gil Vidente", "PT", KitColor.Red, KitColor.White, 53),
        new("TON", "CD Tonelada", "PT", KitColor.Green, KitColor.Yellow, 41),
        new("CLA", "Claras em Neve FC", "PT", KitColor.White, KitColor.Yellow, 53),
        new("ENJ", "Marítimo Enjoado", "PT", KitColor.Green, KitColor.Red, 40),
        new("FAD", "Atlético do Fado", "PT", KitColor.Black, KitColor.Red, 44),
        new("BRG", "SC Briga", "PT", KitColor.Red, KitColor.White, 63),
        new("CAB", "Académica dos Cábulas", "PT", KitColor.Black, KitColor.White, 39),
        new("PSF", "Passos em Falso FC", "PT", KitColor.Yellow, KitColor.Green, 41),
        new("ROU", "FC Rouca", "PT", KitColor.Yellow, KitColor.Blue, 53),
        new("EST", "Esturricado Praia", "PT", KitColor.Pink, KitColor.Yellow, 45),
        new("FAM", "Má Fama FC", "PT", KitColor.Blue, KitColor.White, 57),
        new("AVE", "Ave Rara FC", "PT", KitColor.Green, KitColor.White, 45),

        // The rest of the world.
        new("CAS", "On Aura Toujours Casablanca", "MA", KitColor.Red, KitColor.White, 53),
        new("MEL", "Melody Sunscreens FC", "ZA", KitColor.Yellow, KitColor.Blue, 68),
        new("SIU", "Al-Nassiuuu", "SA", KitColor.Yellow, KitColor.Blue, 67),
        new("UHD", "Ultra HD FC", "KR", KitColor.Blue, KitColor.Yellow, 48),
        new("MIA", "Miami Flamingos CF", "US", KitColor.Pink, KitColor.Black, 52),
        new("PNG", "CF Pingüinos", "MX", KitColor.Navy, KitColor.White, 57),
        new("AWK", "Awkward City FC", "NZ", KitColor.Navy, KitColor.White, 38),
    };

    /// <summary>The teams of the game, with the changes of the player if there are any.</summary>
    public static IReadOnlyList<Team> All { get; private set; } = Originals;

    /// <summary>Codes of the countries that have teams, in menu order.</summary>
    public static IReadOnlyList<string> Countries { get; } = Originals.Select(team => team.Country).Distinct().ToArray();

    /// <summary>Changes the teams. The tags and countries must be the same, in the same order.</summary>
    /// <param name="teams">The new version of every team.</param>
    public static void Replace(IReadOnlyList<Team> teams) => All = teams;

    /// <summary>Teams of a country.</summary>
    /// <param name="country">Two-letter code.</param>
    public static IEnumerable<Team> Of(string country) => All.Where(team => team.Country == country);

    /// <summary>Finds a team by tag, or returns null.</summary>
    /// <param name="tag">Three letters.</param>
    public static Team? Find(string? tag) => All.FirstOrDefault(team => team.Tag == tag);
}
