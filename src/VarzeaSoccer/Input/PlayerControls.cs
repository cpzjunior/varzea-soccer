using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Rendering;
using NVector2 = System.Numerics.Vector2;

namespace VarzeaSoccer.Input;

/// <summary>
/// Reads the match controls: arrows to run, S to pass, D to shoot and A to cross.
/// Without the ball, S changes player, D marks and A slides. Z cuts to one side and X lets a pass
/// go through. Keyboard and gamepad work at the same time, so there is nothing to configure:
/// whoever moves, plays. Fingers have their own class, <see cref="TouchControls"/>.
/// </summary>
public static class PlayerControls
{
    private const float DeadZone = 0.22f;

    /// <summary>What the person wants in this frame.</summary>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="touch">The fingers, already updated in this frame.</param>
    public static HumanInput Read(InputState input, TouchControls touch) => input.UsingTouch ? touch.Read() : new(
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

/// <summary>
/// The match controls for fingers: a stick that appears under the left thumb and four buttons
/// under the right one. Each finger keeps the job it had when it landed, so a thumb that slips
/// out of the button does not lose the shot.
/// </summary>
public sealed class TouchControls
{
    private const float DeadZone = 0.14f;

    private readonly Dictionary<int, MatchButton> _holding = new();
    private readonly HashSet<MatchButton> _pressed = new();
    private int? _stickFinger;

    /// <summary>Middle of the stick.</summary>
    public Vector2 StickCenter { get; private set; } = TouchLayout.StickHome;

    /// <summary>Where the thumb is.</summary>
    public Vector2 StickThumb { get; private set; } = TouchLayout.StickHome;

    /// <summary>True while a thumb is on the stick.</summary>
    public bool IsStickHeld => _stickFinger is not null;

    /// <summary>True while a finger is on a button.</summary>
    /// <param name="button">Which one.</param>
    public bool IsHeld(MatchButton button) => _holding.ContainsValue(button);

    /// <summary>
    /// Follows the fingers. Called once per frame, even when nobody reads the controls: a finger
    /// that lands before the whistle must still count after it.
    /// </summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    public void Update(IReadOnlyList<TouchPoint> touches)
    {
        _pressed.Clear();
        foreach (var finger in _holding.Keys.Where(id => touches.All(touch => touch.Id != id)).ToArray())
        {
            _holding.Remove(finger);
        }

        if (_stickFinger is { } held && touches.All(touch => touch.Id != held))
        {
            _stickFinger = null;
            StickCenter = StickThumb = TouchLayout.StickHome;
        }

        foreach (var touch in touches)
        {
            if (touch.Started && TouchLayout.MatchButtonAt(touch.Position) is { } button)
            {
                _holding[touch.Id] = button;
                _pressed.Add(button);
            }
            else if (touch.Started && _stickFinger is null && TouchLayout.IsOnStickArea(touch.Position))
            {
                _stickFinger = touch.Id;
                StickCenter = StickThumb = touch.Position;
            }
            else if (touch.Id == _stickFinger)
            {
                MoveStick(touch.Position);
            }
        }
    }

    /// <summary>What the person wants in this frame.</summary>
    public HumanInput Read()
    {
        // The match only listens to the cut with the ball, and to the dummy when a pass is arriving.
        var trick = _pressed.Contains(MatchButton.Trick);
        return new HumanInput(
            Movement(),
            PassPressed: _pressed.Contains(MatchButton.Pass),
            ShootHeld: IsHeld(MatchButton.Shoot),
            CrossPressed: _pressed.Contains(MatchButton.Cross),
            CutPressed: trick,
            DummyPressed: trick);
    }

    /// <summary>
    /// A thumb that goes too far drags the stick along. Without that, turning back would first
    /// need the whole way to the middle.
    /// </summary>
    private void MoveStick(Vector2 thumb)
    {
        StickThumb = thumb;
        var offset = thumb - StickCenter;
        var excess = offset.Length() - TouchLayout.StickRadius;
        if (excess > 0f)
        {
            StickCenter += Vector2.Normalize(offset) * excess;
        }
    }

    /// <summary>Direction and intensity of the stick. Two thirds of the way is already a full run.</summary>
    private NVector2 Movement()
    {
        var offset = (StickThumb - StickCenter) / TouchLayout.StickRadius;
        var length = offset.Length();
        return length < DeadZone ? NVector2.Zero : new NVector2(offset.X, offset.Y) / length * MathF.Min(1f, length * 1.5f);
    }
}
