using System;
using Microsoft.Xna.Framework.Input;
using VarzeaSoccer.Core.Ai;
using NVector2 = System.Numerics.Vector2;

namespace VarzeaSoccer.Input;

/// <summary>
/// Reads the match controls: arrows to run, S to pass, D to shoot and A to cross.
/// Without the ball, S changes player, D marks and A slides. Z cuts to one side and X lets a pass
/// go through. Keyboard and gamepad work at the same time, so there is nothing to configure:
/// whoever moves, plays.
/// </summary>
public static class PlayerControls
{
    private const float DeadZone = 0.22f;

    /// <summary>What the person wants in this frame.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public static HumanInput Read(InputState input) => new(
        Movement(input),
        PassPressed: input.Pressed(Keys.S) || input.Pressed(Buttons.A),
        ShootHeld: input.IsDown(Keys.D) || input.IsDown(Buttons.B),
        CrossPressed: input.Pressed(Keys.A) || input.Pressed(Buttons.X),
        CutPressed: input.Pressed(Keys.Z) || input.Pressed(Buttons.Y),
        DummyPressed: input.Pressed(Keys.X) || input.Pressed(Buttons.LeftShoulder));

    /// <summary>Direction from the arrows, D-pad or left stick.</summary>
    private static NVector2 Movement(InputState input)
    {
        var direction = NVector2.Zero;
        direction.Y -= input.IsDown(Keys.Up) || input.IsDown(Buttons.DPadUp) ? 1f : 0f;
        direction.Y += input.IsDown(Keys.Down) || input.IsDown(Buttons.DPadDown) ? 1f : 0f;
        direction.X -= input.IsDown(Keys.Left) || input.IsDown(Buttons.DPadLeft) ? 1f : 0f;
        direction.X += input.IsDown(Keys.Right) || input.IsDown(Buttons.DPadRight) ? 1f : 0f;
        if (direction != NVector2.Zero)
        {
            // Diagonals would otherwise be about 41% faster.
            return NVector2.Normalize(direction);
        }

        // Stick Y is positive when pushed up; screen Y grows downward.
        var thumb = input.Pad.ThumbSticks.Left;
        var stick = new NVector2(thumb.X, -thumb.Y);
        var length = stick.Length();
        return length < DeadZone ? NVector2.Zero : stick / length * MathF.Min(1f, (length - DeadZone) / (1f - DeadZone));
    }
}
