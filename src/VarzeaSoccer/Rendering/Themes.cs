using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Settings;

namespace VarzeaSoccer.Rendering;

/// <summary>
/// Colors of the menus and boxes. The pitch does not follow the theme: dirt is dirt.
/// </summary>
/// <param name="Background">Screen background.</param>
/// <param name="Panel">Boxes drawn over everything else.</param>
/// <param name="Line">Quiet decorations.</param>
/// <param name="Text">Main text.</param>
/// <param name="TextDim">Secondary text (hints).</param>
/// <param name="Accent">Highlights: selected menu row, warnings, titles.</param>
public sealed record Theme(Color Background, Color Panel, Color Line, Color Text, Color TextDim, Color Accent);

/// <summary>The available themes, indexed by <see cref="ThemeId"/>.</summary>
public static class ThemeCatalog
{
    /// <summary>Returns the colors of a theme.</summary>
    /// <param name="id">Which theme.</param>
    public static Theme Get(ThemeId id) => id switch
    {
        ThemeId.RetroGreen => new Theme(
            new Color(6, 18, 10), new Color(14, 34, 20), new Color(40, 90, 52),
            new Color(170, 255, 170), new Color(90, 150, 100), new Color(220, 255, 120)),
        ThemeId.Sunset => new Theme(
            new Color(38, 16, 46), new Color(56, 26, 66), new Color(110, 64, 120),
            new Color(255, 232, 220), new Color(190, 150, 170), new Color(255, 176, 84)),
        ThemeId.Paper => new Theme(
            new Color(238, 233, 220), new Color(250, 247, 238), new Color(196, 186, 166),
            new Color(40, 40, 48), new Color(118, 110, 100), new Color(214, 90, 36)),
        _ => new Theme(
            new Color(11, 15, 26), new Color(20, 27, 45), new Color(48, 62, 92),
            new Color(230, 236, 245), new Color(128, 142, 170), new Color(255, 206, 84)),
    };
}

/// <summary>Converts the kit colors of the rules to drawing colors.</summary>
public static class KitPaint
{
    /// <summary>Drawing color of a kit.</summary>
    /// <param name="kit">Kit color.</param>
    public static Color Of(KitColor kit)
    {
        var (red, green, blue) = Kit.Rgb(kit);
        return new Color(red, green, blue);
    }

    /// <summary>Black or white, whichever can be read over a kit.</summary>
    /// <param name="kit">Kit color.</param>
    public static Color TextOver(KitColor kit)
    {
        var (red, green, blue) = Kit.Rgb(kit);
        return red * 0.299f + green * 0.587f + blue * 0.114f > 140f ? new Color(24, 24, 28) : Color.White;
    }
}
