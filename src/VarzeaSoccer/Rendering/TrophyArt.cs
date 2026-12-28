using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Championships;

namespace VarzeaSoccer.Rendering;

/// <summary>
/// The trophies: every one is a list of simple shapes on the same wooden base, which is what makes
/// a blender look like a trophy. The base ends at the bottom of the drawing, and the shapes stand
/// on Y = 0, with negative Y going up.
/// </summary>
public static class TrophyArt
{
    /// <summary>Height of the tallest trophy, without the base.</summary>
    public const float Height = 180f;

    private const float Edge = 4f;

    private static readonly Color Ink = new(38, 30, 34);
    private static readonly Color Gold = new(246, 196, 62);
    private static readonly Color GoldDark = new(206, 146, 36);
    private static readonly Color Steel = new(192, 200, 210);
    private static readonly Color SteelDark = new(140, 150, 164);
    private static readonly Color White = new(244, 242, 236);
    private static readonly Color Wood = new(132, 82, 48);
    private static readonly Color WoodLight = new(176, 116, 70);
    private static readonly Color Red = new(206, 58, 50);
    private static readonly Color Blue = new(66, 118, 196);
    private static readonly Color Green = new(92, 152, 72);
    private static readonly Color Black = new(62, 62, 72);
    private static readonly Color Meat = new(168, 70, 52);
    private static readonly Color Bread = new(208, 142, 74);
    private static readonly Color Glass = new(176, 214, 226);

    private static readonly Dictionary<ChampionshipId, Shape[]> Trophies = new()
    {
        // Careers: what was at hand that Sunday.
        [ChampionshipId.Churrasco] = new[]
        {
            Box(0, -78, 8, 156, Gold), Box(0, -10, 44, 8, Gold), Oval(0, -52, 28, 17, Meat), Oval(0, -84, 26, 15, Red),
            Oval(0, -114, 28, 17, Meat), Oval(0, -142, 20, 12, Green), Shine(-10, -120, 8, 5), Shine(-10, -58, 8, 5),
        },
        [ChampionshipId.Asado] = new[]
        {
            Box(0, -30, 18, 60, Wood), Box(0, -78, 12, 50, Steel), Box(0, -104, 62, 12, Steel),
            Box(-25, -134, 11, 60, Steel), Box(0, -134, 11, 60, Steel), Box(25, -134, 11, 60, Steel), Shine(-27, -138, 2, 20),
        },
        [ChampionshipId.Grigliata] = new[]
        {
            Oval(0, -66, 78, 62, White), Oval(0, -66, 54, 42, new Color(222, 226, 226), 0f, false), Oval(0, -66, 50, 38, White, 0f, false),
            Box(0, -8, 60, 14, Wood), Shine(-34, -92, 14, 7),
        },
        [ChampionshipId.SundayRoast] = new[]
        {
            Oval(0, -24, 86, 22, White), Oval(-40, -46, 21, 19, Green), Oval(38, -46, 22, 19, Green), Oval(0, -48, 23, 21, new Color(116, 174, 88)),
            Oval(-20, -76, 21, 19, new Color(116, 174, 88)), Oval(20, -76, 20, 19, Green), Oval(0, -102, 20, 18, new Color(136, 190, 100)), Shine(-6, -108, 6, 4), Shine(-28, -82, 6, 4),
        },
        [ChampionshipId.Paella] = new[]
        {
            Oval(-84, -70, 18, 12, SteelDark), Oval(84, -70, 18, 12, SteelDark), Oval(0, -70, 78, 58, Black), Oval(0, -70, 64, 46, Steel, 0f, false),
            Oval(0, -70, 58, 41, new Color(214, 220, 228), 0f, false), Box(0, -8, 60, 14, Wood), Shine(-26, -90, 18, 7),
        },
        [ChampionshipId.Sardinhada] = new[]
        {
            Box(0, -22, 10, 44, GoldDark), Turned(76, -86, 34, 18, Steel, 0.7f), Turned(76, -62, 34, 18, Steel, -0.7f), Oval(0, -74, 74, 27, Steel),
            Oval(-46, -74, 24, 21, SteelDark, 0f, false), Oval(-50, -80, 6, 6, White, 0f, false), Oval(-51, -80, 3, 3, Ink, 0f, false), Shine(6, -86, 34, 5),
        },
        [ChampionshipId.Saucisson] = new[]
        {
            Turned(0, -76, 146, 46, new Color(150, 52, 48), -0.9f), Oval(45, -133, 23, 23, new Color(150, 52, 48)), Oval(-45, -19, 23, 23, new Color(150, 52, 48)),
            Turned(52, -146, 12, 22, White, 0.6f), Turned(6, -84, 62, 5, White * 0.35f, -0.9f, false), Turned(-20, -50, 5, 50, White * 0.5f, -0.9f, false), Turned(18, -98, 5, 50, White * 0.5f, -0.9f, false),
        },
        [ChampionshipId.Bratwurst] = new[]
        {
            Oval(0, -20, 84, 18, White), Oval(0, -52, 74, 24, Bread), Oval(0, -66, 82, 17, new Color(178, 96, 56)), Box(0, -70, 100, 5, Gold, false),
            Box(-30, -100, 3, 24, White * 0.6f, false), Box(4, -108, 3, 30, White * 0.6f, false), Box(38, -100, 3, 24, White * 0.6f, false),
        },
        [ChampionshipId.Bitterballen] = new[]
        {
            Box(0, -16, 170, 12, WoodLight), Box(0, -5, 60, 12, Wood), Oval(0, -46, 26, 25, new Color(176, 112, 52)), Shine(-8, -56, 8, 6),
            Oval(-60, -25, 12, 3, Wood, 0f, false), Oval(60, -25, 12, 3, Wood, 0f, false),
        },

        // Cups.
        [ChampionshipId.CopaBrasil] = new[]
        {
            Box(0, -26, 74, 52, Red), Box(0, -108, 66, 112, Glass), Box(46, -112, 12, 62, SteelDark), Box(38, -140, 24, 11, SteelDark), Box(38, -84, 24, 11, SteelDark),
            Box(0, -84, 58, 56, new Color(240, 160, 172), false), Box(0, -58, 34, 7, Steel, false),
            Oval(-20, -26, 7, 7, White), Oval(0, -26, 7, 7, White), Oval(20, -26, 7, 7, Black), Shine(-22, -112, 3, 40),
        },
        [ChampionshipId.CopaArgentina] = new[]
        {
            Turned(34, -124, 8, 92, Steel, 0.42f), Oval(0, -50, 58, 52, new Color(150, 84, 46)), Oval(0, -96, 40, 13, Steel), Oval(0, -98, 32, 8, new Color(104, 134, 58), 0f, false),
            Oval(-20, -62, 10, 20, White * 0.25f, 0.3f, false), Box(0, -4, 50, 9, Steel),
        },
        [ChampionshipId.CoppaCampetto] = new[]
        {
            Box(0, -32, 78, 58, Steel), Box(0, -64, 56, 12, SteelDark), Box(0, -102, 72, 66, Steel), Box(0, -141, 60, 12, SteelDark), Oval(0, -154, 9, 9, Black),
            Box(54, -112, 14, 58, Black), Box(44, -136, 26, 12, Black), Turned(-44, -124, 24, 14, Steel, 0.6f), Oval(0, -38, 7, 7, Gold), Shine(-22, -104, 4, 24), Shine(-26, -32, 4, 20),
        },
        [ChampionshipId.MuddyPitch] = Cup(Steel, SteelDark).With(
            Oval(-22, -110, 24, 18, Wood, 0f, false), Oval(24, -84, 20, 24, Wood, 0f, false), Oval(0, -70, 26, 12, Wood, 0f, false), Oval(-10, -14, 40, 12, Wood, 0f, false),
            Box(-30, -84, 8, 34, Wood, false), Oval(34, -136, 18, 8, Wood, 0f, false)),
        [ChampionshipId.CopaDescampado] = new[]
        {
            Box(-52, -30, 10, 60, SteelDark), Box(52, -30, 10, 60, SteelDark), Box(0, -96, 160, 92, Blue), Box(0, -96, 144, 76, new Color(84, 140, 218), false),
            Box(0, -120, 104, 8, White, false), Box(0, -102, 120, 6, White * 0.8f, false), Box(0, -88, 88, 6, White * 0.8f, false), Box(0, -72, 110, 6, White * 0.8f, false),
            Turned(58, -126, 70, 12, Red, 0.7f, false),
        },
        [ChampionshipId.TacaPelado] = Cup(Gold, GoldDark).With(
            Box(0, -54, 92, 24, Red), Box(-26, -34, 38, 34, Red), Box(26, -34, 38, 34, Red), Box(0, -62, 92, 6, White, false), Box(-40, -34, 5, 32, White, false), Box(40, -34, 5, 32, White, false)),
        [ChampionshipId.CoupeTerrainVague] = new[]
        {
            Oval(0, -44, 82, 42, new Color(250, 236, 200)), Oval(0, -56, 82, 40, White), Turned(34, -46, 66, 40, new Color(252, 222, 130), 0.35f),
            Oval(28, -48, 8, 6, new Color(226, 184, 84), 0f, false), Oval(48, -38, 6, 5, new Color(226, 184, 84), 0f, false),
            Oval(-50, -118, 5, 12, Green * 0.6f, 0.3f, false), Oval(-20, -128, 5, 14, Green * 0.6f, -0.3f, false), Oval(12, -120, 5, 12, Green * 0.6f, 0.3f, false),
        },
        [ChampionshipId.BolzplatzPokal] = new[]
        {
            Box(0, -10, 108, 20, Red), Box(0, -30, 92, 24, Wood), Box(0, -72, 26, 66, WoodLight), Oval(0, -122, 32, 30, WoodLight), Shine(-10, -132, 9, 7), Shine(-28, -32, 14, 3),
        },
        [ChampionshipId.Trapveldbeker] = new[]
        {
            Ring(-54, -40, 38, Black), Ring(54, -40, 38, Black), Turned(-28, -66, 76, 9, Blue, -1.1f), Turned(26, -66, 76, 9, Blue, -1.0f), Turned(8, -94, 80, 9, Blue, 0f),
            Turned(-6, -62, 72, 9, Blue, 1.2f), Turned(48, -84, 9, 90, Blue, -0.12f), Box(-20, -118, 42, 12, Black), Turned(56, -128, 42, 9, Black, -0.2f), Oval(6, -36, 9, 9, Steel), Turned(-54, -52, 26, 9, Red, 0.4f),
        },

        // Leagues.
        [ChampionshipId.Brasileiro] = new[]
        {
            Turned(-38, -28, 10, 66, SteelDark, 0.25f), Turned(38, -28, 10, 66, SteelDark, -0.25f), Oval(0, -76, 78, 36, Black), Box(0, -96, 164, 14, SteelDark),
            Oval(-34, -110, 26, 11, Meat), Oval(22, -110, 32, 10, new Color(178, 96, 56)), Box(-40, -142, 4, 24, White * 0.5f, false), Box(0, -150, 4, 30, White * 0.5f, false), Box(38, -142, 4, 24, White * 0.5f, false),
        },
        [ChampionshipId.Argentino] = new[]
        {
            Box(-24, -76, 58, 110, Black), Oval(22, -34, 60, 28, Black), Box(6, -8, 116, 14, White), Box(-24, -126, 66, 14, Red),
            Turned(10, -72, 28, 5, White, 0.3f, false), Turned(12, -58, 28, 5, White, 0.3f, false), Turned(8, -88, 28, 5, White, 0.3f, false), Shine(48, -44, 14, 5),
        },
        [ChampionshipId.CampionatoCampetto] = new[]
        {
            Oval(-74, -82, 18, 11, SteelDark), Oval(74, -82, 18, 11, SteelDark), Box(0, -54, 134, 98, Steel), Oval(0, -104, 67, 18, SteelDark), Oval(0, -106, 56, 12, new Color(250, 220, 130), 0f, false),
            Oval(-24, -114, 26, 9, new Color(250, 220, 130), 0.3f), Oval(22, -114, 26, 9, new Color(250, 220, 130), -0.3f), Oval(0, -122, 16, 8, Red), Shine(-46, -52, 4, 32),
        },
        [ChampionshipId.SundayLeague] = new[]
        {
            Box(0, -70, 8, 140, Wood), Box(12, -4, 28, 9, Wood), Half(0, -88, 88, 72, Blue), Oval(-58, -88, 30, 9, Blue), Oval(0, -88, 30, 9, Blue), Oval(58, -88, 30, 9, Blue),
            Box(0, -166, 7, 18, Wood), Turned(-34, -122, 4, 60, White * 0.5f, 0.55f, false), Turned(34, -122, 4, 60, White * 0.5f, -0.55f, false),
        },
        [ChampionshipId.LigaDescampado] = new[]
        {
            Box(-62, -26, 12, 52, SteelDark), Box(62, -26, 12, 52, SteelDark), Box(-62, -92, 10, 66, SteelDark), Box(62, -92, 10, 66, SteelDark),
            Box(0, -56, 170, 15, WoodLight), Box(0, -86, 170, 15, WoodLight), Box(0, -112, 170, 15, WoodLight), Box(0, -99, 40, 16, Gold),
        },
        [ChampionshipId.CampeonatoPelado] = new[]
        {
            Oval(0, -12, 76, 14, White), Ring(58, -58, 22, White), Box(0, -56, 92, 66, White), Oval(0, -24, 46, 14, White), Oval(0, -90, 46, 11, White), Oval(0, -90, 38, 7, new Color(92, 54, 34), 0f, false),
            Box(0, -56, 84, 10, Blue, false), Box(-14, -124, 4, 30, White * 0.5f, false), Box(12, -130, 4, 34, White * 0.5f, false),
        },
        [ChampionshipId.ChampionnatTerrainVague] = new[]
        {
            Oval(-76, -20, 15, 13, Gold), Oval(76, -20, 15, 13, Gold), Oval(-76, -62, 15, 13, Gold), Oval(76, -62, 15, 13, Gold), Oval(0, -40, 84, 36, new Color(150, 44, 74)),
            Shine(-34, -58, 26, 6), Oval(0, -98, 34, 34, White), Oval(0, -98, 11, 11, Ink, 0f, false), Oval(-24, -114, 7, 7, Ink, 0f, false), Oval(24, -114, 7, 7, Ink, 0f, false), Oval(-20, -78, 7, 7, Ink, 0f, false), Oval(20, -78, 7, 7, Ink, 0f, false),
        },
        [ChampionshipId.BolzplatzLiga] = new[]
        {
            Oval(-36, -146, 22, 18, Gold), Oval(36, -146, 22, 18, Gold), Turned(-40, -10, 12, 34, GoldDark, 0.5f), Turned(40, -10, 12, 34, GoldDark, -0.5f), Oval(0, -76, 68, 68, Red), Oval(0, -76, 54, 54, White, 0f, false),
            Turned(14, -69, 32, 8, Ink, 0.46f, false), Box(0, -57, 6, 40, Ink, false), Oval(0, -76, 6, 6, Red, 0f, false), Box(0, -122, 5, 10, Ink, false), Box(0, -30, 5, 10, Ink, false), Box(-46, -76, 10, 5, Ink, false), Box(46, -76, 10, 5, Ink, false),
        },
        [ChampionshipId.Trapveldcompetitie] = new[]
        {
            Arch(0, -96, 56, 58, SteelDark), Box(0, -50, 100, 96, Blue), Oval(0, -98, 58, 14, Blue), Oval(0, -99, 48, 9, Glass, 0f, false), Box(0, -34, 104, 9, new Color(46, 88, 156), false),
            Oval(16, -116, 22, 14, Gold), Oval(34, -134, 12, 12, Gold), Turned(50, -132, 14, 7, new Color(240, 130, 40), 0.1f), Oval(37, -137, 2.5f, 2.5f, Ink, 0f, false),
        },

        // Continents, and the world.
        [ChampionshipId.Americas] = new[]
        {
            Box(0, -20, 14, 42, SteelDark), Ring(0, -96, 72, Black), Box(0, -96, 122, 14, Black), Turned(0, -66, 14, 56, Black, 0f), Oval(0, -96, 24, 24, Gold), Shine(-6, -104, 8, 6),
        },
        [ChampionshipId.Europa] = new[]
        {
            Arch(0, -112, 24, 28, Wood), Box(0, -58, 168, 112, WoodLight), Box(-52, -58, 14, 112, Wood, false), Box(52, -58, 14, 112, Wood, false), Turned(-16, -78, 40, 26, Red, -0.2f),
            Oval(20, -40, 18, 18, Green), Turned(22, -88, 32, 20, Blue, 0.25f), Oval(-24, -34, 14, 14, Gold), Turned(72, -94, 26, 18, White, 0.3f), Turned(-74, -30, 24, 18, White, -0.3f),
        },
        [ChampionshipId.Campinhos] = new[]
        {
            Box(0, -6, 80, 12, SteelDark), Box(0, -44, 10, 76, SteelDark), Turned(0, -90, 34, 62, Black, 0f), Box(0, -110, 50, 10, Gold), Oval(0, -138, 38, 38, Steel),
            Box(0, -150, 58, 3, SteelDark, false), Box(0, -138, 72, 3, SteelDark, false), Box(0, -126, 58, 3, SteelDark, false), Box(-14, -138, 3, 62, SteelDark, false), Box(14, -138, 3, 62, SteelDark, false), Shine(-14, -152, 9, 6),
        },
        [ChampionshipId.LiberaDores] = new[]
        {
            Box(0, -56, 76, 108, new Color(196, 214, 150)), Half(0, -108, 38, 24, new Color(196, 214, 150)), Box(0, -138, 24, 34, new Color(196, 214, 150)), Box(0, -160, 30, 16, Wood),
            Box(0, -54, 68, 50, White, false), Turned(0, -54, 34, 11, Green, 0.785f, false), Turned(0, -54, 34, 11, Green, -0.785f, false), Shine(-28, -110, 3, 16),
        },
        [ChampionshipId.Mundial] = new[]
        {
            Box(0, -6, 96, 14, GoldDark), Box(0, -24, 24, 34, Gold), Arch(0, -104, 78, 78, Gold), Oval(0, -104, 64, 64, new Color(92, 156, 214)),
            Oval(-26, -124, 24, 18, Green, 0.4f, false), Oval(-14, -84, 13, 24, Green, -0.2f, false), Oval(28, -116, 20, 26, Green, 0.2f, false), Oval(36, -78, 12, 10, Green, 0f, false),
            Turned(-2, -104, 5, 116, White * 0.55f, 0.25f, false), Turned(0, -104, 116, 5, White * 0.55f, 0.12f, false), Shine(-28, -146, 14, 7), Oval(0, -182, 8, 8, Gold),
        },
    };

    private enum Form
    {
        Rectangle,
        Ellipse,
        Ring,
        Dome,
        Arch,
    }

    /// <summary>One piece of a trophy.</summary>
    private readonly record struct Shape(Form Form, float X, float Y, float Width, float Height, Color Color, float Rotation, bool HasEdge);

    /// <summary>True if a championship has its own trophy: all of them must.</summary>
    /// <param name="id">The championship.</param>
    public static bool Has(ChampionshipId id) => Trophies.ContainsKey(id);

    /// <summary>Draws a trophy on its base.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="id">The championship.</param>
    /// <param name="foot">Middle of the top of the base, where the trophy stands.</param>
    /// <param name="scale">1 for the size of the ceremony.</param>
    public static void Draw(Renderer renderer, ChampionshipId id, Vector2 foot, float scale = 1f)
    {
        var plinth = new[] { Box(0, 14, 130, 28, Wood), Box(0, 38, 168, 22, Wood), Box(0, 14, 74, 16, Gold, false), Box(0, 32, 160, 3, WoodLight, false) };
        foreach (var part in new[] { plinth, Trophies[id] })
        {
            // Every edge first and every color after: the pieces melt into one outline.
            foreach (var shape in part)
            {
                if (shape.HasEdge)
                {
                    DrawShape(renderer, shape with { Color = Ink }, foot, scale, Edge);
                }
            }

            foreach (var shape in part)
            {
                DrawShape(renderer, shape, foot, scale, 0f);
            }
        }
    }

    private static void DrawShape(Renderer renderer, Shape shape, Vector2 foot, float scale, float grow)
    {
        var center = foot + new Vector2(shape.X, shape.Y) * scale;
        var width = (shape.Width + grow) * scale;
        var height = (shape.Height + grow) * scale;
        switch (shape.Form)
        {
            case Form.Rectangle:
                renderer.FillRotatedRect(center, width + grow * scale, height + grow * scale, shape.Color, shape.Rotation);
                break;
            case Form.Ellipse:
                renderer.FillEllipse(center, width, height, shape.Color, shape.Rotation);
                break;
            case Form.Dome:
                renderer.FillDome(center, width, height, shape.Color);
                break;
            default:
                // A full turn for a ring, and the upper half for a handle.
                var turn = shape.Form == Form.Ring ? MathF.Tau : -MathF.PI;
                const int segments = 28;
                for (var i = 0; i < segments; i++)
                {
                    var from = turn * i / segments;
                    var to = turn * (i + 1.3f) / segments;
                    renderer.DrawLine(
                        center + new Vector2(MathF.Cos(from) * shape.Width, MathF.Sin(from) * shape.Height) * scale,
                        center + new Vector2(MathF.Cos(to) * shape.Width, MathF.Sin(to) * shape.Height) * scale,
                        shape.Color, (10f + grow * 2f) * scale);
                }

                break;
        }
    }

    private static Shape Box(float x, float y, float width, float height, Color color, bool hasEdge = true) => new(Form.Rectangle, x, y, width, height, color, 0f, hasEdge);

    private static Shape Turned(float x, float y, float width, float height, Color color, float rotation, bool hasEdge = true) => new(Form.Rectangle, x, y, width, height, color, rotation, hasEdge);

    private static Shape Oval(float x, float y, float radiusX, float radiusY, Color color, float rotation = 0f, bool hasEdge = true) => new(Form.Ellipse, x, y, radiusX, radiusY, color, rotation, hasEdge);

    private static Shape Shine(float x, float y, float radiusX, float radiusY) => new(Form.Ellipse, x, y, radiusX, radiusY, Color.White * 0.6f, 0f, false);

    private static Shape Ring(float x, float y, float radius, Color color) => new(Form.Ring, x, y, radius, radius, color, 0f, true);

    private static Shape Half(float x, float y, float radiusX, float radiusY, Color color) => new(Form.Dome, x, y, radiusX, radiusY, color, 0f, true);

    private static Shape Arch(float x, float y, float radiusX, float radiusY, Color color) => new(Form.Arch, x, y, radiusX, radiusY, color, 0f, true);

    /// <summary>The kind of cup that everybody expects, for the two championships that have one.</summary>
    private static Shape[] Cup(Color color, Color dark) => new[]
    {
        Ring(-58, -108, 22, dark), Ring(58, -108, 22, dark), Box(0, -10, 84, 18, dark), Box(0, -36, 20, 44, dark), Oval(0, -92, 56, 44, color), Box(0, -118, 112, 44, color), Box(0, -140, 124, 12, color), Shine(-34, -112, 5, 24),
    };

    private static Shape[] With(this Shape[] shapes, params Shape[] more) => [.. shapes, .. more];
}
