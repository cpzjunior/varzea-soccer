using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Chaos;

namespace VarzeaSoccer.Rendering;

/// <summary>
/// Chooses the sprite, the animation and the colors of everything that stands on the pitch.
/// The drawings themselves are in <c>Content/Sprites</c>.
/// </summary>
public static class FigureArt
{
    /// <summary>The feet are drawn a little below the center of the body.</summary>
    private const float FeetOffset = 9f;

    private static readonly string[] Bodies = { "player", "player_thin", "player_short" };

    // Nobody agreed on the numbers before buying the shirts.
    private static readonly int[] LeftNumbers = { 1, 10, 9, 51, 7, 99, 8 };
    private static readonly int[] RightNumbers = { 1, 11, 13, 77, 5, 40, 33 };

    /// <summary>Draws a player.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the body.</param>
    /// <param name="player">Who.</param>
    /// <param name="kit">Color of the kit, from head to toe.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isWinning">True while their team celebrates a goal.</param>
    /// <param name="isStained">True after kicking a watermelon.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawPlayer(Renderer renderer, Vector2 ground, Footballer player, Color kit, float seconds, bool isWinning = false, bool isStained = false, bool isMirrored = false)
    {
        // Each player starts the cycle at a different moment, or the team would march.
        var look = player.Index * 3 + (player.Side == Side.Left ? 0 : 2);
        var clock = seconds + player.Index * 0.37f;
        var shadow = 1f - MathHelper.Clamp(player.Height / 90f, 0f, 0.6f);
        renderer.FillEllipse(ground + new Vector2(0f, FeetOffset - 1f), 17f * shadow, 6f * shadow, Color.Black * 0.3f);

        var numbers = player.Side == Side.Left ? LeftNumbers : RightNumbers;
        var number = numbers[player.Index % numbers.Length];
        var paint = new Paint(kit, look, player.Index + (player.Side == Side.Left ? 1 : 0), HasLostBoot: player.BootlessSeconds > 0f);
        var sprite = player.IsKeeper ? "keeper" : Bodies[(player.Index + (int)player.Side) % Bodies.Length];
        var speed = player.Velocity.Length();
        var lift = player.Height + (player.JumpSeconds > 0f ? MathF.Sin(player.JumpSeconds / 0.35f * MathF.PI) * 22f : 0f);
        var feet = ground + new Vector2(0f, FeetOffset - lift);

        // The goalkeeper steps sideways, but never stops watching the game.
        var flip = (player.IsKeeper ? player.Side == Side.Right : player.Facing.X < 0f) != isMirrored;
        var sprites = renderer.Sprites;

        switch (player.State)
        {
            case BodyState.Tumbling:
                Show("tumble", sprites.FrameAt(sprite, "tumble", clock), flip);
                return;
            case BodyState.Sliding when player.IsKeeper:
                Show(player.Velocity.Y < 0f ? "dive_up" : "dive_down", 0, flip);
                return;
            case BodyState.Sliding:
                Show("slide", 0, flip);
                return;
            case BodyState.Down:
                Show("down", sprites.FrameAt(sprite, "down", clock), flip);
                DrawStars(renderer, ground + new Vector2(flip ? -16f : 16f, -30f), seconds);
                return;
        }

        var (animation, frame) =
            isWinning ? ("win", sprites.FrameAt(sprite, "win", clock)) :
            player.JumpSeconds > 0f ? ("header", 0) :
            player.CutSeconds > 0f ? ("kick", 0) :
            player.DummyPoseSeconds > 0f ? ("win", 1) :
            player.SnackSeconds > 0f ? ("idle", (int)(seconds * 8f)) :
            player.PhoneSeconds > 0f ? ("phone", sprites.FrameAt(sprite, "phone", clock)) :
            player.Charge > 0f ? ("kick", 0) :
            player.KickCooldown > 0.12f && player.KickCooldown <= 0.3f ? ("kick", 1) :

            // The legs follow the real speed: they never skate.
            speed > 22f ? ("run", sprites.FrameAt(sprite, "run", clock * MathHelper.Clamp(speed / 168f, 0.5f, 1.4f))) :
            ("idle", sprites.FrameAt(sprite, "idle", clock));
        Show(animation, frame, flip);
        if (player.PhoneSeconds > 0f)
        {
            DrawBubble(renderer, ground, seconds);
        }

        if (player.FooledSeconds > 0f)
        {
            var head = ground + new Vector2(0f, -66f);
            renderer.DrawTextCentered(renderer.UiFont, "?", head + new Vector2(2f, 2f), Color.Black * 0.6f, 0.95f);
            renderer.DrawTextCentered(renderer.UiFont, "?", head, new Color(255, 224, 90), 0.95f);
        }

        void Show(string name, int index, bool isFlipped)
        {
            sprites.Draw(renderer, sprite, name, index, feet, isFlipped, paint);
            sprites.DrawNumber(renderer, sprite, name, index, feet, isFlipped, number, NumberOver(kit));
            var chest = sprites.ChestAt(sprite, name, index, feet, isFlipped);
            if (player.WrappedSeconds > 0f)
            {
                DrawPaper(renderer, chest);
            }

            if (player.BittenSeconds > 0f)
            {
                sprites.Draw(renderer, "dentures", "ground", sprites.FrameAt("dentures", "ground", clock), feet + new Vector2(isFlipped ? 10f : -10f, 4f));
            }

            if (player.SnackSeconds > 0f)
            {
                sprites.Draw(renderer, "popcorn", "spin", 0, feet + new Vector2(isFlipped ? -13f : 13f, -12f));
            }

            if (player.DazzledSeconds > 0f && player.CanPlay)
            {
                DrawCoveredEyes(renderer, chest);
            }

            if (isStained)
            {
                DrawStains(renderer, chest);
            }
        }
    }

    /// <summary>Draws a fan behind the fence.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="position">Screen position of the waist.</param>
    /// <param name="mood">How they feel.</param>
    /// <param name="shirt">Color of the shirt.</param>
    /// <param name="look">Any number: chooses skin and hair.</param>
    /// <param name="seconds">Clock of this fan.</param>
    public static void DrawFan(Renderer renderer, Vector2 position, Mood mood, Color shirt, int look, float seconds)
    {
        var animation = mood.Joy > 0.15f ? "jump" : mood.Grief > 0.15f ? "grief" : "idle";
        var paint = new Paint(shirt, look % 4, look / 4 % 4);
        renderer.Sprites.Draw(renderer, "fan", animation, renderer.Sprites.FrameAt("fan", animation, seconds), position, look % 2 == 0, paint);
    }

    /// <summary>Draws a cow.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of its center.</param>
    /// <param name="cow">Which cow.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawCow(Renderer renderer, Vector2 ground, Cow cow, float seconds, bool isMirrored = false)
    {
        var looksLeft = cow.LooksLeft != isMirrored;
        var clock = seconds + cow.Position.X * 0.01f;
        var isOffended = cow.OffendedSeconds > 0f;

        // Grazing with the head down most of the time, looking around the rest of it.
        var animation =
            isOffended ? "offended" :
            cow.IsRunning || cow.Velocity.Length() > 4f ? "walk" :
            MathF.Sin(seconds * 0.6f) > -0.3f ? "graze" : "stand";
        renderer.FillEllipse(ground + new Vector2(0f, 14f), 40f, 9f, Color.Black * 0.3f);
        renderer.Sprites.Draw(renderer, "cow", animation, renderer.Sprites.FrameAt("cow", animation, cow.IsRunning ? clock * 2.2f : clock), ground + new Vector2(0f, 17f), looksLeft);
        if (isOffended)
        {
            var head = ground + new Vector2(looksLeft ? -32f : 32f, -58f + MathF.Sin(seconds * 10f) * 3f);
            renderer.DrawTextCentered(renderer.UiFont, "!?", head + new Vector2(2f, 2f), Color.Black * 0.6f, 1.1f);
            renderer.DrawTextCentered(renderer.UiFont, "!?", head, new Color(255, 96, 72), 1.1f);
        }
    }

    /// <summary>Draws the dog.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of its center.</param>
    /// <param name="dog">The dog.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawDog(Renderer renderer, Vector2 ground, Dog dog, float seconds, bool isMirrored = false)
    {
        renderer.FillEllipse(ground + new Vector2(0f, 6f), 21f, 5f, Color.Black * 0.3f);
        renderer.Sprites.Draw(renderer, "dog", "run", renderer.Sprites.FrameAt("dog", "run", seconds), ground + new Vector2(0f, 8f), dog.Velocity.X < 0f != isMirrored);
    }

    /// <summary>Draws the ice cream seller and the cart.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the seller.</param>
    /// <param name="seconds">Clock of the animations.</param>
    public static void DrawSeller(Renderer renderer, Vector2 ground, float seconds)
    {
        renderer.FillEllipse(ground + new Vector2(2f, 13f), 38f, 8f, Color.Black * 0.3f);
        renderer.Sprites.Draw(renderer, "seller", "walk", renderer.Sprites.FrameAt("seller", "walk", seconds), ground + new Vector2(0f, 15f));
    }

    /// <summary>Draws a boot, or anything that fans throw, and the shadow that announces it.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position under the thing.</param>
    /// <param name="landing">Screen position where it lands.</param>
    /// <param name="thing">What is flying.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawFlying(Renderer renderer, Vector2 ground, Vector2 landing, FlyingThing thing, bool isMirrored = false)
    {
        // The files are named after the values: "pighead", "paperroll"...
        var name = thing.Kind.ToString().ToLowerInvariant();
        if (!thing.HasLanded && thing.Kind != FlyingKind.Boot)
        {
            var pulse = 0.5f + 0.5f * MathF.Sin(thing.Age * 22f);
            renderer.FillEllipse(landing, 26f, 11f, new Color(200, 30, 30) * (0.25f + 0.3f * pulse));
        }

        var isFlat = thing.HasLanded && thing.Kind is FlyingKind.Popcorn or FlyingKind.Cup or FlyingKind.PaperRoll;
        if (!isFlat)
        {
            renderer.FillEllipse(ground, 11f, 4f, Color.Black * 0.3f);
        }

        // Boots and rubber flip-flops lie the way they fell; the others have a drawing for it.
        var hasGround = thing.Kind is not (FlyingKind.Boot or FlyingKind.Slipper);
        var animation = thing.HasLanded && hasGround ? "ground" : "spin";
        var frame = thing.HasLanded && !hasGround ? 0 : renderer.Sprites.FrameAt(name, animation, thing.Age);
        renderer.Sprites.Draw(renderer, name, animation, frame, ground - new Vector2(0f, thing.Height - 4f), thing.HasLanded && thing.Kind == FlyingKind.Hen && thing.Velocity.X < 0f != isMirrored);
    }

    /// <summary>Draws whatever is being kicked.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position under the ball.</param>
    /// <param name="ball">The ball.</param>
    /// <param name="roll">Accumulated rotation, in radians.</param>
    public static void DrawBall(Renderer renderer, Vector2 ground, Ball ball, float roll)
    {
        // The higher it flies, the smaller and fainter the shadow.
        var shade = 1f - MathHelper.Clamp(ball.Height / 160f, 0f, 0.6f);
        renderer.FillEllipse(ground + new Vector2(0f, 7f), 10f * shade, 4f * shade, Color.Black * (0.4f * shade));
        var position = ground + new Vector2(0f, 9f - ball.Height);
        if (ball.Kind == BallKind.Watermelon)
        {
            renderer.Sprites.Draw(renderer, "melon", "still", 0, position);
            return;
        }

        // The ball repeats every fifth of a turn, and has six frames for it; the sock has eight for a whole turn.
        var (sprite, framesPerTurn) = ball.Kind == BallKind.Sock ? ("sock", 8f) : ("ball", 30f);
        renderer.Sprites.Draw(renderer, sprite, "roll", (int)MathF.Floor(roll / MathF.Tau * framesPerTurn), position);
    }

    /// <summary>A number that can be read over any shirt.</summary>
    private static Color NumberOver(Color kit) =>
        kit.R * 0.3f + kit.G * 0.59f + kit.B * 0.11f > 150f ? new Color(40, 30, 58) : new Color(255, 250, 240);

    /// <summary>Two gloves where the eyes should be.</summary>
    private static void DrawCoveredEyes(Renderer renderer, Vector2 chest)
    {
        var ink = new Color(60, 48, 78);
        foreach (var x in new[] { -4f, 6f })
        {
            renderer.FillCircle(chest + new Vector2(x, -18f), 6f, ink);
            renderer.FillCircle(chest + new Vector2(x, -18f), 5f, new Color(242, 240, 244));
            for (var finger = -1; finger <= 1; finger++)
            {
                renderer.DrawLine(chest + new Vector2(x + finger * 2.6f, -21f), chest + new Vector2(x + finger * 3.2f, -26f), new Color(242, 240, 244), 2.4f);
            }
        }
    }

    /// <summary>Draws the cat, once it stops meowing and starts running.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of its center.</param>
    /// <param name="cat">The cat.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawCat(Renderer renderer, Vector2 ground, Cat cat, bool isMirrored)
    {
        if (cat.Age < Cat.WarningSeconds)
        {
            return;
        }

        renderer.FillEllipse(ground + new Vector2(0f, 7f), 18f, 5f, Color.Black * 0.3f);
        renderer.Sprites.Draw(renderer, "cat", "run", renderer.Sprites.FrameAt("cat", "run", cat.Age), ground + new Vector2(0f, 9f), cat.Velocity.X < 0f != isMirrored);
    }

    /// <summary>Draws whoever takes the shortcut.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the body.</param>
    /// <param name="walker">Who.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawWalker(Renderer renderer, Vector2 ground, Walker walker, float seconds, bool isMirrored)
    {
        renderer.FillEllipse(ground + new Vector2(0f, FeetOffset - 1f), 17f, 6f, Color.Black * 0.3f);
        renderer.Sprites.Draw(renderer, "walker", "walk", renderer.Sprites.FrameAt("walker", "walk", seconds), ground + new Vector2(0f, FeetOffset), walker.Velocity.X < 0f != isMirrored);
    }

    /// <summary>Draws the fan who jumped the fence.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the body.</param>
    /// <param name="invader">Who.</param>
    /// <param name="kit">Color of his shirt.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawInvader(Renderer renderer, Vector2 ground, Invader invader, Color kit, float seconds, bool isMirrored)
    {
        renderer.FillEllipse(ground + new Vector2(0f, FeetOffset - 1f), 17f, 6f, Color.Black * 0.3f);
        var animation = invader.State switch
        {
            InvaderState.Diving => invader.Velocity.Y < 0f ? "dive_up" : "dive_down",
            InvaderState.Down => "down",
            _ => invader.Velocity.LengthSquared() > 1f ? "run" : "idle",
        };
        renderer.Sprites.Draw(renderer, "invader", animation, renderer.Sprites.FrameAt("invader", animation, seconds), ground + new Vector2(0f, FeetOffset), (invader.Side == Side.Right) != isMirrored, new Paint(kit, 1, 1));
    }

    /// <summary>Draws the hive and its owners.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the bees.</param>
    /// <param name="hive">Screen position of the hive.</param>
    /// <param name="swarm">The bees.</param>
    /// <param name="seconds">Clock of the animations.</param>
    public static void DrawSwarm(Renderer renderer, Vector2 ground, Vector2 hive, Swarm swarm, float seconds)
    {
        if (swarm.State == SwarmState.Falling)
        {
            var pulse = 0.5f + 0.5f * MathF.Sin(seconds * 22f);
            renderer.FillEllipse(hive, 40f, 16f, new Color(200, 30, 30) * (0.25f + 0.3f * pulse));
            renderer.Sprites.Draw(renderer, "bees", "hive", 0, hive - new Vector2(0f, swarm.Height - 10f));
            return;
        }

        renderer.Sprites.Draw(renderer, "bees", "broken", 0, hive + new Vector2(0f, 10f));
        renderer.Sprites.Draw(renderer, "bees", "swarm", renderer.Sprites.FrameAt("bees", "swarm", seconds), ground - new Vector2(0f, swarm.Height + 14f));
    }

    /// <summary>Draws the drone, and the opinion that hangs from it.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of the point under it.</param>
    /// <param name="drone">The drone.</param>
    /// <param name="text">The opinion.</param>
    /// <param name="cloth">Color of the banner.</param>
    /// <param name="ink">Color of the text.</param>
    /// <param name="seconds">Clock of the animations.</param>
    public static void DrawDrone(Renderer renderer, Vector2 ground, Drone drone, string text, Color cloth, Color ink, float seconds)
    {
        const float scale = 0.62f;
        var center = ground - new Vector2(0f, drone.Height + (drone.IsBroken ? 0f : MathF.Sin(seconds * 3f) * 3f));
        renderer.FillEllipse(ground, 26f, 8f, Color.Black * 0.22f);
        if (!drone.IsBroken)
        {
            var width = renderer.MeasureWidth(renderer.UiFont, text, scale) + 26f;
            var top = center.Y + 12f;
            foreach (var side in new[] { -1f, 1f })
            {
                renderer.DrawLine(center + new Vector2(side * 14f, -4f), new Vector2(center.X + side * (width / 2f - 6f), top), new Color(60, 52, 68), 1.5f);
            }

            FillWaving(renderer, center.X - width / 2f, top, width, 26f, cloth, seconds);
            renderer.DrawTextCentered(renderer.UiFont, text, new Vector2(center.X, top + 14f), ink, scale);
        }

        var animation = drone.IsBroken ? "broken" : "fly";
        renderer.Sprites.Draw(renderer, "drone", animation, renderer.Sprites.FrameAt("drone", animation, seconds), center + new Vector2(0f, 8f));
    }

    /// <summary>A piece of cloth in the wind: narrow strips, each one a little higher or lower.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">Color of the cloth.</param>
    /// <param name="seconds">Clock of the wind.</param>
    public static void FillWaving(Renderer renderer, float x, float y, float width, float height, Color color, float seconds)
    {
        const float strip = 8f;
        for (var at = 0f; at < width; at += strip)
        {
            var phase = at * 0.045f - seconds * 5f;
            var piece = MathF.Min(strip, width - at);
            var lift = MathF.Round(MathF.Sin(phase) * 2f);
            renderer.FillRect(x + at, y + lift - 2f, piece, height + 4f, new Color(40, 30, 58));
            renderer.FillRect(x + at, y + lift, piece, height, Color.Lerp(color, Color.Black, 0.1f + 0.1f * MathF.Cos(phase)));
        }
    }

    /// <summary>Draws the ambulance.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Screen position of its center.</param>
    /// <param name="ambulance">The ambulance.</param>
    /// <param name="seconds">Clock of the animations.</param>
    /// <param name="isMirrored">True in the second half: left is right.</param>
    public static void DrawAmbulance(Renderer renderer, Vector2 ground, Ambulance ambulance, float seconds, bool isMirrored)
    {
        renderer.FillEllipse(ground + new Vector2(0f, 12f), 58f, 12f, Color.Black * 0.32f);
        var animation = ambulance.State == AmbulanceState.Broken ? "broken" : "drive";

        // Being pushed, it shakes like something held together by habit.
        var rattle = ambulance.Velocity.LengthSquared() > 1f ? MathF.Round(MathF.Sin(seconds * 34f)) : 0f;
        renderer.Sprites.Draw(renderer, "ambulance", animation, renderer.Sprites.FrameAt("ambulance", animation, seconds), ground + new Vector2(0f, 14f + rattle), ambulance.LooksLeft != isMirrored);
    }

    /// <summary>Draws the dot of a laser and the ray that brings it.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="from">Screen position of the hand in the crowd.</param>
    /// <param name="target">Screen position of the face it looks for.</param>
    /// <param name="laser">The laser.</param>
    public static void DrawLaser(Renderer renderer, Vector2 from, Vector2 target, Laser laser)
    {
        // The hand of a fan trembles, more at the beginning.
        var search = MathF.Max(0f, 1f - laser.Age / Laser.SearchSeconds);
        var wander = new Vector2(MathF.Sin(laser.Age * 9f) * 130f, MathF.Cos(laser.Age * 13f) * 90f) * search
            + new Vector2(MathF.Sin(laser.Age * 23f), MathF.Cos(laser.Age * 31f)) * 2.5f;
        var dot = target + wander;
        var green = new Color(80, 255, 110);
        renderer.DrawLine(from, dot, green * 0.28f, 2f);
        renderer.FillCircle(dot, 9f, green * 0.35f);
        renderer.FillCircle(dot, 4f, green);
        renderer.FillCircle(dot, 1.8f, Color.White);
    }

    /// <summary>Three turns of toilet paper, and a loose end.</summary>
    private static void DrawPaper(Renderer renderer, Vector2 chest)
    {
        var paper = new Color(250, 248, 255);
        var shade = new Color(196, 190, 214);
        foreach (var (y, tilt) in new[] { (-7f, 2f), (0f, -2f), (7f, 2f) })
        {
            renderer.DrawLine(chest + new Vector2(-10f, y + tilt + 1.5f), chest + new Vector2(10f, y - tilt + 1.5f), shade, 5f);
            renderer.DrawLine(chest + new Vector2(-10f, y + tilt), chest + new Vector2(10f, y - tilt), paper, 4f);
        }

        renderer.DrawLine(chest + new Vector2(-10f, 9f), chest + new Vector2(-19f, 16f), paper, 4f);
    }

    /// <summary>What is left of the watermelon.</summary>
    private static void DrawStains(Renderer renderer, Vector2 chest)
    {
        foreach (var (x, y, size) in new[] { (-6f, -5f, 2.6f), (6f, -3f, 2f), (-4f, 7f, 2f), (5f, 6f, 3f) })
        {
            renderer.FillEllipse(chest + new Vector2(x, y), size, size * 0.8f, new Color(236, 62, 84));
        }

        renderer.FillEllipse(chest + new Vector2(5.5f, 6f), 0.9f, 1.3f, new Color(40, 20, 30));
        renderer.FillEllipse(chest + new Vector2(-6f, -5f), 0.8f, 1.2f, new Color(40, 20, 30));
    }

    /// <summary>Dizzy stars going around a head.</summary>
    private static void DrawStars(Renderer renderer, Vector2 center, float seconds)
    {
        for (var i = 0; i < 3; i++)
        {
            var phase = seconds * 6f + i * MathF.Tau / 3f;
            var star = center + new Vector2(MathF.Round(MathF.Cos(phase) * 14f), MathF.Round(MathF.Sin(phase) * 5f));
            renderer.FillRect(star.X - 3f, star.Y - 1f, 6f, 2f, new Color(255, 224, 90));
            renderer.FillRect(star.X - 1f, star.Y - 3f, 2f, 6f, new Color(255, 224, 90));
        }
    }

    /// <summary>An urgent conversation.</summary>
    private static void DrawBubble(Renderer renderer, Vector2 ground, float seconds)
    {
        var top = new Vector2(ground.X - 24f, ground.Y - 78f + MathF.Round(MathF.Sin(seconds * 4f) * 2f));
        var ink = new Color(60, 52, 68);
        renderer.FillRect(top.X + 2f, top.Y, 44f, 26f, ink);
        renderer.FillRect(top.X, top.Y + 2f, 48f, 22f, ink);
        renderer.FillRect(top.X + 2f, top.Y + 2f, 44f, 22f, Color.White);
        renderer.FillRect(top.X + 30f, top.Y + 26f, 6f, 4f, ink);
        for (var i = 0; i < 3; i++)
        {
            renderer.FillRect(top.X + 10f + i * 12f, top.Y + 11f + MathF.Round(MathF.Sin(seconds * 7f + i) * 2f), 4f, 4f, ink);
        }
    }
}
