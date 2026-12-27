using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using Xunit;

namespace VarzeaSoccer.Tests;

public class SpriteTests
{
    private static string PathOf(string file) => Path.Combine(AppContext.BaseDirectory, "Content", "Sprites", file);

    private static SpriteFile Load(string name)
    {
        using var stream = File.OpenRead(PathOf($"{name}.json"));
        return SpriteFile.Parse(stream);
    }

    [Fact]
    public void Every_sheet_has_room_for_its_frames_in_three_bands()
    {
        foreach (var name in SpriteLibrary.Names)
        {
            var file = Load(name);
            Assert.Equal(name, file.Name);
            Assert.InRange(file.Pivot[0], 0, file.Size[0]);
            Assert.InRange(file.Pivot[1], 0, file.Size[1]);
            Assert.InRange(file.Animations.Values.Max(animation => animation.First + animation.Count), 1, file.Columns * file.Rows);

            // Width and height are the first two numbers after the header of a PNG.
            var png = File.ReadAllBytes(PathOf($"{name}.png"));
            Assert.Equal(file.Columns * file.Size[0], BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
            Assert.Equal(file.Rows * file.Size[1] * 3, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        }
    }

    [Theory]
    [InlineData("player", "idle,run,kick,header,win,phone,tumble,slide,down")]
    [InlineData("player_thin", "idle,run,kick,header,win,phone,tumble,slide,down")]
    [InlineData("player_short", "idle,run,kick,header,win,phone,tumble,slide,down")]
    [InlineData("keeper", "dive_up,dive_down,idle,run,kick,header,win,phone,tumble,slide,down")]
    [InlineData("cow", "graze,stand,walk,offended")]
    [InlineData("dog", "run")]
    [InlineData("seller", "walk")]
    [InlineData("fan", "idle,jump,grief")]
    [InlineData("ball", "roll")]
    [InlineData("sock", "roll")]
    [InlineData("melon", "still")]
    [InlineData("boot", "spin")]
    [InlineData("slipper", "spin")]
    [InlineData("clog", "spin,ground")]
    [InlineData("popcorn", "spin,ground")]
    [InlineData("pighead", "spin,ground")]
    [InlineData("paperroll", "spin,ground")]
    [InlineData("radio", "spin,ground")]
    [InlineData("hen", "spin,ground")]
    [InlineData("dentures", "spin,ground")]
    [InlineData("cup", "spin,ground")]
    [InlineData("ambulance", "drive,broken")]
    [InlineData("drone", "fly,broken")]
    [InlineData("invader", "idle,run,dive_up,dive_down,down")]
    [InlineData("walker", "walk")]
    [InlineData("bees", "hive,broken,swarm")]
    [InlineData("cat", "run")]
    [InlineData("house", "stand")]
    [InlineData("goal", "stand")]
    [InlineData("fence", "stand")]
    [InlineData("grass", "stand")]
    [InlineData("digits", "digit")]
    public void Every_animation_that_the_game_asks_for_exists(string name, string animations)
    {
        var file = Load(name);

        Assert.All(animations.Split(','), animation => Assert.True(file.Animations[animation].Count > 0));
    }

    [Theory]
    [InlineData("player")]
    [InlineData("player_thin")]
    [InlineData("player_short")]
    [InlineData("keeper")]
    public void Every_frame_of_a_player_has_a_place_for_the_number(string name)
    {
        var file = Load(name);

        Assert.Equal(file.Animations.Values.Sum(animation => animation.Count), file.Numbers.Length);
        Assert.All(file.Numbers, place => Assert.InRange(place[0], 0f, file.Size[0]));
        Assert.All(file.Numbers, place => Assert.InRange(place[1], 0f, file.Size[1]));
    }

    [Fact]
    public void Animations_repeat_in_both_directions()
    {
        var animation = new SpriteAnimation { First = 10, Count = 4 };

        Assert.Equal(11, animation.IndexOf(5));
        Assert.Equal(13, animation.IndexOf(-1));
    }

    [Fact]
    public void Paint_changes_the_kit_and_the_lost_boot_and_nothing_else()
    {
        var kit = KitPaint.Of(KitColor.Green);
        var paint = new Paint(kit, Skin: 0, Hair: 0);
        var barefoot = paint with { HasLostBoot = true };
        var opaque = new Color(255, 0, 0);
        var boot = new Color(255, 0, 255);

        Assert.Equal(kit, paint.Mix(Color.Black, new Color(255, 0, 0), opaque));
        Assert.Equal(new Color(12, 34, 56), paint.Mix(new Color(12, 34, 56), new Color(0, 0, 0), opaque));
        Assert.Equal(barefoot.Mix(Color.Black, new Color(0, 255, 0), opaque), barefoot.Mix(Color.Black, new Color(0, 0, 0), boot));
        Assert.NotEqual(paint.Mix(Color.Black, new Color(0, 0, 0), boot), barefoot.Mix(Color.Black, new Color(0, 0, 0), boot));
    }

    [Fact]
    public void Half_covered_pixels_stay_premultiplied()
    {
        var paint = new Paint(Color.White, 0, 0);

        Assert.Equal(new Color(128, 128, 128, 128), paint.Mix(Color.Black, new Color(128, 0, 0), new Color(128, 0, 0)));
    }

    [Fact]
    public void Same_choices_share_the_same_texture()
    {
        Assert.Equal(new Paint(Color.Red, 1, 2), new Paint(Color.Red, 1, 2));
        Assert.NotEqual(new Paint(Color.Red, 1, 2), new Paint(Color.Red, 1, 3));
    }
}
