using System;

namespace VarzeaSoccer.Core.Teams;

/// <summary>Colors of the shirts. A kit is a single color from head to toe.</summary>
public enum KitColor
{
    /// <summary>Black.</summary>
    Black,

    /// <summary>White.</summary>
    White,

    /// <summary>Red.</summary>
    Red,

    /// <summary>Green.</summary>
    Green,

    /// <summary>Garnet.</summary>
    Garnet,

    /// <summary>Blue.</summary>
    Blue,

    /// <summary>Light blue.</summary>
    LightBlue,

    /// <summary>Navy blue.</summary>
    Navy,

    /// <summary>Yellow.</summary>
    Yellow,

    /// <summary>Pink.</summary>
    Pink,

    /// <summary>Purple.</summary>
    Purple,
}

/// <summary>Numbers behind the kit colors, and the rule that decides who changes.</summary>
public static class Kit
{
    /// <summary>
    /// Two colors closer than this look the same on small moving players. The measure is the
    /// distance in CIE Lab, a color space made to match what the eye sees.
    /// </summary>
    public const float ClashDistance = 45f;

    /// <summary>Red, green and blue of a color, from 0 to 255.</summary>
    /// <param name="color">The color.</param>
    public static (byte Red, byte Green, byte Blue) Rgb(KitColor color) => color switch
    {
        KitColor.Black => (0x1C, 0x1C, 0x1C),
        KitColor.White => (0xF4, 0xF4, 0xF4),
        KitColor.Red => (0xD0, 0x20, 0x2A),
        KitColor.Green => (0x16, 0x80, 0x3C),
        KitColor.Garnet => (0x9B, 0x2D, 0x6B),
        KitColor.Blue => (0x1F, 0x4F, 0xC4),
        KitColor.LightBlue => (0x7C, 0xC4, 0xEE),
        KitColor.Navy => (0x14, 0x26, 0x4F),
        KitColor.Yellow => (0xF7, 0xCF, 0x1D),
        KitColor.Pink => (0xF4, 0x9A, 0xC1),
        _ => (0x6B, 0x3F, 0xA0),
    };

    /// <summary>True if two shirts are too similar to share a pitch.</summary>
    /// <param name="first">One color.</param>
    /// <param name="second">The other color.</param>
    public static bool Clash(KitColor first, KitColor second)
    {
        var a = Lab(Rgb(first));
        var b = Lab(Rgb(second));
        var distance = Math.Sqrt(Math.Pow(a.L - b.L, 2) + Math.Pow(a.A - b.A, 2) + Math.Pow(a.B - b.B, 2));
        return distance < ClashDistance;
    }

    /// <summary>
    /// Shirts of a match. The home team always wears its first kit. The visitors also do,
    /// unless it clashes: then they wear the second one.
    /// </summary>
    /// <param name="home">Home team.</param>
    /// <param name="away">Visiting team.</param>
    public static (KitColor Home, KitColor Away) Choose(Team home, Team away) =>
        (home.FirstKit, Clash(home.FirstKit, away.FirstKit) ? away.SecondKit : away.FirstKit);

    /// <summary>Converts sRGB to CIE Lab (D65 white).</summary>
    private static (double L, double A, double B) Lab((byte Red, byte Green, byte Blue) rgb)
    {
        var r = Linear(rgb.Red);
        var g = Linear(rgb.Green);
        var b = Linear(rgb.Blue);
        var x = Curve((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.9505);
        var y = Curve(0.2126 * r + 0.7152 * g + 0.0722 * b);
        var z = Curve((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.089);
        return (116 * y - 16, 500 * (x - y), 200 * (y - z));
    }

    /// <summary>Removes the gamma of a color channel.</summary>
    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    /// <summary>Response curve of the Lab space.</summary>
    private static double Curve(double value) =>
        value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16.0 / 116.0;
}
