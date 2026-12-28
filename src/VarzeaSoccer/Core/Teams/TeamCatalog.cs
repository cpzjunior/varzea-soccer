using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Teams;

/// <summary>
/// A club. Only data: every team plays the same way, so a new one is a new line in
/// <see cref="TeamCatalog"/> plus its <c>team.TAG.about</c> text in every language.
/// </summary>
/// <param name="Tag">Three unique letters for the scoreboard; they identify the team in saves.</param>
/// <param name="Name">Full name, in the language of its country.</param>
/// <param name="Country">Two-letter code of the country; its name is the text <c>country.XX</c>.</param>
/// <param name="FirstKit">Color of the first kit.</param>
/// <param name="SecondKit">Color of the second kit.</param>
public sealed record Team(string Tag, string Name, string Country, KitColor FirstKit, KitColor SecondKit)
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
        new("BAI", "Bairro FR", "BR", KitColor.Black, KitColor.White),
        new("CHE", "CR Cheirinho", "BR", KitColor.Red, KitColor.Black),
        new("GIG", "CR Gigante em Coma", "BR", KitColor.Black, KitColor.White),
        new("TAP", "Tapetense Football Club", "BR", KitColor.Garnet, KitColor.Green),
        new("CAL", "SC Caloteiro Paulista", "BR", KitColor.White, KitColor.Black),
        new("PAS", "SE Passa Calor", "BR", KitColor.Green, KitColor.White),
        new("LAM", "Lampreia FC", "BR", KitColor.White, KitColor.Black),
        new("GAZ", "Gazelas FC", "BR", KitColor.White, KitColor.Red),
        new("JEQ", "Clube Amantes do Maicon Jéquisom", "BR", KitColor.Black, KitColor.White),
        new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White),
        new("MOR", "Morreu, Mas Passa Bem FBPA", "BR", KitColor.LightBlue, KitColor.Black),
        new("MRG", "SC Moranguinhos", "BR", KitColor.Red, KitColor.White),
        new("CIN", "EC Cinderela Baiana", "BR", KitColor.White, KitColor.Blue),
        new("EMP", "EC Empate", "BR", KitColor.Red, KitColor.Black),
        new("LEO", "SC Leão de Aquário", "BR", KitColor.Red, KitColor.Yellow),
        new("HHH", "Club Cthulhu Pahrahnaense", "BR", KitColor.Red, KitColor.Black),
        new("SER", "Sertanejo Universitário EC", "BR", KitColor.Green, KitColor.White),
        new("REM", "Clube da Remada", "BR", KitColor.Navy, KitColor.White),
        new("GAT", "Gato de Schrödinger FBC", "BR", KitColor.White, KitColor.Green),
        new("TVE", "TV Energético", "BR", KitColor.White, KitColor.Red),

        // The rest of South America.
        new("FRI", "Pecho Frío Club", "AR", KitColor.LightBlue, KitColor.Black),
        new("BOC", "CA Boca Abierta", "AR", KitColor.Blue, KitColor.Yellow),
        new("LEC", "CA River Leche", "AR", KitColor.White, KitColor.Red),
        new("PAR", "CA Independiente Parcero", "AR", KitColor.Red, KitColor.White),
        new("SHH", "CA San Silencio", "AR", KitColor.Blue, KitColor.Red),
        new("UFA", "CA Huracansado", "AR", KitColor.White, KitColor.Red),
        new("SIN", "Club Estudiantes Sin Plata", "AR", KitColor.Red, KitColor.White),
        new("VEJ", "CA Vejez Sarcástica", "AR", KitColor.White, KitColor.Blue),
        new("ZZZ", "Gimnasia y Siesta", "AR", KitColor.White, KitColor.Navy),
        new("DEF", "Club Defensa Propia", "AR", KitColor.Yellow, KitColor.Green),
        new("DES", "CA Desunión", "AR", KitColor.Red, KitColor.Blue),
        new("GRR", "Tigre de Peluche", "AR", KitColor.Blue, KitColor.Red),
        new("LAN", "CA Lanudos", "AR", KitColor.Garnet, KitColor.White),
        new("TAL", "CA Tallarines", "AR", KitColor.Navy, KitColor.White),
        new("ROS", "Rosario Sin Central", "AR", KitColor.Yellow, KitColor.Blue),
        new("EGO", "Argentinos Humildes", "AR", KitColor.Red, KitColor.White),
        new("UPS", "CA Lo Siento Mucho", "AR", KitColor.Green, KitColor.White),
        new("EXC", "Arsenal de Excusas", "AR", KitColor.LightBlue, KitColor.Red),
        new("CHA", "Chancletita Juniors", "AR", KitColor.Black, KitColor.White),
        new("NOV", "Novatos Old Boys", "AR", KitColor.Red, KitColor.Black),
        new("OLI", "Club Olimpianos Sin Monte", "PY", KitColor.White, KitColor.Black),
        new("LOD", "Club Cerro de Lodo", "PY", KitColor.Red, KitColor.Blue),
        new("MUS", "CA Museo Carbonero", "UY", KitColor.Yellow, KitColor.Black),
        new("ROT", "Club Nacional de Bolsillo Roto", "UY", KitColor.White, KitColor.Blue),
        new("COL", "CSD Colon-Colon", "CL", KitColor.White, KitColor.Black),
        new("FAC", "CD Facultad Católica", "CL", KitColor.White, KitColor.Blue),
        new("OXI", "Club Balones de Oxígeno", "BO", KitColor.LightBlue, KitColor.Black),
        new("WEA", "Club The Weakest", "BO", KitColor.Yellow, KitColor.Black),
        new("LIM", "Club Alianza del Limón", "PE", KitColor.Blue, KitColor.White),
        new("VAS", "Club Sporting Vaso", "PE", KitColor.LightBlue, KitColor.Black),
        new("COP", "Barcecopia SC", "EC", KitColor.Yellow, KitColor.Black),
        new("SUC", "Independiente del Jugo", "EC", KitColor.Blue, KitColor.White),
        new("AYC", "Ay Caramba FC", "VE", KitColor.Red, KitColor.Yellow),
        new("TAS", "Deportivo Tasa FC", "VE", KitColor.Yellow, KitColor.Black),
        new("MAG", "Magnates de Papel FC", "CO", KitColor.Blue, KitColor.White),
        new("FAL", "Once Faldas", "CO", KitColor.White, KitColor.Black),

        // Europe.
        new("SHO", "Real Shopping Center CF", "ES", KitColor.White, KitColor.Purple),
        new("LON", "FC Bar Sin Lona", "ES", KitColor.Blue, KitColor.Garnet),
        new("SCI", "Real Suciedad", "ES", KitColor.Blue, KitColor.White),
        new("CUN", "Deportivo El Cuñado", "ES", KitColor.Blue, KitColor.White),
        new("CHQ", "Cheque Sin Fondos CF", "ES", KitColor.Green, KitColor.White),
        new("RAY", "Rayo Va Lento", "ES", KitColor.White, KitColor.Red),
        new("GAN", "Mala Gana CF", "ES", KitColor.LightBlue, KitColor.Black),
        new("REV", "Deportivo Al Revés", "ES", KitColor.Navy, KitColor.Yellow),
        new("SRV", "Servilleta FC", "ES", KitColor.White, KitColor.Red),
        new("LVT", "Levántate UD", "ES", KitColor.Garnet, KitColor.White),
        new("SUB", "Submarino Averiado", "ES", KitColor.Yellow, KitColor.Blue),
        new("BRR", "Athletic de Mi Barrio", "ES", KitColor.Red, KitColor.Black),
        new("BEB", "Real Bebés", "ES", KitColor.Pink, KitColor.LightBlue),
        new("MYO", "RCD Mayonesa", "ES", KitColor.White, KitColor.Yellow),
        new("PLL", "CF Paella Mixta", "ES", KitColor.Red, KitColor.Yellow),
        new("JAM", "Sporting de Jamón", "ES", KitColor.Red, KitColor.White),
        new("MUD", "Atlético de Mudanzas", "ES", KitColor.Red, KitColor.Blue),
        new("OSA", "CA Osamenta", "ES", KitColor.White, KitColor.Black),
        new("PAL", "UD Las Palmaditas", "ES", KitColor.Yellow, KitColor.Blue),
        new("JIR", "CF Jirafa", "ES", KitColor.Yellow, KitColor.Black),
        new("GAS", "Paris Sans Gaspiller", "FR", KitColor.Navy, KitColor.Red),
        new("GRV", "FC En Grève", "FR", KitColor.Red, KitColor.White),
        new("ETI", "AS Sans Étienne", "FR", KitColor.Green, KitColor.White),
        new("ILE", "L'Île Déserte FC", "FR", KitColor.Yellow, KitColor.Blue),
        new("ERR", "AJ Aux Erreurs", "FR", KitColor.Blue, KitColor.White),
        new("RAT", "Tout Loupé FC", "FR", KitColor.White, KitColor.Red),
        new("ORI", "FC Désorienté", "FR", KitColor.Black, KitColor.Yellow),
        new("SAR", "Olympique de la Sardine", "FR", KitColor.LightBlue, KitColor.Black),
        new("BOU", "FC Bouchon", "FR", KitColor.Garnet, KitColor.White),
        new("MON", "AS Monocle", "FR", KitColor.White, KitColor.Red),
        new("ADD", "Stade Restaurant", "FR", KitColor.White, KitColor.Black),
        new("RIM", "Stade de Rimes", "FR", KitColor.Red, KitColor.White),
        new("REN", "Stade du Renne", "FR", KitColor.Red, KitColor.Black),
        new("NIC", "OGC Niche", "FR", KitColor.Black, KitColor.Red),
        new("LTL", "RC Lentilles", "FR", KitColor.Green, KitColor.Yellow),
        new("STR", "Strass et Paillettes", "FR", KitColor.Pink, KitColor.Blue),
        new("GUI", "En Avant Guinguette", "FR", KitColor.Red, KitColor.Blue),
        new("MOU", "Moutarde FC", "FR", KitColor.Yellow, KitColor.Black),
        new("QMM", "FC Quand Même", "FR", KitColor.Blue, KitColor.Red),
        new("FLM", "Grosse Flemme FC", "FR", KitColor.LightBlue, KitColor.Navy),
        new("RES", "FC Bierkater München", "DE", KitColor.Red, KitColor.White),
        new("BAN", "BV Talentbank", "DE", KitColor.Yellow, KitColor.Black),
        new("BIR", "SC Freibier", "DE", KitColor.Yellow, KitColor.White),
        new("PCH", "Fortuna Pech", "DE", KitColor.Black, KitColor.White),
        new("HOF", "TSG Hoffentlich", "DE", KitColor.Blue, KitColor.White),
        new("MNS", "FSV Meins", "DE", KitColor.Red, KitColor.White),
        new("BRM", "Werder Bremse", "DE", KitColor.Green, KitColor.White),
        new("UBS", "Union Baustelle", "DE", KitColor.Yellow, KitColor.Black),
        new("HOK", "Hamburger ohne Käse", "DE", KitColor.Red, KitColor.Yellow),
        new("PKT", "TSV Pünktlich", "DE", KitColor.White, KitColor.Black),
        new("SOS", "SV Socken in Sandalen", "DE", KitColor.White, KitColor.Navy),
        new("AUG", "FC Augenringe", "DE", KitColor.Navy, KitColor.White),
        new("STU", "VfB Stau", "DE", KitColor.White, KitColor.Red),
        new("WOL", "VfL Wolfshunger", "DE", KitColor.Green, KitColor.Black),
        new("WRS", "Eintracht Würstchen", "DE", KitColor.Red, KitColor.Black),
        new("KSM", "1. FC Kaiserschmarrn", "DE", KitColor.Yellow, KitColor.Blue),
        new("LBK", "SV Leberkäse", "DE", KitColor.Pink, KitColor.Black),
        new("SCH", "FC Schal", "DE", KitColor.Blue, KitColor.Yellow),
        new("KLN", "1. FC Kölnisch Wasser", "DE", KitColor.LightBlue, KitColor.Red),
        new("HRZ", "Herzschmerz BSC", "DE", KitColor.Garnet, KitColor.White),
        new("MAN", "SSC Mano di Dio", "IT", KitColor.LightBlue, KitColor.Black),
        new("ELE", "FC Elenchi Internazionale", "IT", KitColor.Blue, KitColor.White),
        new("COD", "Codice Penale FC", "IT", KitColor.Black, KitColor.White),
        new("MIL", "AC Milanese vs Parmigiana", "IT", KitColor.Red, KitColor.Black),
        new("LEN", "Atalenta BC", "IT", KitColor.Blue, KitColor.Black),
        new("TOR", "Toro Seduto FC", "IT", KitColor.Garnet, KitColor.White),
        new("VER", "Vergogna FC", "IT", KitColor.Yellow, KitColor.Navy),
        new("SCF", "Sasso, Carta, Forbici", "IT", KitColor.Green, KitColor.Black),
        new("LEK", "US Lecca-Lecca", "IT", KitColor.Yellow, KitColor.Red),
        new("PSA", "AC Pisa Storta", "IT", KitColor.Blue, KitColor.Black),
        new("ROV", "AS Rovina", "IT", KitColor.Red, KitColor.Yellow),
        new("ALT", "Acqua Alta FC", "IT", KitColor.Black, KitColor.Green),
        new("CAF", "AC Barista", "IT", KitColor.White, KitColor.Red),
        new("FIO", "Fiorellina", "IT", KitColor.Pink, KitColor.Green),
        new("SAM", "Sambadoria", "IT", KitColor.Blue, KitColor.White),
        new("NER", "Udinervosi Calcio", "IT", KitColor.White, KitColor.Black),
        new("STA", "Come Stai FC", "IT", KitColor.Navy, KitColor.White),
        new("MRT", "AC Mortadella", "IT", KitColor.Red, KitColor.Blue),
        new("GEL", "Gelato CFC", "IT", KitColor.Pink, KitColor.Navy),
        new("OZI", "Polisportiva Ozio", "IT", KitColor.LightBlue, KitColor.Black),
        new("SON", "Tax Dodge City FC", "EN", KitColor.LightBlue, KitColor.Black),
        new("BEA", "Beat Alls FC", "EN", KitColor.Red, KitColor.White),
        new("BTL", "Bottle FC", "EN", KitColor.Red, KitColor.White),
        new("GHO", "Red Ghost FC", "EN", KitColor.Red, KitColor.Black),
        new("SND", "Sandcastle United", "EN", KitColor.Black, KitColor.White),
        new("HAM", "Ham & Cheese United", "EN", KitColor.Garnet, KitColor.LightBlue),
        new("VNL", "Aston Vanilla", "EN", KitColor.Garnet, KitColor.Yellow),
        new("NEV", "Neverton FC", "EN", KitColor.Blue, KitColor.White),
        new("ONE", "Just Once City", "EN", KitColor.Blue, KitColor.Yellow),
        new("HOT", "Hot Soup FC", "EN", KitColor.White, KitColor.Navy),
        new("FRG", "Fragile Palace", "EN", KitColor.Red, KitColor.Blue),
        new("AUU", "Werewolf Wanderers", "EN", KitColor.Yellow, KitColor.Black),
        new("NIL", "Nothing Forest", "EN", KitColor.Red, KitColor.White),
        new("SUN", "Bright Side FC", "EN", KitColor.LightBlue, KitColor.Navy),
        new("MIS", "Misleeds United", "EN", KitColor.White, KitColor.Yellow),
        new("WAL", "Brick Wall FC", "EN", KitColor.Navy, KitColor.White),
        new("WED", "Only Wednesdays FC", "EN", KitColor.Blue, KitColor.White),
        new("TEA", "Tea Time Rangers", "EN", KitColor.Green, KitColor.White),
        new("QUE", "Orderly Queue FC", "EN", KitColor.Black, KitColor.Yellow),
        new("SEA", "Cheap Sea FC", "EN", KitColor.Blue, KitColor.Pink),
        new("COF", "AFC Coffeeshop", "NL", KitColor.White, KitColor.Red),
        new("VEN", "Prima Spelers Verkocht", "NL", KitColor.Red, KitColor.White),
        new("FTS", "Fietsenoord", "NL", KitColor.Red, KitColor.White),
        new("DIJ", "Vinger in de Dijk", "NL", KitColor.Blue, KitColor.Yellow),
        new("KOE", "Eén Koekje FC", "NL", KitColor.Yellow, KitColor.Garnet),
        new("SPS", "Sparta Spaart", "NL", KitColor.Green, KitColor.White),
        new("NEE", "N.E.E.", "NL", KitColor.Black, KitColor.Red),
        new("WIE", "Willem Wie", "NL", KitColor.White, KitColor.Blue),
        new("EZL", "Go Ahead Ezels", "NL", KitColor.Yellow, KitColor.Red),
        new("TGW", "SV Tegenwind", "NL", KitColor.LightBlue, KitColor.Navy),
        new("TWH", "FC Tweedehands", "NL", KitColor.Garnet, KitColor.Yellow),
        new("HST", "ADO Den Haast", "NL", KitColor.Green, KitColor.Yellow),
        new("SPP", "Herakles Spierpijn", "NL", KitColor.Black, KitColor.White),
        new("ZWM", "PEC Zwemles", "NL", KitColor.LightBlue, KitColor.Red),
        new("GRN", "FC Grinniken", "NL", KitColor.Pink, KitColor.Green),
        new("ONT", "FC Onterecht", "NL", KitColor.Red, KitColor.Black),
        new("HTV", "SC Heren Te Veel", "NL", KitColor.Blue, KitColor.White),
        new("ZIT", "Fortuna Zit Hard", "NL", KitColor.Navy, KitColor.Yellow),
        new("KAA", "AZ Kaasplankje", "NL", KitColor.Yellow, KitColor.Green),
        new("KLP", "FC Klompendans", "NL", KitColor.Red, KitColor.Yellow),
        new("VIN", "FC do Vinho", "PT", KitColor.Blue, KitColor.White),
        new("MAL", "SL Malvai", "PT", KitColor.Red, KitColor.White),
        new("NAD", "Pastéis de Nada FC", "PT", KitColor.Yellow, KitColor.Garnet),
        new("DRT", "Derrota SC", "PT", KitColor.White, KitColor.Black),
        new("VST", "Vista Cansada FC", "PT", KitColor.Black, KitColor.White),
        new("FRS", "Farsense SC", "PT", KitColor.White, KitColor.Red),
        new("CHV", "GD Sem Chaves", "PT", KitColor.Blue, KitColor.Garnet),
        new("CPL", "Nacional do Contraplacado", "PT", KitColor.Black, KitColor.Yellow),
        new("VID", "Gil Vidente", "PT", KitColor.Red, KitColor.White),
        new("TON", "CD Tonelada", "PT", KitColor.Green, KitColor.Yellow),
        new("CLA", "Claras em Neve FC", "PT", KitColor.White, KitColor.Yellow),
        new("ENJ", "Marítimo Enjoado", "PT", KitColor.Green, KitColor.Red),
        new("FAD", "Atlético do Fado", "PT", KitColor.Black, KitColor.Red),
        new("BRG", "SC Briga", "PT", KitColor.Red, KitColor.White),
        new("CAB", "Académica dos Cábulas", "PT", KitColor.Black, KitColor.White),
        new("PSF", "Passos em Falso FC", "PT", KitColor.Yellow, KitColor.Green),
        new("ROU", "FC Rouca", "PT", KitColor.Yellow, KitColor.Blue),
        new("EST", "Esturricado Praia", "PT", KitColor.Pink, KitColor.Yellow),
        new("FAM", "Má Fama FC", "PT", KitColor.Blue, KitColor.White),
        new("AVE", "Ave Rara FC", "PT", KitColor.Green, KitColor.White),

        // The rest of the world.
        new("CAS", "On Aura Toujours Casablanca", "MA", KitColor.Red, KitColor.White),
        new("MEL", "Melody Sunscreens FC", "ZA", KitColor.Yellow, KitColor.Blue),
        new("SIU", "Al-Nassiuuu", "SA", KitColor.Yellow, KitColor.Blue),
        new("UHD", "Ultra HD FC", "KR", KitColor.Blue, KitColor.Yellow),
        new("MIA", "Miami Flamingos CF", "US", KitColor.Pink, KitColor.Black),
        new("PNG", "CF Pingüinos", "MX", KitColor.Navy, KitColor.White),
        new("AWK", "Awkward City FC", "NZ", KitColor.Navy, KitColor.White),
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
