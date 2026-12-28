using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>The score, and how the neighborhood newspaper saw it.</summary>
public sealed class ResultScene : Scene
{
    /// <summary>Whoever was still pressing buttons must not press "Rematch" by accident.</summary>
    private const float DeafSeconds = 0.6f;

    private readonly MatchFinished _result;
    private readonly Team _mine;
    private readonly Team _rival;
    private readonly string _outcome;
    private readonly string? _detail;
    private readonly string _headline;
    private readonly Menu _menu;
    private readonly string[] _notes;
    private float _seconds;

    /// <summary>Creates the result screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="result">Final score.</param>
    /// <param name="mine">The player's team.</param>
    /// <param name="rival">The other team.</param>
    /// <param name="ground">Where it was.</param>
    /// <param name="next">Builds the next screen in a championship; null after a quick match.</param>
    /// <param name="shootout">Penalties of both teams, if there were any.</param>
    /// <param name="notes">Lines under the newspaper, such as the reputation earned.</param>
    /// <param name="isTitle">True if it was worth a championship.</param>
    public ResultScene(GameServices services, MatchFinished result, Team mine, Team rival, PitchId ground, Func<IScene>? next = null, (int Mine, int Rival)? shootout = null, string[]? notes = null, bool isTitle = false)
        : base(services)
    {
        _result = result;
        _mine = mine;
        _rival = rival;
        _notes = notes ?? Array.Empty<string>();
        var difference = result.Left != result.Right ? result.Left - result.Right : (shootout?.Mine ?? 0) - (shootout?.Rival ?? 0);
        _outcome = difference > 0 ? "won" : difference < 0 ? "lost" : "draw";
        _detail = shootout is { } kicks ? Text.Format("result.penalties", kicks.Mine, kicks.Rival) : result.IsGolden ? Text.Get("result.golden") : null;

        // Chosen once: a random choice inside Draw would change in every frame.
        // The decks outlive the screen, so a headline only comes back after all the others of its kind.
        var kind = Headlines.Choose(
            new MatchNews(difference, result.Left + result.Right == 0, result.IsGolden, shootout is not null, mine.Strength - rival.Strength, isTitle, ground), Random.Shared);
        _headline = $"headline.{kind}.{LineDeck.Shared.Draw($"headline.{kind}", Headlines.LinesOf(kind))}";

        if (next is not null)
        {
            void Continue() => Services.Scenes.Switch(next());
            _menu = new Menu { Top = 540f, OnBack = Continue }.Add(new ButtonItem(() => Text.Get("champ.continue"), Continue));
            return;
        }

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
        renderer.DrawTextCentered(renderer.UiFont, $"{_mine.Initials}  {_result.Left} x {_result.Right}  {_rival.Initials}", new Vector2(640f, 160f), renderer.Theme.Text, 1.7f);
        if (_detail is not null)
        {
            renderer.DrawTextCentered(renderer.UiFont, _detail, new Vector2(640f, 198f), renderer.Theme.Accent, 0.72f);
        }

        // The newspaper is paper in every theme.
        var ink = new Color(36, 32, 30);
        renderer.FillRotatedRect(new Vector2(640f, 338f), 900f, 236f, new Color(20, 18, 16) * 0.5f, 0.012f);
        renderer.FillRotatedRect(new Vector2(634f, 332f), 900f, 236f, new Color(236, 228, 206), 0f);
        renderer.DrawTextCentered(renderer.UiFont, Text.Get("result.newspaper"), new Vector2(634f, 240f), ink, 0.8f);
        renderer.FillRect(214f, 260f, 840f, 3f, ink);

        var names = new object[] { _mine.Name, _rival.Name };
        renderer.DrawWrapped(renderer.UiFont, Text.Format(_headline, names), 634f, 282f, 820f, ink, 1.0f);
        for (var i = 0; i < _notes.Length; i++)
        {
            renderer.DrawText(renderer.UiFont, _notes[i], new Vector2(640f, 466f + i * 32f), i == 0 ? renderer.Theme.Text : renderer.Theme.Accent, TextAlign.Center, 0.72f);
        }

        _menu.Draw(renderer);
    }
}
