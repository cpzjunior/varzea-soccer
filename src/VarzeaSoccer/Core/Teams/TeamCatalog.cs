using System.Collections.Generic;
using System.Linq;

namespace VarzeaSoccer.Core.Teams;

/// <summary>
/// A club. Only data: every team plays the same way, so a new one is a new line in
/// <see cref="TeamCatalog"/> plus its <c>team.TAG.about</c> text in every language.
/// </summary>
/// <param name="Tag">Three unique letters for the scoreboard; also identifies the team in saves.</param>
/// <param name="Name">Full name.</param>
/// <param name="Country">Two-letter country code.</param>
/// <param name="FirstKit">Color of the first kit.</param>
/// <param name="SecondKit">Color of the second kit.</param>
public sealed record Team(string Tag, string Name, string Country, KitColor FirstKit, KitColor SecondKit);

/// <summary>Every club of the game. The prototype has eight.</summary>
public static class TeamCatalog
{
    /// <summary>All teams, in menu order.</summary>
    public static IReadOnlyList<Team> All { get; } = new Team[]
    {
        new("TAP", "Tapetense Football Club", "BR", KitColor.Garnet, KitColor.Green),
        new("CAL", "SC Caloteiro Paulista", "BR", KitColor.White, KitColor.Black),
        new("LAM", "Lampreia FC", "BR", KitColor.White, KitColor.Black),
        new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White),
        new("GAT", "Gato de Schrödinger FBC", "BR", KitColor.White, KitColor.Green),
        new("BOC", "CA Boca Abierta", "AR", KitColor.Blue, KitColor.Yellow),
        new("LEC", "CA River Leche", "AR", KitColor.White, KitColor.Red),
        new("FRI", "Pecho Frío Club", "AR", KitColor.LightBlue, KitColor.Black),
    };

    /// <summary>Finds a team by tag, or returns null.</summary>
    /// <param name="tag">Three letters.</param>
    public static Team? Find(string? tag) => All.FirstOrDefault(team => team.Tag == tag);
}
