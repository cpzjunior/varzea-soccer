using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Input;

namespace VarzeaSoccer.Rendering;

/// <summary>Buttons that menus show on the screen for fingers, like the ones of an arcade cabinet.</summary>
public enum MenuButton
{
    /// <summary>Previous row.</summary>
    Up,

    /// <summary>Next row.</summary>
    Down,

    /// <summary>Previous value of the row.</summary>
    Left,

    /// <summary>Next value of the row.</summary>
    Right,

    /// <summary>Choose the row.</summary>
    Confirm,

    /// <summary>Leave the screen.</summary>
    Back,
}

/// <summary>Buttons under the right thumb during a match, placed like the ones of a gamepad.</summary>
public enum MatchButton
{
    /// <summary>Pass, or change player: at the bottom.</summary>
    Pass,

    /// <summary>Shoot, mark or head: on the right.</summary>
    Shoot,

    /// <summary>Cross or slide: on the left.</summary>
    Cross,

    /// <summary>Cut, or let a pass go through: at the top. The two never make sense at the same time.</summary>
    Trick,
}

/// <summary>
/// Where the on-screen buttons of the touch controls sit, on the 1280x720 virtual screen.
/// Shared by the drawing and the input, so what is seen is what is touched.
/// </summary>
public static class TouchLayout
{
    /// <summary>Center of the directional pad of the menus: under the left thumb, beside the rows.</summary>
    public static readonly Vector2 MenuPad = new(106f, 394f);

    /// <summary>Drawn radius of the directional pad.</summary>
    public const float MenuPadRadius = 96f;

    /// <summary>Center of the button that chooses the row: under the right thumb.</summary>
    public static readonly Vector2 MenuConfirm = new(1174f, 420f);

    /// <summary>Drawn radius of the button that chooses the row.</summary>
    public const float MenuConfirmRadius = 70f;

    /// <summary>Center of the button that leaves the screen: above the other one, and smaller.</summary>
    public static readonly Vector2 MenuBack = new(1174f, 262f);

    /// <summary>Drawn radius of the button that leaves the screen.</summary>
    public const float MenuBackRadius = 46f;

    /// <summary>Where the rows of a menu begin and end, to stay clear of the buttons.</summary>
    public const float MenuLeft = 214f;

    /// <summary>See <see cref="MenuLeft"/>.</summary>
    public const float MenuRight = 1092f;

    /// <summary>How far down the menu buttons go on screens with something to read above a menu at the bottom.</summary>
    public const float LowMenuShift = 176f;

    /// <summary>Top of the bar of buttons, on screens whose content needs the whole width.</summary>
    public const float MenuBarTop = 646f;

    /// <summary>
    /// The bar at the bottom of those screens: the arrows under the left thumb, "back" in the middle
    /// and the confirm button under the right thumb.
    /// </summary>
    public static readonly IReadOnlyDictionary<MenuButton, Rectangle> MenuBar = new Dictionary<MenuButton, Rectangle>
    {
        [MenuButton.Left] = new(26, (int)MenuBarTop, 150, 68),
        [MenuButton.Up] = new(186, (int)MenuBarTop, 150, 68),
        [MenuButton.Down] = new(346, (int)MenuBarTop, 150, 68),
        [MenuButton.Right] = new(506, (int)MenuBarTop, 150, 68),
        [MenuButton.Back] = new(740, (int)MenuBarTop, 150, 68),
        [MenuButton.Confirm] = new(974, (int)MenuBarTop, 280, 68),
    };

    /// <summary>Drawn radius of the buttons of a match.</summary>
    public const float MatchButtonRadius = 50f;

    /// <summary>How far the thumb goes for a full run.</summary>
    public const float StickRadius = 84f;

    /// <summary>Where the stick waits for a thumb. It moves to wherever the thumb lands.</summary>
    public static readonly Vector2 StickHome = new(150f, 560f);

    /// <summary>Center of the pause button.</summary>
    public static readonly Vector2 Pause = new(1234f, 46f);

    /// <summary>Drawn radius of the pause button.</summary>
    public const float PauseRadius = 30f;

    /// <summary>The left part of the screen is all stick, except the top, where the score is.</summary>
    private static readonly Rectangle StickArea = new(0, 130, 600, 590);

    private static readonly Vector2 MatchPad = new(1120f, 560f);

    private const float MatchButtonDistance = 88f;

    /// <summary>The middle of the pad has no direction, so an indecisive tap does nothing.</summary>
    private const float MenuPadDeadZone = 18f;

    /// <summary>Fingers are imprecise: buttons react a little outside their drawing.</summary>
    private const float Margin = 22f;

    /// <summary>The menu button that a finger has just pressed, or null.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="shift">How far down the buttons are drawn (0 or <see cref="LowMenuShift"/>).</param>
    public static MenuButton? PressedMenuButton(IReadOnlyList<TouchPoint> touches, float shift = 0f)
    {
        foreach (var touch in touches)
        {
            if (touch.Started && MenuButtonAt(touch.Position - new Vector2(0f, shift)) is { } button)
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// The menu button at a point, or null. The pad is one large circle: the direction is the
    /// side of its center that was touched, so there are no gaps between the arrows.
    /// </summary>
    /// <param name="point">Position on the virtual screen, for buttons that are not shifted.</param>
    public static MenuButton? MenuButtonAt(Vector2 point)
    {
        if (Vector2.Distance(point, MenuConfirm) <= MenuConfirmRadius + Margin)
        {
            return MenuButton.Confirm;
        }

        if (Vector2.Distance(point, MenuBack) <= MenuBackRadius + Margin)
        {
            return MenuButton.Back;
        }

        var side = point - MenuPad;
        if (side.Length() is < MenuPadDeadZone or > MenuPadRadius)
        {
            return null;
        }

        return MathF.Abs(side.X) > MathF.Abs(side.Y)
            ? side.X < 0f ? MenuButton.Left : MenuButton.Right
            : side.Y < 0f ? MenuButton.Up : MenuButton.Down;
    }

    /// <summary>The button of the bar that a finger pressed in this frame, or null.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    public static MenuButton? PressedBarButton(IReadOnlyList<TouchPoint> touches)
    {
        foreach (var touch in touches)
        {
            foreach (var (button, bounds) in MenuBar)
            {
                if (touch.Started && bounds.Contains(touch.Position.ToPoint()))
                {
                    return button;
                }
            }
        }

        return null;
    }

    /// <summary>Center of a button of the match.</summary>
    /// <param name="button">Which one.</param>
    public static Vector2 CenterOf(MatchButton button) => MatchPad + MatchButtonDistance * button switch
    {
        MatchButton.Pass => new Vector2(0f, 1f),
        MatchButton.Shoot => new Vector2(1f, 0f),
        MatchButton.Cross => new Vector2(-1f, 0f),
        _ => new Vector2(0f, -1f),
    };

    /// <summary>The button of the match at a point, or null. Between two of them, the closest.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static MatchButton? MatchButtonAt(Vector2 point)
    {
        MatchButton? closest = null;
        var shortest = MatchButtonRadius + Margin;
        foreach (var button in Enum.GetValues<MatchButton>())
        {
            var distance = Vector2.Distance(point, CenterOf(button));
            if (distance <= shortest)
            {
                closest = button;
                shortest = distance;
            }
        }

        return closest;
    }

    /// <summary>True if a thumb that lands there takes the stick.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnStickArea(Vector2 point) => StickArea.Contains(point.ToPoint());

    /// <summary>True if a point is on the pause button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnPause(Vector2 point) => Vector2.Distance(point, Pause) <= PauseRadius + Margin;
}

/// <summary>Draws the touch controls of the match and of the penalties, see-through, over the game.</summary>
public static class TouchDrawing
{
    private static readonly Color Ink = new(16, 18, 24);

    /// <summary>The stick: where it is held, or where it waits.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="controls">The fingers.</param>
    public static void DrawStick(Renderer renderer, TouchControls controls)
    {
        var strength = controls.IsStickHeld ? 1f : 0.55f;
        renderer.FillCircle(controls.StickCenter, TouchLayout.StickRadius, Ink * (0.42f * strength));
        renderer.FillCircle(controls.StickThumb, 38f, Color.White * (0.5f * strength));
    }

    /// <summary>A button of the match.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="button">Which one.</param>
    /// <param name="label">What it does now.</param>
    /// <param name="isHeld">True while a finger is on it.</param>
    /// <param name="isUseful">False to show it faint, when it would do nothing.</param>
    public static void DrawButton(Renderer renderer, MatchButton button, string label, bool isHeld, bool isUseful = true)
    {
        var center = TouchLayout.CenterOf(button);
        var strength = isUseful ? 1f : 0.4f;
        renderer.FillCircle(center, TouchLayout.MatchButtonRadius, (isHeld ? renderer.Theme.Accent : Ink) * (0.62f * strength));

        // Long words shrink instead of leaving the button.
        var scale = MathF.Min(0.7f, 88f / MathF.Max(1f, renderer.MeasureWidth(renderer.UiFont, label)));
        renderer.DrawTextCentered(renderer.UiFont, label, center, (isHeld ? Ink : Color.White) * strength, scale);
    }

    /// <summary>The pause button.</summary>
    /// <param name="renderer">Where to draw.</param>
    public static void DrawPause(Renderer renderer)
    {
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, Ink * 0.62f);
        renderer.FillRect(TouchLayout.Pause.X - 9f, TouchLayout.Pause.Y - 11f, 6f, 22f, Color.White);
        renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 6f, 22f, Color.White);
    }
}
