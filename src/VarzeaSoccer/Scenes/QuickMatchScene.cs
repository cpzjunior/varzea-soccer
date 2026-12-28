using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>Chooses the teams and the rules of a single match. The choices are saved.</summary>
public sealed class QuickMatchScene : Scene
{
    private static readonly bool[] HomeOrAway = { true, false };
    private static readonly int[] TeamSizes = Enumerable.Range(MatchRules.MinPlayers, MatchRules.MaxPlayers - MatchRules.MinPlayers + 1).ToArray();

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly MenuItem _mineItem;
    private readonly MenuItem _rivalItem;
    private readonly MenuItem _rivalCountryItem;
    private readonly MenuItem _chaosItem;
    private readonly MenuItem _homeItem;
    private readonly MenuItem _pitchItem;
    private string _about;

    /// <summary>Builds the setup menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public QuickMatchScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var quick = services.Settings.QuickMatch;

        // The favorites always come back; what is chosen here is only for now.
        quick.MyTeam = services.Settings.FavoriteTeam ?? quick.MyTeam;
        quick.RivalTeam = services.Settings.FavoriteRival ?? quick.RivalTeam;
        _about = quick.MyTeam;

        _mineItem = new TeamItem(() => Text.Get("quick.myTeam"), () => quick.MyTeam, AnyTeam, v => Change(() => quick.MyTeam = v));
        _rivalItem = new TeamItem(() => Text.Get("quick.rivalTeam"), () => quick.RivalTeam, AnyTeam, v => Change(() => quick.RivalTeam = v));
        var mineCountryItem = new CountryItem(() => Text.Get("quick.myCountry"), CountryName, () => quick.MyTeam, AnyTeam, v => Change(() => quick.MyTeam = v));
        _rivalCountryItem = new CountryItem(() => Text.Get("quick.rivalCountry"), CountryName, () => quick.RivalTeam, AnyTeam, v => Change(() => quick.RivalTeam = v));
        _homeItem = Choice("quick.ground", HomeOrAway, () => quick.AtHome, v => quick.AtHome = v, v => Text.Get(v ? "quick.home" : "quick.away"));
        _pitchItem = Choice("quick.pitch", Enum.GetValues<PitchId>(), () => quick.Ground, v => quick.Ground = v, v => Text.Get($"pitch.{v}"));
        _chaosItem = Choice("quick.chaos", Enum.GetValues<ChaosLevel>(), () => quick.Chaos, v => quick.Chaos = v, v => Text.Get($"chaos.{v}"));

        _menu = new Menu { Top = 84f, Width = 980f, RowHeight = 33.5f, TextScale = 0.74f, OnBack = GoBack, ConfirmGoesToStart = true }
            .Add(new ButtonItem(() => Text.Get("quick.start"), Start))
            .Add(mineCountryItem)
            .Add(_mineItem)
            .Add(_rivalCountryItem)
            .Add(_rivalItem)
            .Add(_homeItem)
            .Add(_pitchItem)
            .Add(Choice("quick.players", TeamSizes, () => quick.PlayersPerSide, v => quick.PlayersPerSide = v, v => $"{v} x {v}"))
            .Add(Choice("quick.half", QuickMatchSettings.HalfOptions, () => quick.HalfSeconds, v => quick.HalfSeconds = v, v => $"{v} s"))
            .Add(Choice("quick.difficulty", Enum.GetValues<Difficulty>(), () => quick.Difficulty, v => quick.Difficulty = v, v => Text.Get($"difficulty.{v}")))
            .Add(_chaosItem)
            .Add(new ButtonItem(() => Text.Get("quick.back"), GoBack));
    }

    /// <summary>Creates the match described by the saved choices.</summary>
    /// <param name="services">Shared game services.</param>
    public static MatchScene CreateMatch(GameServices services)
    {
        var quick = services.Settings.QuickMatch;
        quick.Sanitize();
        var mine = TeamCatalog.Find(quick.MyTeam)!;
        var rival = TeamCatalog.Find(quick.RivalTeam)!;
        return new MatchScene(services, new MatchSetup(
            quick.ToRules(), mine, rival, quick.AtHome, quick.MateLevel(), quick.RivalLevel(),
            result => new ResultScene(services, result, mine, rival, quick.Ground)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
        var quick = Services.Settings.QuickMatch;
        _about = _menu.Selected == _rivalItem || _menu.Selected == _rivalCountryItem ? quick.RivalTeam : quick.MyTeam;
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("quick.title"), 22f);
        _menu.Draw(renderer);

        renderer.FillRect(110f, 494f, 1060f, 150f, renderer.Theme.Panel * 0.94f);
        if (_menu.Selected == _chaosItem || _menu.Selected == _homeItem || _menu.Selected == _pitchItem)
        {
            var quick = Services.Settings.QuickMatch;
            var help = _menu.Selected == _homeItem ? "quick.ground.help"
                : _menu.Selected == _pitchItem ? $"pitch.{quick.Ground}.about"
                : $"chaos.{quick.Chaos}.help";
            renderer.DrawWrapped(renderer.UiFont, Text.Get(help), 640f, 532f, 980f, renderer.Theme.Text, 0.68f);
        }
        else
        {
            TeamCard.Draw(renderer, Text, TeamCatalog.Find(_about)!, Services.Settings.TeamStrength);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Shortcut for a row that saves after every change.</summary>
    private ChoiceItem<T> Choice<T>(string labelKey, T[] options, Func<T> get, Action<T> set, Func<T, string> format) =>
        new(() => Text.Get(labelKey), options, get, value => Change(() => set(value)), format);

    /// <summary>Every team may play, even against itself: one of them wears the second kit.</summary>
    private static bool AnyTeam(Team team) => true;

    /// <summary>Applies a change and saves.</summary>
    private void Change(Action apply)
    {
        apply();
        Services.SaveSettings();
    }

    /// <summary>Starts the match.</summary>
    private void Start() => Services.Scenes.Switch(CreateMatch(Services));

    /// <summary>Returns to the previous screen.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);

    /// <summary>Name of a country in the current language.</summary>
    private string CountryName(string code) => Text.Get($"country.{code}");
}
