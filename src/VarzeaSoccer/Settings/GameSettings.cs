using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Settings;

/// <summary>Color scheme of the whole game. The actual colors live in <c>Rendering/Themes.cs</c>.</summary>
public enum ThemeId
{
    /// <summary>Dark blue (default).</summary>
    Midnight,

    /// <summary>Green phosphor, like an old monitor.</summary>
    RetroGreen,

    /// <summary>Purple and orange.</summary>
    Sunset,

    /// <summary>Light theme.</summary>
    Paper,
}

/// <summary>
/// Player preferences persisted between sessions. Plain settable properties, because the
/// object is saved and loaded as JSON.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Highest value of every volume.</summary>
    public const int MaxVolume = 100;

    /// <summary>Null until the player picks a language on first launch.</summary>
    public string? Language { get; set; }

    /// <summary>Overall volume (0-100), applied on top of music and effects.</summary>
    public int MasterVolume { get; set; } = 80;

    /// <summary>Menu music volume (0-100).</summary>
    public int MusicVolume { get; set; } = 60;

    /// <summary>Sound effects volume (0-100).</summary>
    public int SfxVolume { get; set; } = 80;

    /// <summary>Borderless fullscreen instead of a window.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Color scheme.</summary>
    public ThemeId Theme { get; set; } = ThemeId.Midnight;

    /// <summary>Screen shake and dust. Some players find motion effects uncomfortable.</summary>
    public bool VisualEffects { get; set; } = true;

    /// <summary>What the fans write about the other team.</summary>
    public bool Taunts { get; set; } = true;

    /// <summary>True if some teams are better than others; false makes everybody average.</summary>
    public bool TeamStrength { get; set; } = true;

    /// <summary>Tag of the team that every setup screen starts with, or null.</summary>
    public string? FavoriteTeam { get; set; }

    /// <summary>Tag of the rival that the quick match starts with, or null.</summary>
    public string? FavoriteRival { get; set; }

    /// <summary>Last choices made on the quick match screen.</summary>
    public QuickMatchSettings QuickMatch { get; set; } = new();

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    /// <param name="supportedLanguages">Language codes the game knows.</param>
    public void Sanitize(IEnumerable<string> supportedLanguages)
    {
        MasterVolume = Math.Clamp(MasterVolume, 0, MaxVolume);
        MusicVolume = Math.Clamp(MusicVolume, 0, MaxVolume);
        SfxVolume = Math.Clamp(SfxVolume, 0, MaxVolume);
        Theme = Enum.IsDefined(Theme) ? Theme : ThemeId.Midnight;

        if (Language is not null && !supportedLanguages.Contains(Language))
        {
            Language = null;
        }

        FavoriteTeam = TeamCatalog.Find(FavoriteTeam ?? string.Empty)?.Tag;
        FavoriteRival = TeamCatalog.Find(FavoriteRival ?? string.Empty)?.Tag;
        QuickMatch ??= new QuickMatchSettings();
        QuickMatch.Sanitize();
    }
}
