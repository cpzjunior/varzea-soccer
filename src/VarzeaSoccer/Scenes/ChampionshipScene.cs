using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>What the right side of the championship screen shows.</summary>
public enum ChampionshipView
{
    /// <summary>Points of the groups.</summary>
    Table,

    /// <summary>The knockout rounds.</summary>
    Bracket,

    /// <summary>Matches of the last round.</summary>
    Results,
}

/// <summary>
/// Who owns the championship on the screen: the menu, where it stands alone, or the career. The
/// screen only knows this, so both use the same one.
/// </summary>
public interface IChampionshipHost
{
    /// <summary>The championship.</summary>
    ChampionshipRun Run { get; }

    /// <summary>Players and length of the matches.</summary>
    QuickMatchSettings Match { get; }

    /// <summary>Level of the player's teammates, before counting the strength of the team.</summary>
    float MateLevel { get; }

    /// <summary>Level of the rivals, before counting their strength.</summary>
    float RivalLevel { get; }

    /// <summary>Goalkeeper of the rivals in a shootout.</summary>
    Difficulty Difficulty { get; }

    /// <summary>Translation key of the button that leaves a finished championship.</summary>
    string CloseKey { get; }

    /// <summary>Records and saves the result of the player.</summary>
    /// <param name="score">How the match ended.</param>
    /// <returns>Lines to show with the result.</returns>
    string[] Record(PlayerScore score);

    /// <summary>What to add to the ceremony when the player wins it.</summary>
    Celebration Celebrate();

    /// <summary>Forgets the championship.</summary>
    /// <returns>The screen that comes next.</returns>
    IScene Close();
}

/// <summary>A championship started from the main menu.</summary>
/// <param name="services">Shared game services.</param>
public sealed class LooseChampionship(GameServices services) : IChampionshipHost
{
    /// <inheritdoc />
    public ChampionshipRun Run => services.Championship.Run ?? throw new InvalidOperationException("There is no championship in progress.");

    /// <inheritdoc />
    public QuickMatchSettings Match => services.Championship.Match;

    /// <inheritdoc />
    public float MateLevel => Match.MateLevel();

    /// <inheritdoc />
    public float RivalLevel => Match.RivalLevel();

    /// <inheritdoc />
    public Difficulty Difficulty => Match.Difficulty;

    /// <inheritdoc />
    public string CloseKey => "champ.another";

    /// <inheritdoc />
    public string[] Record(PlayerScore score)
    {
        Run.Complete(score, new Random(GameServices.NewSeed()));
        services.SaveChampionship();
        return Array.Empty<string>();
    }

    /// <inheritdoc />
    public Celebration Celebrate() => Celebration.Simple;

    /// <inheritdoc />
    public IScene Close()
    {
        services.Championship.Run = null;
        services.SaveChampionship();
        return new ChampionshipSelectScene(services);
    }
}

/// <summary>
/// Between two matches: the next rival on the left, and the table, the bracket or the results on
/// the right. At the end, the champion.
/// </summary>
public sealed class ChampionshipScene : Scene
{
    /// <summary>Lines for whoever wins it: <c>champ.won.0</c> and so on.</summary>
    public const int EndingLines = 4;

    private const float Left = 40f;
    private const float LeftWidth = 400f;
    private const float Right = 470f;
    private const float RightWidth = 770f;

    /// <summary>From the top of the panels to the first row of the menu.</summary>
    private const float MenuOffset = 362f;

    private readonly IChampionshipHost _host;
    private readonly ChampionshipRun _run;
    private readonly Championship _championship;
    private readonly Menu _menu;
    private readonly Menu _giveUpMenu;
    private readonly MatchEffects _effects = new();
    private readonly int _line = Random.Shared.Next(EndingLines);
    private ChampionshipView _view;
    private bool _isGivingUp;
    private float _nextParty;
    private float _top = 92f;

    /// <summary>Creates the screen of the championship in progress.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="host">Who owns the championship.</param>
    public ChampionshipScene(GameServices services, IChampionshipHost host)
        : base(services)
    {
        _host = host;
        _run = host.Run;
        _championship = _run.Championship();
        var views = Views();
        _view = _run.Rounds[Math.Min(_run.CurrentRound, _run.Rounds.Count - 1)].Stage == Stage.Group ? ChampionshipView.Table : ChampionshipView.Bracket;

        _menu = new Menu { CenterX = Left + LeftWidth / 2f, Top = _top + MenuOffset, Width = LeftWidth, RowHeight = 40f, TextScale = 0.7f, OnBack = GoToMenu, HasButtonBar = true };
        if (!_run.IsOver())
        {
            var quick = services.Settings.QuickMatch;
            _menu.Add(new ButtonItem(() => Text.Get("champ.play"), () => Services.Scenes.Switch(CreateMatch(Services, _host))));
            _menu.Add(new ChoiceItem<ChaosLevel>(() => Text.Get("champ.chaos"), Enum.GetValues<ChaosLevel>(), () => quick.Chaos, SetChaos, v => Text.Get($"chaos.{v}")));
        }
        else
        {
            _menu.Add(new ButtonItem(() => Text.Get(_host.CloseKey), Close));
        }

        if (views.Length > 1)
        {
            _menu.Add(new ChoiceItem<ChampionshipView>(() => Text.Get("champ.view"), views, () => _view, v => _view = v, v => Text.Get($"champ.view.{v}")));
        }

        if (!_run.IsOver())
        {
            _menu.Add(new ButtonItem(() => Text.Get("champ.giveUp"), () => _isGivingUp = true));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.menu"), GoToMenu));

        // "No" comes first, so it is the one selected.
        _giveUpMenu = new Menu { Top = 360f, Width = 520f, OnBack = () => _isGivingUp = false }
            .Add(new ButtonItem(() => Text.Get("champ.giveUp.no"), () => _isGivingUp = false))
            .Add(new ButtonItem(() => Text.Get("champ.giveUp.yes"), Close));
    }

    private bool IsMine => _run.Champion() == _run.MyTeam;

    /// <summary>The championship in progress, or the screen to start one.</summary>
    /// <param name="services">Shared game services.</param>
    public static IScene Open(GameServices services) =>
        services.Championship.Run is null ? new ChampionshipSelectScene(services) : new ChampionshipScene(services, new LooseChampionship(services));

    /// <inheritdoc />
    public override void Enter()
    {
        _effects.Enabled = Services.Settings.VisualEffects;
        if (_run.IsOver() && IsMine)
        {
            Services.Audio.Play(Audio.SoundCue.Cheer);
        }
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);

        // Everything goes up a little, and the buttons for fingers fit below without hiding anything.
        _top = Input.UsingTouch ? 68f : 92f;
        _menu.Top = _top + MenuOffset;
        (_isGivingUp ? _giveUpMenu : _menu).Update(Input, Services.Audio);
        _effects.Update(deltaSeconds);
        _nextParty -= deltaSeconds;
        if (_run.IsOver() && IsMine && _nextParty <= 0f)
        {
            _nextParty = 5f;
            var paint = KitPaint.Of(TeamCatalog.Find(_run.MyTeam)!.FirstKit);
            _effects.StartParty(0f, GameInfo.VirtualWidth, new[] { paint, paint, new Color(255, 214, 90), Color.White });
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        renderer.DrawText(renderer.UiFont, _championship.Name, new Vector2(640f, _top - 68f), renderer.Theme.Accent, TextAlign.Center, 1.25f);
        renderer.FillRect(Left - 14f, _top, LeftWidth + 28f, 568f, renderer.Theme.Panel * 0.9f);
        renderer.FillRect(Right - 14f, _top, RightWidth + 28f, 568f, renderer.Theme.Panel * 0.9f);

        if (_run.IsOver())
        {
            DrawEnding(renderer);
        }
        else
        {
            DrawNext(renderer);
        }

        switch (_view)
        {
            case ChampionshipView.Table when _run.Groups.Count == 1:
                DrawLeague(renderer);
                break;
            case ChampionshipView.Table:
                DrawGroups(renderer);
                break;
            case ChampionshipView.Bracket:
                DrawBracket(renderer);
                break;
            default:
                DrawResults(renderer);
                break;
        }

        _effects.DrawRockets(renderer);
        _effects.DrawParticles(renderer);
        _menu.Draw(renderer);
        if (!Input.UsingTouch)
        {
            // With fingers, the buttons are there.
            ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"), 676f);
        }
        if (_isGivingUp)
        {
            ScreenDrawing.Dim(renderer, 0.7f);
            renderer.FillRect(280f, 262f, 720f, 238f, renderer.Theme.Panel);
            renderer.DrawWrapped(renderer.UiFont, Text.Get("champ.giveUp.ask"), 640f, 282f, 660f, renderer.Theme.Accent, 0.8f);
            _giveUpMenu.Draw(renderer);
        }
    }

    /// <summary>The next match of the championship, wired to what comes after it.</summary>
    private static MatchScene CreateMatch(GameServices services, IChampionshipHost host)
    {
        var run = host.Run;
        var fixture = run.MyFixture()!;
        var mine = TeamCatalog.Find(run.MyTeam)!;
        var rival = TeamCatalog.Find(fixture.Home == run.MyTeam ? fixture.Away : fixture.Home)!;
        var isHome = fixture.Home == run.MyTeam;
        var rules = host.Match.ToRules() with { Chaos = services.Settings.QuickMatch.Chaos, NeedsWinner = run.NeedsWinner(), Pitch = Pitch.Of(HomeGrounds.Of(fixture.Home)) };

        IScene AfterMatch(MatchFinished result)
        {
            if (rules.NeedsWinner && result.Left == result.Right)
            {
                return new ShootoutScene(services, mine, rival, isHome, host.Difficulty, shootout =>
                    Record(result, (shootout.GoalsOf(Side.Left), shootout.GoalsOf(Side.Right))));
            }

            return Record(result, null);
        }

        IScene Record(MatchFinished result, (int Mine, int Rival)? penalties)
        {
            // Saved before anything is shown: closing the window does not give another chance.
            var notes = host.Record(new PlayerScore(result.Left, result.Right, result.IsGolden, penalties?.Mine ?? 0, penalties?.Rival ?? 0));
            return new ResultScene(services, result, mine, rival, rules.Pitch.Id, () => TrophyScene.AfterMatch(services, host), penalties, notes, run.IsOver() && run.Champion() == run.MyTeam);
        }

        return new MatchScene(services, new MatchSetup(rules, mine, rival, isHome, host.MateLevel, host.RivalLevel, AfterMatch));
    }

    /// <summary>Views that have something to show.</summary>
    private ChampionshipView[] Views()
    {
        var views = new List<ChampionshipView>();
        if (_run.Groups.Count > 0)
        {
            views.Add(ChampionshipView.Table);
        }

        if (_run.Rounds.Any(round => round.Stage != Stage.Group))
        {
            views.Add(ChampionshipView.Bracket);
        }

        if (_run.Groups.Count > 0 && _run.CurrentRound > 0)
        {
            views.Add(ChampionshipView.Results);
        }

        return views.ToArray();
    }

    /// <summary>Round, rival and who plays at home.</summary>
    private void DrawNext(Renderer renderer)
    {
        var theme = renderer.Theme;
        var center = Left + LeftWidth / 2f;
        var round = _run.Rounds[_run.CurrentRound];
        var fixture = _run.MyFixture()!;
        var groupRounds = _run.Rounds.Count(other => other.Stage == Stage.Group);
        var title = round.Stage == Stage.Group ? Text.Format("champ.round", _run.CurrentRound + 1, groupRounds) : Text.Get($"champ.stage.{round.Stage}");
        renderer.DrawText(renderer.UiFont, title, new Vector2(center, _top + 14f), theme.Accent, TextAlign.Center, 0.9f);

        var home = TeamCatalog.Find(fixture.Home)!;
        var away = TeamCatalog.Find(fixture.Away)!;
        var (homeKit, awayKit) = Kit.Choose(home, away);
        TeamCard.DrawShirt(renderer, new Vector2(center - 100f, _top + 92f), homeKit);
        TeamCard.DrawShirt(renderer, new Vector2(center + 100f, _top + 92f), awayKit);
        var strengths = Services.Settings.TeamStrength ? $"{home.Strength} x {away.Strength}" : "x";
        renderer.DrawTextCentered(renderer.UiFont, strengths, new Vector2(center, _top + 96f), theme.TextDim, 0.8f);
        DrawCenteredName(renderer, home, center, _top + 146f);
        renderer.DrawText(renderer.UiFont, "x", new Vector2(center, _top + 172f), theme.TextDim, TextAlign.Center, 0.6f);
        DrawCenteredName(renderer, away, center, _top + 192f);
        var place = $"{Text.Get(fixture.Home == _run.MyTeam ? "champ.atHome" : "champ.away")}  ·  {Text.Get($"pitch.{HomeGrounds.Of(home.Tag)}")}";
        renderer.DrawText(renderer.UiFont, place, new Vector2(center, _top + 226f), theme.TextDim, TextAlign.Center, MathF.Min(0.6f, LeftWidth / renderer.MeasureWidth(renderer.UiFont, place)));

        var rival = fixture.Home == _run.MyTeam ? away : home;
        renderer.DrawWrapped(renderer.UiFont, Text.Get($"team.{rival.Tag}.about"), center, _top + 258f, LeftWidth, theme.Text, 0.52f);
    }

    /// <summary>Full name, shrunk if needed; the player's team in the accent color.</summary>
    private void DrawCenteredName(Renderer renderer, Team team, float center, float y)
    {
        var scale = MathF.Min(0.72f, LeftWidth / renderer.MeasureWidth(renderer.UiFont, team.Name));
        renderer.DrawText(renderer.UiFont, team.Name, new Vector2(center, y), ColorOf(renderer, team.Tag), TextAlign.Center, scale);
    }

    /// <summary>Champion, or what is left of a dream.</summary>
    private void DrawEnding(Renderer renderer)
    {
        var theme = renderer.Theme;
        var center = Left + LeftWidth / 2f;
        var champion = TeamCatalog.Find(_run.Champion())!;
        var mine = TeamCatalog.Find(_run.MyTeam)!;
        renderer.DrawText(renderer.UiFont, Text.Get(IsMine ? "champ.youWon" : "champ.champion"), new Vector2(center, _top + 16f), theme.Accent, TextAlign.Center, IsMine ? 1.3f : 0.9f);
        TeamCard.DrawShirt(renderer, new Vector2(center, _top + 104f), champion.FirstKit);
        DrawCenteredName(renderer, champion, center, _top + 160f);
        if (!IsMine)
        {
            var place = _run.Groups.Count == 1
                ? Text.Format("champ.place", _run.TableOf(0).Select(row => row.Tag).ToList().IndexOf(_run.MyTeam) + 1)
                : Text.Format("champ.fellAt", Text.Get($"champ.stage.{_run.MyLastStage()}"));
            renderer.DrawText(renderer.UiFont, $"{mine.Initials}  ·  {place}", new Vector2(center, _top + 198f), theme.TextDim, TextAlign.Center, 0.62f);
        }

        renderer.DrawWrapped(renderer.UiFont, Text.Format($"champ.{(IsMine ? "won" : "lost")}.{_line}", mine.Name, champion.Name), center, _top + 244f, LeftWidth, theme.Text, 0.62f);
    }

    /// <summary>One group with every team and every column.</summary>
    private void DrawLeague(Renderer renderer)
    {
        const float row = 25.5f;
        const float scale = 0.58f;
        var columns = new (string Key, float X)[] { ("points", 520f), ("played", 562f), ("won", 604f), ("drawn", 646f), ("lost", 688f), ("goals", 754f) };
        var y = _top + 12f;
        foreach (var (key, x) in columns)
        {
            renderer.DrawText(renderer.UiFont, Text.Get($"champ.table.{key}"), new Vector2(Right + x, y), renderer.Theme.TextDim, TextAlign.Right, scale);
        }

        var place = 0;
        foreach (var line in _run.TableOf(0))
        {
            place++;
            y += row;
            var color = ColorOf(renderer, line.Tag);
            HighlightMine(renderer, line.Tag, Right - 8f, y - 2f, RightWidth + 16f, row - 1f);
            renderer.DrawText(renderer.UiFont, $"{place}", new Vector2(Right + 26f, y), renderer.Theme.TextDim, TextAlign.Right, scale);
            DrawKitDot(renderer, line.Tag, new Vector2(Right + 44f, y + 11f));
            renderer.DrawText(renderer.UiFont, TeamCatalog.Find(line.Tag)!.Name, new Vector2(Right + 58f, y), color, TextAlign.Left, scale);
            var values = new[] { line.Points, line.Played, line.Won, line.Drawn, line.Lost, line.Difference };
            for (var i = 0; i < values.Length; i++)
            {
                var text = i == values.Length - 1 && values[i] > 0 ? $"+{values[i]}" : $"{values[i]}";
                renderer.DrawText(renderer.UiFont, text, new Vector2(Right + columns[i].X, y), color, TextAlign.Right, scale);
            }
        }
    }

    /// <summary>Eight small tables.</summary>
    private void DrawGroups(Renderer renderer)
    {
        const float scale = 0.56f;
        for (var group = 0; group < _run.Groups.Count; group++)
        {
            var x = Right + group % 2 * 392f;
            var y = _top + 10f + group / 2 * 138f;
            renderer.DrawText(renderer.UiFont, Text.Format("champ.group", (char)('A' + group)), new Vector2(x, y), renderer.Theme.Accent, TextAlign.Left, scale);
            renderer.DrawText(renderer.UiFont, Text.Get("champ.table.points"), new Vector2(x + 310f, y), renderer.Theme.TextDim, TextAlign.Right, scale);
            renderer.DrawText(renderer.UiFont, Text.Get("champ.table.goals"), new Vector2(x + 366f, y), renderer.Theme.TextDim, TextAlign.Right, scale);
            foreach (var line in _run.TableOf(group))
            {
                y += 25f;
                HighlightMine(renderer, line.Tag, x - 6f, y - 1f, 380f, 24f);
                DrawKitDot(renderer, line.Tag, new Vector2(x + 8f, y + 11f));
                var name = TeamCatalog.Find(line.Tag)!.Name;
                var fit = MathF.Min(scale, 250f / renderer.MeasureWidth(renderer.UiFont, name));
                renderer.DrawText(renderer.UiFont, name, new Vector2(x + 22f, y + (scale - fit) * 16f), ColorOf(renderer, line.Tag), TextAlign.Left, fit);
                renderer.DrawText(renderer.UiFont, $"{line.Points}", new Vector2(x + 310f, y), ColorOf(renderer, line.Tag), TextAlign.Right, scale);
                renderer.DrawText(renderer.UiFont, line.Difference > 0 ? $"+{line.Difference}" : $"{line.Difference}", new Vector2(x + 366f, y), renderer.Theme.TextDim, TextAlign.Right, scale);
            }
        }
    }

    /// <summary>One column per knockout round, each match at the middle of the two that feed it.</summary>
    private void DrawBracket(Renderer renderer)
    {
        var rounds = _run.Rounds.Where(round => round.Stage != Stage.Group).ToArray();
        var columns = (int)Math.Log2(rounds[0].Fixtures.Count) + 1;
        var width = RightWidth / columns;
        var scale = columns >= 5 ? 0.5f : 0.6f;
        for (var column = 0; column < columns; column++)
        {
            var count = rounds[0].Fixtures.Count >> column;
            var x = Right + column * width;
            var stage = Stage.Final - (columns - 1 - column);
            renderer.DrawText(renderer.UiFont, Text.Get($"champ.short.{stage}"), new Vector2(x + width / 2f, _top + 10f), renderer.Theme.Accent, TextAlign.Center, 0.56f);
            for (var i = 0; i < count; i++)
            {
                var slot = 520f / count;
                var y = _top + 40f + slot * (i + 0.5f);
                var fixture = column < rounds.Length ? rounds[column].Fixtures[i] : null;
                DrawBracketMatch(renderer, fixture, x + 6f, y, width - 12f, scale);
            }
        }

        renderer.DrawText(renderer.UiFont, Text.Get("champ.legend"), new Vector2(Right + RightWidth - 6f, _top + 540f), renderer.Theme.TextDim, TextAlign.Right, 0.5f);
    }

    /// <summary>Two tags and a score, or an empty box.</summary>
    private void DrawBracketMatch(Renderer renderer, Fixture? fixture, float x, float y, float width, float scale)
    {
        var theme = renderer.Theme;
        var isMine = fixture?.Has(_run.MyTeam) ?? false;
        renderer.FillRect(x, y - 13f, width, 26f, isMine ? theme.Accent * 0.2f : theme.Background * 0.55f);
        if (fixture is null)
        {
            return;
        }

        var winner = fixture.Winner();
        Color Paint(string tag) => winner is not null && winner != tag ? theme.TextDim * 0.75f : ColorOf(renderer, tag);
        var top = y - 16f * scale;
        renderer.DrawText(renderer.UiFont, TeamCatalog.Find(fixture.Home)!.Initials, new Vector2(x + 8f, top), Paint(fixture.Home), TextAlign.Left, scale);
        renderer.DrawText(renderer.UiFont, TeamCatalog.Find(fixture.Away)!.Initials, new Vector2(x + width - 8f, top), Paint(fixture.Away), TextAlign.Right, scale);
        renderer.DrawText(renderer.UiFont, ShortScore(fixture), new Vector2(x + width / 2f, top), theme.Text, TextAlign.Center, scale);
    }

    /// <summary>"2-1"; after a shootout only the penalties fit, with a letter p, and a golden goal gets an asterisk.</summary>
    private static string ShortScore(Fixture fixture) => !fixture.IsPlayed ? "x"
        : fixture.HomePenalties != fixture.AwayPenalties ? $"{fixture.HomePenalties}-{fixture.AwayPenalties}p"
        : $"{fixture.HomeGoals}-{fixture.AwayGoals}{(fixture.IsGolden ? "*" : string.Empty)}";

    /// <summary>Matches of the last round of the groups.</summary>
    private void DrawResults(Renderer renderer)
    {
        var last = _run.Rounds.Take(_run.CurrentRound).Last(round => round.Stage == Stage.Group);
        var number = _run.Rounds.IndexOf(last) + 1;
        renderer.DrawText(renderer.UiFont, Text.Format("champ.round", number, _run.Rounds.Count(round => round.Stage == Stage.Group)), new Vector2(Right + RightWidth / 2f, _top + 10f), renderer.Theme.Accent, TextAlign.Center, 0.7f);
        var step = MathF.Min(46f, 510f / last.Fixtures.Count);
        for (var i = 0; i < last.Fixtures.Count; i++)
        {
            var fixture = last.Fixtures[i];
            var y = _top + 46f + i * step;
            var middle = Right + RightWidth / 2f;
            if (fixture.Has(_run.MyTeam))
            {
                renderer.FillRect(Right - 8f, y - 3f, RightWidth + 16f, 28f, renderer.Theme.Accent * 0.2f);
            }

            DrawResultName(renderer, fixture.Home, middle - 60f, y, TextAlign.Right);
            renderer.DrawText(renderer.UiFont, ShortScore(fixture), new Vector2(middle, y), renderer.Theme.Text, TextAlign.Center, 0.62f);
            DrawResultName(renderer, fixture.Away, middle + 60f, y, TextAlign.Left);
        }
    }

    /// <summary>A name that never leaves its half of the line.</summary>
    private void DrawResultName(Renderer renderer, string tag, float x, float y, TextAlign align)
    {
        var name = TeamCatalog.Find(tag)!.Name;
        var scale = MathF.Min(0.58f, 315f / renderer.MeasureWidth(renderer.UiFont, name));
        renderer.DrawText(renderer.UiFont, name, new Vector2(x, y), ColorOf(renderer, tag), align, scale);
    }

    /// <summary>A bar behind the player's team.</summary>
    private void HighlightMine(Renderer renderer, string tag, float x, float y, float width, float height)
    {
        if (tag == _run.MyTeam)
        {
            renderer.FillRect(x, y, width, height, renderer.Theme.Accent * 0.2f);
        }
    }

    /// <summary>A dot with the color of the first kit.</summary>
    private static void DrawKitDot(Renderer renderer, string tag, Vector2 center)
    {
        renderer.FillCircle(center, 7f, new Color(120, 126, 140));
        renderer.FillCircle(center, 5.5f, KitPaint.Of(TeamCatalog.Find(tag)!.FirstKit));
    }

    /// <summary>Accent for the player's team, normal text for the others.</summary>
    private Color ColorOf(Renderer renderer, string tag) => tag == _run.MyTeam ? renderer.Theme.Accent : renderer.Theme.Text;

    /// <summary>The chaos can change at any moment, championship or not.</summary>
    private void SetChaos(ChaosLevel level)
    {
        Services.Settings.QuickMatch.Chaos = level;
        Services.SaveSettings();
    }

    /// <summary>Leaves the championship for good and goes to whatever comes after it.</summary>
    private void Close() => Services.Scenes.Switch(_host.Close());

    /// <summary>Returns to the main menu; the championship waits.</summary>
    private void GoToMenu() => Services.Scenes.Switch(new MainMenuScene(Services));
}
