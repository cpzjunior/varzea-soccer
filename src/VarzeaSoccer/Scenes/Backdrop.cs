using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Rendering;

namespace VarzeaSoccer.Scenes;

/// <summary>Behind the menus: the ground at dusk, a cow, and the dog that never gives the ball back.</summary>
public sealed class Backdrop
{
    private readonly PitchView _view = new(Pitch.Dirt);
    private readonly Cow _cow = new() { Position = new System.Numerics.Vector2(880f, 420f), LooksLeft = true };
    private readonly Dog _dog = new();
    private readonly Ball _ball = new();
    private float _seconds;

    /// <summary>Moves the dog.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _seconds += deltaSeconds;
        var before = _dog.Position;
        _dog.Position = new System.Numerics.Vector2(
            550f + MathF.Cos(_seconds * 0.7f) * 480f,
            300f + MathF.Sin(_seconds * 1.4f) * 170f);
        _dog.Velocity = (_dog.Position - before) / MathF.Max(deltaSeconds, 0.001f);
        _ball.Position = _dog.Position + new System.Numerics.Vector2(_dog.Velocity.X < 0f ? -30f : 30f, 2f);
    }

    /// <summary>Draws the scene, darkened so the menus can be read over it.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        _view.DrawGround(renderer, Vector2.Zero);
        FigureArt.DrawCow(renderer, _view.ToScreen(_cow.Position), _cow, _seconds);
        FigureArt.DrawDog(renderer, _view.ToScreen(_dog.Position), _dog, _seconds);
        FigureArt.DrawBall(renderer, _view.ToScreen(_ball.Position), _ball, _seconds * 9f);
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, renderer.Theme.Background * 0.74f);
    }
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawText(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, TextAlign.Center, 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f) =>
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text * 0.8f, TextAlign.Center, 0.7f);
}
