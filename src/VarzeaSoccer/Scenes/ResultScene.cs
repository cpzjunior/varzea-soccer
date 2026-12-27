using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>The score, and how the neighborhood newspaper saw it.</summary>
public sealed class ResultScene : Scene
{
    /// <summary>Headlines per outcome: <c>headline.won.0</c> to <c>headline.won.3</c>.</summary>
    public const int HeadlinesPerOutcome = 4;

    /// <summary>Whoever was still sprinting with Space must not press "Rematch" by accident.</summary>
    private const float DeafSeconds = 0.6f;

    private readonly MatchFinished _result;
    private readonly Team _mine;
    private readonly Team _rival;
    private readonly string _outcome;
    private readonly int _headline;
    private readonly Menu _menu;
    private float _seconds;

    /// <summary>Creates the result screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="result">Final score.</param>
    /// <param name="mine">The player's team.</param>
    /// <param name="rival">The other team.</param>
    public ResultScene(GameServices services, MatchFinished result, Team mine, Team rival)
        : base(services)
    {
        _result = result;
        _mine = mine;
        _rival = rival;
        _outcome = result.Left > result.Right ? "won" : result.Left < result.Right ? "lost" : "draw";

        // Chosen once: a random choice inside Draw would change in every frame.
        _headline = Random.Shared.Next(HeadlinesPerOutcome);

        var menu = new MainMenuScene(services);
        _menu = new Menu { Top = 500f, OnBack = () => Services.Scenes.Switch(menu) }
            .Add(new ButtonItem(() => Text.Get("result.rematch"), () => Services.Scenes.Switch(QuickMatchScene.CreateMatch(Services))))
            .Add(new ButtonItem(() => Text.Get("quick.title"), () => Services.Scenes.Switch(new QuickMatchScene(Services, menu))))
            .Add(new ButtonItem(() => Text.Get("result.menu"), () => Services.Scenes.Switch(menu)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _seconds += deltaSeconds;
        if (_seconds > DeafSeconds)
        {
            _menu.Update(Input, Services.Audio);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        renderer.DrawText(renderer.TitleFont, Text.Get($"result.{_outcome}"), new Vector2(640f, 40f), renderer.Theme.Accent, TextAlign.Center);
        renderer.DrawTextCentered(renderer.UiFont, $"{_mine.Tag}  {_result.Left} x {_result.Right}  {_rival.Tag}", new Vector2(640f, 160f), renderer.Theme.Text, 1.7f);

        // The newspaper is paper in every theme.
        var ink = new Color(36, 32, 30);
        renderer.FillRotatedRect(new Vector2(640f, 338f), 900f, 236f, new Color(20, 18, 16) * 0.5f, 0.012f);
        renderer.FillRotatedRect(new Vector2(634f, 332f), 900f, 236f, new Color(236, 228, 206), 0f);
        renderer.DrawTextCentered(renderer.UiFont, Text.Get("result.newspaper"), new Vector2(634f, 240f), ink, 0.8f);
        renderer.FillRect(214f, 260f, 840f, 3f, ink);

        var names = new object[] { _mine.Name, _rival.Name };
        renderer.DrawWrapped(renderer.UiFont, Text.Format($"headline.{_outcome}.{_headline}", names), 634f, 282f, 820f, ink, 1.0f);
        _menu.Draw(renderer);
    }
}
