using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Settings;

/// <summary>What the player changed in a team. Null means "as it came".</summary>
public sealed class TeamEdit
{
    /// <summary>Full name.</summary>
    public string? Name { get; set; }

    /// <summary>Letters on the scoreboard. The tag that identifies the team in the saves never changes.</summary>
    public string? Initials { get; set; }

    /// <summary>First kit; it comes together with the second one.</summary>
    public KitColor? FirstKit { get; set; }

    /// <summary>Second kit.</summary>
    public KitColor? SecondKit { get; set; }

    /// <summary>Strength, from 0 to 100.</summary>
    public int? Strength { get; set; }

    /// <summary>Description.</summary>
    public string? About { get; set; }

    /// <summary>Lines of the narrator.</summary>
    public string?[] Lines { get; set; } = new string?[TeamEdits.TextsPerKind];

    /// <summary>Banners of the rival fans.</summary>
    public string?[] Taunts { get; set; } = new string?[TeamEdits.TextsPerKind];

    /// <summary>True if nothing was changed.</summary>
    public bool IsEmpty() =>
        Name is null && Initials is null && FirstKit is null && SecondKit is null && Strength is null && About is null && Lines.Concat(Taunts).All(text => text is null);
}

/// <summary>
/// The changes of the player to the teams, saved apart from the game: a file that can be given
/// to a friend, or deleted to have everything back. The texts are the same in every language.
/// </summary>
public sealed class TeamEdits
{
    /// <summary>Lines, and also banners, of each team.</summary>
    public const int TextsPerKind = 3;

    /// <summary>Longest name.</summary>
    public const int NameLength = 32;

    /// <summary>Letters on the scoreboard.</summary>
    public const int InitialsLength = 3;

    /// <summary>Longest description.</summary>
    public const int AboutLength = 130;

    /// <summary>Longest line.</summary>
    public const int LineLength = 75;

    /// <summary>Longest banner.</summary>
    public const int TauntLength = 28;

    /// <summary>The changes, by tag.</summary>
    public Dictionary<string, TeamEdit> Teams { get; set; } = new();

    /// <summary>
    /// True for what the fonts can draw: Latin letters. Braces are out because they mean
    /// something in the texts of the game.
    /// </summary>
    /// <param name="character">A character.</param>
    public static bool IsAllowed(char character) =>
        character is (>= ' ' and <= '~') or (>= '\u00A1' and <= '\u00FF') && character is not ('{' or '}' or '\u00AD');

    /// <summary>True if a team with these kits can be told apart from every other, at home and away.</summary>
    /// <param name="team">The team that would wear them.</param>
    /// <param name="first">First kit.</param>
    /// <param name="second">Second kit.</param>
    /// <param name="others">The teams of the game.</param>
    public static bool AcceptsKits(Team team, KitColor first, KitColor second, IEnumerable<Team> others)
    {
        var dressed = team with { FirstKit = first, SecondKit = second };
        return others.Where(other => other.Tag != team.Tag).All(other => CanMeet(dressed, other) && CanMeet(other, dressed));
    }

    /// <summary>The teams of the game with the changes.</summary>
    public IReadOnlyList<Team> EditedTeams()
    {
        var teams = TeamCatalog.Originals.Select(Edited).ToArray();

        // Restoring a team may bring back a color that somebody else took in the meantime. The
        // original kits always work together, so at some point nobody else has to give in.
        for (var i = 0; i < teams.Length; i++)
        {
            if (Teams.TryGetValue(teams[i].Tag, out var edit) && edit.FirstKit is not null && !AcceptsKits(teams[i], teams[i].FirstKit, teams[i].SecondKit, teams))
            {
                edit.FirstKit = null;
                edit.SecondKit = null;
                teams[i] = Edited(TeamCatalog.Originals[i]);
                i = -1;
            }
        }

        return teams;
    }

    /// <summary>The changed texts, by translation key.</summary>
    public IReadOnlyDictionary<string, string> Texts()
    {
        var texts = new Dictionary<string, string>();
        void Add(string key, string? text)
        {
            if (text is not null)
            {
                texts[key] = text;
            }
        }

        foreach (var (tag, edit) in Teams)
        {
            Add($"team.{tag}.about", edit.About);
            for (var i = 0; i < TextsPerKind; i++)
            {
                Add($"say.team.{tag}.{i}", edit.Lines[i]);
                Add($"taunt.{tag}.{i}", edit.Taunts[i]);
            }
        }

        return texts;
    }

    /// <summary>
    /// Lines that the narrator may say about a team. The original ones mention the original
    /// name, so in a renamed team only the ones written by the player are left.
    /// </summary>
    /// <param name="tag">Tag of the team.</param>
    public IReadOnlyList<int> LinesOf(string tag)
    {
        var all = Enumerable.Range(0, TextsPerKind);
        return (Teams.TryGetValue(tag, out var edit) && edit.Name is not null ? all.Where(i => edit.Lines[i] is not null) : all).ToArray();
    }

    /// <summary>Drops whatever the game cannot use: the file may have been written by hand.</summary>
    public void Sanitize()
    {
        Teams ??= new();
        foreach (var tag in Teams.Keys.ToArray())
        {
            if (Teams[tag] is not { } edit || TeamCatalog.Originals.All(team => team.Tag != tag))
            {
                Teams.Remove(tag);
                continue;
            }

            edit.Name = Clean(edit.Name, NameLength);
            edit.Initials = Clean(edit.Initials, InitialsLength)?.ToUpperInvariant();
            edit.About = Clean(edit.About, AboutLength);
            edit.Lines = CleanAll(edit.Lines, LineLength);
            edit.Taunts = CleanAll(edit.Taunts, TauntLength);
            if (edit.FirstKit is not { } first || edit.SecondKit is not { } second || !Enum.IsDefined(first) || !Enum.IsDefined(second))
            {
                edit.FirstKit = null;
                edit.SecondKit = null;
            }

            edit.Strength = edit.Strength is { } strength ? Math.Clamp(strength, TeamStrength.Min, TeamStrength.Max) : null;
            if (edit.IsEmpty())
            {
                Teams.Remove(tag);
            }
        }
    }

    /// <summary>A text that can be drawn and fits, or null if nothing is left of it.</summary>
    /// <param name="text">What was written.</param>
    /// <param name="maxLength">Longest text.</param>
    public static string? Clean(string? text, int maxLength)
    {
        var clean = string.Concat((text ?? string.Empty).Where(IsAllowed)).Trim();
        return clean.Length == 0 ? null : clean.Length > maxLength ? clean[..maxLength].TrimEnd() : clean;
    }

    /// <summary>The right number of clean texts.</summary>
    private static string?[] CleanAll(string?[]? texts, int maxLength) =>
        Enumerable.Range(0, TextsPerKind).Select(i => Clean(texts?.ElementAtOrDefault(i), maxLength)).ToArray();

    /// <summary>True if the shirts of a match can be told apart.</summary>
    private static bool CanMeet(Team home, Team away)
    {
        var kits = Kit.Choose(home, away);
        return !Kit.Clash(kits.Home, kits.Away);
    }

    /// <summary>A team with its changes.</summary>
    private Team Edited(Team team) => !Teams.TryGetValue(team.Tag, out var edit) ? team : team with
    {
        Name = edit.Name ?? team.Name,
        Initials = edit.Initials ?? team.Initials,
        FirstKit = edit.FirstKit ?? team.FirstKit,
        SecondKit = edit.SecondKit ?? team.SecondKit,
        Strength = edit.Strength ?? team.Strength,
    };
}
