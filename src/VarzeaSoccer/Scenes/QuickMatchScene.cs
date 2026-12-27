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
    private readonly MenuItem _chaosItem;
    private readonly MenuItem _homeItem;
    private string _about;

    /// <summary>Builds the setup menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public QuickMatchScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var quick = services.Settings.QuickMatch;
        _about = quick.MyTeam;

        _mineItem = new TeamItem(() => Text.Get("quick.myTeam"), () => quick.MyTeam, () => quick.RivalTeam, v => Change(() => quick.MyTeam = v));
        _rivalItem = new TeamItem(() => Text.Get("quick.rivalTeam"), () => quick.RivalTeam, () => quick.MyTeam, v => Change(() => quick.RivalTeam = v));
        _homeItem = Choice("quick.ground", HomeOrAway, () => quick.AtHome, v => quick.AtHome = v, v => Text.Get(v ? "quick.home" : "quick.away"));
        _chaosItem = Choice("quick.chaos", Enum.GetValues<ChaosLevel>(), () => quick.Chaos, v => quick.Chaos = v, v => Text.Get($"chaos.{v}"));

        _menu = new Menu { Top = 104f, Width = 900f, RowHeight = 42f, TextScale = 0.86f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("quick.start"), Start))
            .Add(_mineItem)
            .Add(_rivalItem)
            .Add(_homeItem)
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
            quick.ToRules(), mine, rival, quick.AtHome, quick.MateProfile(), quick.RivalProfile(),
            result => new ResultScene(services, result, mine, rival)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
        var quick = Services.Settings.QuickMatch;
        _about = _menu.Selected == _rivalItem ? quick.RivalTeam : quick.MyTeam;
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("quick.title"), 22f);
        _menu.Draw(renderer);

        renderer.FillRect(110f, 494f, 1060f, 150f, renderer.Theme.Panel * 0.94f);
        if (_menu.Selected == _chaosItem || _menu.Selected == _homeItem)
        {
            var help = _menu.Selected == _homeItem ? "quick.ground.help" : $"chaos.{Services.Settings.QuickMatch.Chaos}.help";
            renderer.DrawWrapped(renderer.UiFont, Text.Get(help), 640f, 532f, 980f, renderer.Theme.Text, 0.68f);
        }
        else
        {
            DrawTeam(renderer, TeamCatalog.Find(_about)!);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Kits and biography of a team.</summary>
    private void DrawTeam(Renderer renderer, Team team)
    {
        DrawShirt(renderer, new Vector2(176f, 566f), team.FirstKit);
        DrawShirt(renderer, new Vector2(246f, 566f), team.SecondKit);
        renderer.DrawText(renderer.UiFont, $"{team.Tag}  ·  {Text.Get($"country.{team.Country}")}", new Vector2(718f, 504f), renderer.Theme.Accent, TextAlign.Center, 0.72f);
        renderer.DrawWrapped(renderer.UiFont, Text.Get($"team.{team.Tag}.about"), 718f, 536f, 850f, renderer.Theme.Text, 0.58f);
    }

    /// <summary>A shirt with its shorts.</summary>
    private static void DrawShirt(Renderer renderer, Vector2 center, KitColor kit)
    {
        var paint = KitPaint.Of(kit);
        var edge = new Color(120, 126, 140);
        renderer.FillRotatedRect(center + new Vector2(-19f, -12f), 20f, 16f, edge, -0.6f);
        renderer.FillRotatedRect(center + new Vector2(19f, -12f), 20f, 16f, edge, 0.6f);
        renderer.FillRect(center.X - 18f, center.Y - 24f, 36f, 64f, edge);
        renderer.FillRotatedRect(center + new Vector2(-18f, -12f), 17f, 12f, paint, -0.6f);
        renderer.FillRotatedRect(center + new Vector2(18f, -12f), 17f, 12f, paint, 0.6f);
        renderer.FillRect(center.X - 16f, center.Y - 22f, 32f, 38f, paint);
        renderer.FillRect(center.X - 16f, center.Y + 19f, 32f, 19f, paint);
    }

    /// <summary>Shortcut for a row that saves after every change.</summary>
    private ChoiceItem<T> Choice<T>(string labelKey, T[] options, Func<T> get, Action<T> set, Func<T, string> format) =>
        new(() => Text.Get(labelKey), options, get, value => Change(() => set(value)), format);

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

    /// <summary>A team row that skips the team already chosen on the other row.</summary>
    private sealed class TeamItem : MenuItem
    {
        private readonly Func<string> _get;
        private readonly Func<string> _other;
        private readonly Action<string> _set;

        /// <summary>Creates the row.</summary>
        public TeamItem(Func<string> label, Func<string> get, Func<string> other, Action<string> set)
            : base(label)
        {
            _get = get;
            _other = other;
            _set = set;
        }

        /// <inheritdoc />
        public override string Value => TeamCatalog.Find(_get())?.Name ?? _get();

        /// <inheritdoc />
        public override bool IsAdjustable => true;

        /// <inheritdoc />
        public override void Activate() => Adjust(1);

        /// <inheritdoc />
        public override void Adjust(int direction)
        {
            var free = TeamCatalog.All.Where(team => team.Tag != _other()).Select(team => team.Tag).ToList();
            var index = Math.Max(0, free.IndexOf(_get()));
            _set(free[(index + direction + free.Count) % free.Count]);
        }
    }
}
