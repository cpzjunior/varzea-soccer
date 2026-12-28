using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Input;
using VarzeaSoccer.Rendering;
using Xunit;

namespace VarzeaSoccer.Tests;

/// <summary>The match controls for fingers. Fingers are plain data, so no screen is needed.</summary>
public class TouchTests
{
    private static readonly Vector2 LeftThumb = new(200f, 400f);

    private readonly TouchControls _controls = new();

    [Fact]
    public void The_stick_appears_under_the_thumb_and_goes_home_after_it()
    {
        Touch(new TouchPoint(1, true, LeftThumb));
        Assert.True(_controls.IsStickHeld);
        Assert.Equal(LeftThumb, _controls.StickCenter);
        Assert.Equal(0f, _controls.Read().Move.Length());

        Touch(new TouchPoint(1, false, LeftThumb + new Vector2(80f, 0f)));
        Assert.Equal(1f, _controls.Read().Move.X, 3);
        Assert.Equal(0f, _controls.Read().Move.Y, 3);

        Touch();
        Assert.False(_controls.IsStickHeld);
        Assert.Equal(TouchLayout.StickHome, _controls.StickCenter);
        Assert.Equal(0f, _controls.Read().Move.Length());
    }

    [Fact]
    public void A_thumb_that_goes_too_far_drags_the_stick_and_can_turn_back_at_once()
    {
        Touch(new TouchPoint(1, true, LeftThumb));
        Touch(new TouchPoint(1, false, LeftThumb + new Vector2(300f, 0f)));
        Assert.InRange(_controls.Read().Move.Length(), 0.99f, 1.01f);

        Touch(new TouchPoint(1, false, LeftThumb + new Vector2(150f, 0f)));
        Assert.True(_controls.Read().Move.X < -0.5f);
    }

    [Fact]
    public void Running_and_shooting_use_one_finger_each()
    {
        var shoot = TouchLayout.CenterOf(MatchButton.Shoot);
        Touch(new TouchPoint(1, true, LeftThumb), new TouchPoint(2, true, shoot));

        // The second thumb slips out of the button: the shot goes on charging.
        Touch(new TouchPoint(1, false, LeftThumb + new Vector2(0f, 70f)), new TouchPoint(2, false, shoot - new Vector2(200f, 0f)));
        var input = _controls.Read();
        Assert.True(input.ShootHeld);
        Assert.True(input.Move.Y > 0.9f);

        Touch(new TouchPoint(1, false, LeftThumb + new Vector2(0f, 70f)));
        Assert.False(_controls.Read().ShootHeld);
        Assert.True(_controls.IsStickHeld);
    }

    [Fact]
    public void A_button_that_is_held_is_only_pressed_once()
    {
        var pass = TouchLayout.CenterOf(MatchButton.Pass);
        Touch(new TouchPoint(3, true, pass));
        Assert.True(_controls.Read().PassPressed);
        Touch(new TouchPoint(3, false, pass));
        Assert.False(_controls.Read().PassPressed);
        Assert.True(_controls.IsHeld(MatchButton.Pass));
    }

    [Fact]
    public void The_trick_button_cuts_and_lets_the_pass_go_through()
    {
        Touch(new TouchPoint(1, true, TouchLayout.CenterOf(MatchButton.Trick)));
        Assert.True(_controls.Read().CutPressed);
        Assert.True(_controls.Read().DummyPressed);
        Assert.False(_controls.Read().CrossPressed);
    }

    [Fact]
    public void Every_control_is_on_the_screen_and_none_covers_another()
    {
        foreach (var button in Enum.GetValues<MatchButton>())
        {
            var center = TouchLayout.CenterOf(button);
            Assert.InRange(center.X, TouchLayout.MatchButtonRadius, GameInfo.VirtualWidth - TouchLayout.MatchButtonRadius);
            Assert.InRange(center.Y, TouchLayout.MatchButtonRadius, GameInfo.VirtualHeight - TouchLayout.MatchButtonRadius);
            Assert.Equal(button, TouchLayout.MatchButtonAt(center));
            Assert.False(TouchLayout.IsOnStickArea(center));
            Assert.False(TouchLayout.IsOnPause(center));
            Assert.All(Enum.GetValues<MatchButton>().Where(other => other != button), other =>
                Assert.True(Vector2.Distance(center, TouchLayout.CenterOf(other)) > TouchLayout.MatchButtonRadius * 2f));
        }

        Assert.False(TouchLayout.IsOnStickArea(TouchLayout.Pause));
        Assert.True(TouchLayout.IsOnStickArea(TouchLayout.StickHome));
    }

    [Fact]
    public void The_bar_has_every_menu_button_on_the_screen_and_none_covers_another()
    {
        Assert.Equal(Enum.GetValues<MenuButton>().Length, TouchLayout.MenuBar.Count);
        foreach (var (button, bounds) in TouchLayout.MenuBar)
        {
            Assert.True(new Rectangle(0, 0, GameInfo.VirtualWidth, GameInfo.VirtualHeight).Contains(bounds));
            Assert.Equal(button, TouchLayout.PressedBarButton(new[] { new TouchPoint(1, true, bounds.Center.ToVector2()) }));
            Assert.Null(TouchLayout.PressedBarButton(new[] { new TouchPoint(1, false, bounds.Center.ToVector2()) }));
            Assert.All(TouchLayout.MenuBar.Where(other => other.Key != button), other => Assert.False(bounds.Intersects(other.Value)));
        }
    }

    private void Touch(params TouchPoint[] fingers) => _controls.Update(fingers);
}
