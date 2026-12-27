using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using VarzeaSoccer.Settings;

namespace VarzeaSoccer.Rendering;

/// <summary>One animation of a <see cref="SpriteFile"/>.</summary>
public sealed class SpriteAnimation
{
    /// <summary>Frames per second.</summary>
    [JsonPropertyName("fps")]
    public float Fps { get; set; } = 1f;

    /// <summary>Position of the first frame in the sheet.</summary>
    [JsonPropertyName("first")]
    public int First { get; set; }

    /// <summary>Number of frames.</summary>
    [JsonPropertyName("count")]
    public int Count { get; set; }

    /// <summary>Position in the sheet of any frame number: the animation repeats forever.</summary>
    /// <param name="frame">Frame number; it may be negative.</param>
    public int IndexOf(int frame) => First + (frame % Count + Count) % Count;
}

/// <summary>
/// What <c>scripts/build-sprites.py</c> writes next to each PNG in <c>Content/Sprites</c>:
/// where the frames are and how to play them.
/// </summary>
public sealed class SpriteFile
{
    /// <summary>Name of the sprite; also the file name.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Width and height of every frame, in pixels.</summary>
    [JsonPropertyName("size")]
    public int[] Size { get; set; } = Array.Empty<int>();

    /// <summary>Point of the frame that sits on the ground position.</summary>
    [JsonPropertyName("pivot")]
    public int[] Pivot { get; set; } = Array.Empty<int>();

    /// <summary>Frames side by side in the sheet.</summary>
    [JsonPropertyName("columns")]
    public int Columns { get; set; }

    /// <summary>Rows of frames in the sheet.</summary>
    [JsonPropertyName("rows")]
    public int Rows { get; set; }

    /// <summary>Animations by name.</summary>
    [JsonPropertyName("animations")]
    public Dictionary<string, SpriteAnimation> Animations { get; set; } = new();

    /// <summary>Center (x, y) and angle of the shirt number in each frame; empty when there is no shirt.</summary>
    [JsonPropertyName("numbers")]
    public float[][] Numbers { get; set; } = Array.Empty<float[]>();

    /// <summary>Reads a sprite.</summary>
    /// <param name="stream">JSON content.</param>
    public static SpriteFile Parse(Stream stream) =>
        JsonSerializer.Deserialize(stream, GameJson.Default.SpriteFile) ?? new SpriteFile();

    /// <summary>Top-left corner of a frame in the sheet.</summary>
    /// <param name="index">Position of the frame.</param>
    public Point CornerOf(int index) => new(index % Columns * Size[0], index / Columns * Size[1]);
}

/// <summary>
/// Loads the sprites and paints them. A sprite painted with new colors (a kit, a skin tone)
/// becomes a texture the first time it is needed and is kept for the rest of the session.
/// </summary>
/// <remarks>
/// A PNG has three bands, one above the other. For each pixel, the first has the colors that never
/// change, the second says how much kit, skin and hair to add, and the third has the opacity, the
/// area of the shirt and how much of the loose boot to add. Edges stay smooth with any color.
/// </remarks>
public sealed class SpriteLibrary : IDisposable
{
    /// <summary>Side of the square around the shirt number, in pixels.</summary>
    private const int NumberBox = 24;

    /// <summary>Height of the digits on the shirt, in pixels.</summary>
    private const float DigitHeight = 9.5f;

    /// <summary>Every sprite of the game.</summary>
    public static readonly IReadOnlyList<string> Names = new[]
    {
        "player", "player_thin", "player_short", "keeper", "cow", "dog", "seller", "fan",
        "ball", "sock", "melon", "boot", "slipper", "clog", "popcorn", "pighead", "paperroll", "radio", "hen", "dentures", "cup", "ambulance",
        "drone", "invader", "walker", "bees", "cat", "house", "goal", "fence", "grass", "digits",
    };

    private readonly GraphicsDevice _device;
    private readonly Dictionary<string, (SpriteFile File, Color[] Bands)> _sources;
    private readonly Dictionary<(string Name, Paint? Paint), Texture2D> _sheets = new();
    private readonly Dictionary<(string Name, int Number, Color Ink, bool IsMirrored), Texture2D> _numbers = new();

    private SpriteLibrary(GraphicsDevice device, Dictionary<string, (SpriteFile File, Color[] Bands)> sources)
    {
        _device = device;
        _sources = sources;
    }

    /// <summary>Reads every sprite.</summary>
    /// <param name="device">Graphics device.</param>
    /// <param name="open">Opens a file of the sprites folder.</param>
    public static SpriteLibrary Load(GraphicsDevice device, Func<string, Stream> open)
    {
        var sources = new Dictionary<string, (SpriteFile, Color[])>();
        foreach (var name in Names)
        {
            using var json = open($"{name}.json");
            using var png = open($"{name}.png");
            using var texture = Texture2D.FromStream(device, png);
            var bands = new Color[texture.Width * texture.Height];
            texture.GetData(bands);
            sources[name] = (SpriteFile.Parse(json), bands);
        }

        return new SpriteLibrary(device, sources);
    }

    /// <summary>Draws a sprite standing on a point.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="name">Which sprite.</param>
    /// <param name="animation">Which animation.</param>
    /// <param name="frame">Frame number; it wraps around the animation.</param>
    /// <param name="ground">Screen position of the pivot.</param>
    /// <param name="flip">True to look to the left.</param>
    /// <param name="paint">New colors; null for things that have only fixed ones.</param>
    public void Draw(Renderer renderer, string name, string animation, int frame, Vector2 ground, bool flip = false, Paint? paint = null)
    {
        var (file, bands) = _sources[name];
        if (!_sheets.TryGetValue((name, paint), out var sheet))
        {
            sheet = Render(file, bands, paint ?? Paint.Default);
            _sheets[(name, paint)] = sheet;
        }

        var corner = file.CornerOf(file.Animations[animation].IndexOf(frame));
        renderer.DrawTexture(sheet, new Rectangle(corner.X, corner.Y, file.Size[0], file.Size[1]), Place(file, ground, flip), flip);
    }

    /// <summary>Draws the shirt number over a frame that was just drawn with the same arguments.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="name">Which sprite.</param>
    /// <param name="animation">Which animation.</param>
    /// <param name="frame">Frame number.</param>
    /// <param name="ground">Screen position of the pivot.</param>
    /// <param name="flip">True to look to the left; the number can still be read.</param>
    /// <param name="number">From 0 to 99.</param>
    /// <param name="ink">Color of the number.</param>
    public void DrawNumber(Renderer renderer, string name, string animation, int frame, Vector2 ground, bool flip, int number, Color ink)
    {
        var file = _sources[name].File;
        if (!_numbers.TryGetValue((name, number, ink, flip), out var sheet))
        {
            sheet = RenderNumber(name, number, ink, flip);
            _numbers[(name, number, ink, flip)] = sheet;
        }

        var index = file.Animations[animation].IndexOf(frame);
        var box = BoxOf(file, index);
        var x = flip ? file.Size[0] - box.X - NumberBox : box.X;
        renderer.DrawTexture(sheet, new Rectangle(index * NumberBox, 0, NumberBox, NumberBox), Place(file, ground, flip) + new Vector2(x, box.Y), flip);
    }

    /// <summary>Screen position of the middle of the shirt.</summary>
    /// <param name="name">Which sprite.</param>
    /// <param name="animation">Which animation.</param>
    /// <param name="frame">Frame number.</param>
    /// <param name="ground">Screen position of the pivot.</param>
    /// <param name="flip">True to look to the left.</param>
    public Vector2 ChestAt(string name, string animation, int frame, Vector2 ground, bool flip)
    {
        var file = _sources[name].File;
        var place = file.Numbers[file.Animations[animation].IndexOf(frame)];
        return Place(file, ground, flip) + new Vector2(flip ? file.Size[0] - place[0] : place[0], place[1]);
    }

    /// <summary>Frame of an animation at a moment.</summary>
    /// <param name="name">Which sprite.</param>
    /// <param name="animation">Which animation.</param>
    /// <param name="seconds">Clock of the animation.</param>
    public int FrameAt(string name, string animation, float seconds) =>
        (int)MathF.Floor(seconds * _sources[name].File.Animations[animation].Fps);

    /// <summary>Releases the textures.</summary>
    public void Dispose()
    {
        foreach (var texture in _sheets.Values.Concat(_numbers.Values))
        {
            texture.Dispose();
        }

        _sheets.Clear();
        _numbers.Clear();
    }

    /// <summary>Screen position of the top-left corner of a frame, on a whole pixel to stay sharp.</summary>
    private static Vector2 Place(SpriteFile file, Vector2 ground, bool flip)
    {
        var corner = ground - new Vector2(flip ? file.Size[0] - file.Pivot[0] : file.Pivot[0], file.Pivot[1]);
        return new Vector2(MathF.Round(corner.X), MathF.Round(corner.Y));
    }

    /// <summary>Corner, inside a frame, of the square around the number.</summary>
    private static Point BoxOf(SpriteFile file, int index) =>
        new((int)MathF.Round(file.Numbers[index][0]) - NumberBox / 2, (int)MathF.Round(file.Numbers[index][1]) - NumberBox / 2);

    /// <summary>Mixes the three bands with the chosen colors.</summary>
    private Texture2D Render(SpriteFile file, Color[] bands, Paint paint)
    {
        var width = file.Columns * file.Size[0];
        var height = file.Rows * file.Size[1];
        var band = width * height;
        var pixels = new Color[band];
        for (var i = 0; i < band; i++)
        {
            pixels[i] = paint.Mix(bands[i], bands[band + i], bands[2 * band + i]);
        }

        var texture = new Texture2D(_device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>
    /// Writes a number on the shirt of every frame, following its angle and hiding what the arms
    /// cover. The mirrored version is written backwards, because it will be flipped on the screen.
    /// </summary>
    private Texture2D RenderNumber(string name, int number, Color ink, bool isMirrored)
    {
        var (file, bands) = _sources[name];
        var (digits, digitBands) = _sources["digits"];
        var text = Math.Clamp(number, 0, 99).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var scale = digits.Size[1] / DigitHeight;
        var sheetWidth = file.Columns * file.Size[0];
        var digitWidth = digits.Columns * digits.Size[0];
        var shirtBand = 2 * sheetWidth * file.Rows * file.Size[1];
        var digitBand = 2 * digitWidth * digits.Rows * digits.Size[1];
        var pixels = new Color[NumberBox * file.Numbers.Length * NumberBox];

        for (var index = 0; index < file.Numbers.Length; index++)
        {
            var place = file.Numbers[index];
            var box = BoxOf(file, index);
            var frame = file.CornerOf(index);
            var (sin, cos) = MathF.SinCos(place[2]);
            for (var y = 0; y < NumberBox; y++)
            {
                for (var x = 0; x < NumberBox; x++)
                {
                    int column = box.X + x, row = box.Y + y;
                    if (column < 0 || row < 0 || column >= file.Size[0] || row >= file.Size[1])
                    {
                        continue;
                    }

                    var shirt = bands[shirtBand + (frame.Y + row) * sheetWidth + frame.X + column].G;
                    var ratio = shirt == 0 ? 0f : shirt / 255f * Coverage(column + 0.5f - place[0], row + 0.5f - place[1], sin, cos);
                    pixels[y * NumberBox * file.Numbers.Length + index * NumberBox + x] = ink * ratio;
                }
            }
        }

        var texture = new Texture2D(_device, NumberBox * file.Numbers.Length, NumberBox);
        texture.SetData(pixels);
        return texture;

        // How much of a pixel the digits cover: the average of 16 points inside it.
        float Coverage(float dx, float dy, float sin, float cos)
        {
            var sum = 0f;
            for (var i = 0; i < 16; i++)
            {
                var px = dx + (i % 4 - 1.5f) / 4f;
                var py = dy + (i / 4 - 1.5f) / 4f;
                var u = (px * cos + py * sin) * (isMirrored ? -1f : 1f) * scale + digits.Size[0] * text.Length / 2f;
                var v = (-px * sin + py * cos) * scale + digits.Size[1] / 2f;
                if (u < 0f || v < 0f || v >= digits.Size[1] || u >= digits.Size[0] * text.Length)
                {
                    continue;
                }

                var digit = text[(int)u / digits.Size[0]] - '0';
                var column = digit * digits.Size[0] + (int)u % digits.Size[0];
                sum += digitBands[digitBand + (int)v * digitWidth + column].R / 255f;
            }

            return sum / 16f;
        }
    }
}

/// <summary>
/// Colors of one person. Two people with the same choices share the same texture, because
/// records are compared by value.
/// </summary>
/// <param name="Kit">Color of the shirt and the shorts.</param>
/// <param name="Skin">Skin tone; any number.</param>
/// <param name="Hair">Hair color; any number.</param>
/// <param name="HasLostBoot">True to show one bare foot.</param>
public sealed record Paint(Color Kit, int Skin, int Hair, bool HasLostBoot = false)
{
    /// <summary>For the sprites that are not somebody from a team.</summary>
    public static readonly Paint Default = new(Color.White, 2, 1);

    private static readonly Color BootRed = new(216, 58, 52);

    private static readonly Color[] Skins = { new(242, 189, 142), new(217, 146, 95), new(156, 92, 56), new(109, 64, 40) };

    private static readonly Color[] Hairs = { new(74, 44, 34), new(38, 34, 46), new(217, 162, 60), new(160, 74, 32) };

    /// <summary>Final color of a pixel, already multiplied by its opacity, as SpriteBatch expects.</summary>
    /// <param name="own">Colors that never change.</param>
    /// <param name="amounts">How much kit (R), skin (G) and hair (B) to add.</param>
    /// <param name="extra">Opacity (R) and how much of the loose boot to add (B).</param>
    public Color Mix(Color own, Color amounts, Color extra)
    {
        var skin = Skins[Skin % Skins.Length];
        var hair = Hairs[Hair % Hairs.Length];
        var boot = HasLostBoot ? skin : BootRed;
        return new Color(
            Sum(own.R, Kit.R, skin.R, hair.R, boot.R),
            Sum(own.G, Kit.G, skin.G, hair.G, boot.G),
            Sum(own.B, Kit.B, skin.B, hair.B, boot.B),
            extra.R);

        int Sum(int fixedPart, int kitPart, int skinPart, int hairPart, int bootPart) =>
            Math.Min(255, fixedPart + (kitPart * amounts.R + skinPart * amounts.G + hairPart * amounts.B + bootPart * extra.B + 127) / 255);
    }
}
