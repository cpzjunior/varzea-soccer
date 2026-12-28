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

/// <summary>Every club of the game: 112, from 24 countries.</summary>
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
        new("GAS", "Paris Sans Gaspiller", "FR", KitColor.Navy, KitColor.Red),
        new("RES", "FC Bierkater München", "DE", KitColor.Red, KitColor.White),
        new("BAN", "BV Talentbank", "DE", KitColor.Yellow, KitColor.Black),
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
        new("VIN", "FC do Vinho", "PT", KitColor.Blue, KitColor.White),
        new("MAL", "SL Malvai", "PT", KitColor.Red, KitColor.White),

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
