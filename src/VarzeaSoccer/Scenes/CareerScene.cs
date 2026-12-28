using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Career;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>The career: reputation at the top, stages on the left, details on the right.</summary>
public sealed class CareerScene : Scene
{
    private const float Left = 40f;
    private const float LeftWidth = 690f;
    private const float Right = 780f;
    private const float RightWidth = 460f;
    private const float Top = 176f;

    private readonly CareerProgress _career;
    private readonly IReadOnlyList<CareerStage> _stages;
    private readonly Team _team;
    private readonly Menu _menu;
    private readonly Menu _resetMenu;
    private bool _isResetting;

    /// <summary>Creates the screen of the career in progress.</summary>
    /// <param name="services">Shared game services.</param>
    public CareerScene(GameServices services)
        : base(services)
    {
        _career = services.Career.Progress;
        _team = TeamCatalog.Find(_career.Team) ?? throw new InvalidOperationException("There is no career.");
        _stages = _career.Stages();

        // Finished, but the player left through the menu before closing it.
        if (_career.Run?.IsOver() ?? false)
        {
            _career.Run = null;
            services.SaveCareer();
        }

        _menu = new Menu { CenterX = Left + LeftWidth / 2f, Top = Top + 12f, Width = LeftWidth, RowHeight = 44f, TextScale = 0.74f, OnBack = GoToMenu, HasButtonBar = true };
        foreach (var stage in _stages)
        {
            _menu.Add(new ButtonItem(() => Championship.Of(stage.Id).Name, () => Play(stage), () => StatusOf(stage), () => CanPlay(stage)));
        }

        CareerTeamScene.AddMatchRows(_menu, services);
        _menu.Add(new ButtonItem(() => Text.Get("career.reset"), AskReset));
        _menu.Add(new ButtonItem(() => Text.Get("result.menu"), GoToMenu));

        var current = _stages.TakeWhile(stage => _career.Run is { } run ? stage.Id != run.Id : _career.IsOpen(stage)).Count();
        _menu.Select(_career.Run is null ? current - 1 : current);

        _resetMenu = new Menu { Top = 360f, Width = 520f, OnBack = () => _isResetting = false }
            .Add(new ButtonItem(() => Text.Get("career.reset.no"), () => _isResetting = false))
            .Add(new ButtonItem(() => Text.Get("career.reset.yes"), Reset));
    }

    /// <summary>The career in progress, or the choice of a team.</summary>
    /// <param name="services">Shared game services.</param>
    public static IScene Open(GameServices services) =>
        services.Career.Progress.Team is null ? new CareerTeamScene(services) : new CareerScene(services);

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        (_isResetting ? _resetMenu : _menu).Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        DrawHeader(renderer);
        renderer.FillRect(Left - 14f, Top, LeftWidth + 28f, 464f, renderer.Theme.Panel * 0.9f);
        renderer.FillRect(Right - 14f, Top, RightWidth + 28f, 464f, renderer.Theme.Panel * 0.9f);
        _menu.Draw(renderer);
        DrawDetails(renderer, _stages[Math.Min(_menu.SelectedIndex, _stages.Count - 1)]);
        if (!Input.UsingTouch)
        {
            // With fingers, the buttons are there.
            ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
        }

        if (_isResetting)
        {
            ScreenDrawing.Dim(renderer, 0.7f);
            renderer.FillRect(280f, 262f, 720f, 238f, renderer.Theme.Panel);
            renderer.DrawWrapped(renderer.UiFont, Text.Get("career.reset.ask"), 640f, 282f, 660f, renderer.Theme.Accent, 0.8f);
            _resetMenu.Draw(renderer);
        }
    }

    /// <summary>Team, rank, and how far the next one is.</summary>
    private void DrawHeader(Renderer renderer)
    {
        var theme = renderer.Theme;
        renderer.FillRect(Left - 14f, 24f, Right + RightWidth + 28f - Left, 138f, theme.Panel * 0.9f);
        TeamCard.DrawShirt(renderer, new Vector2(Left + 46f, 86f), _team.FirstKit);
        renderer.DrawText(renderer.UiFont, _team.Name, new Vector2(Left + 100f, 38f), theme.Text, TextAlign.Left, 1.05f);

        var rank = _career.Rank();
        var next = Reputation.NextRankAt(rank);
        renderer.DrawText(renderer.UiFont, Text.Get($"rank.{rank}"), new Vector2(Left + 100f, 82f), theme.Accent, TextAlign.Left, 0.8f);
        renderer.DrawText(renderer.UiFont, Text.Format("career.reputation", _career.Reputation), new Vector2(Right + RightWidth - 6f, 82f), theme.Text, TextAlign.Right, 0.7f);

        const float width = 1086f;
        var from = Reputation.PointsOf(rank);
        var progress = next is { } goal ? (_career.Reputation - from) / (float)(goal - from) : 1f;
        renderer.FillRect(Left + 100f, 116f, width, 12f, theme.Background);
        renderer.FillRect(Left + 100f, 116f, width * progress, 12f, theme.Accent);
        if (next is { } points)
        {
            renderer.DrawText(renderer.UiFont, Text.Format("career.nextRank", Text.Get($"rank.{rank + 1}"), points), new Vector2(Right + RightWidth - 6f, 134f), theme.TextDim, TextAlign.Right, 0.55f);
        }
    }

    /// <summary>What the stage is, and what is missing to enter it.</summary>
    private void DrawDetails(Renderer renderer, CareerStage stage)
    {
        var theme = renderer.Theme;
        var center = Right + RightWidth / 2f;
        var number = _stages.TakeWhile(other => other != stage).Count() + 1;
        renderer.DrawText(renderer.UiFont, Text.Format("career.stage", number, _stages.Count), new Vector2(center, Top + 18f), theme.TextDim, TextAlign.Center, 0.62f);
        var y = Top + 46f;
        y += renderer.DrawWrapped(renderer.UiFont, Championship.Of(stage.Id).Name, center, y, RightWidth, theme.Accent, 0.9f);
        y += 14f;
        y += renderer.DrawWrapped(renderer.UiFont, Text.Get($"champ.{stage.Id}.about"), center, y, RightWidth, theme.Text, 0.62f);
        renderer.DrawText(renderer.UiFont, Text.Get("career.level"), new Vector2(center, y + 24f), theme.TextDim, TextAlign.Center, 0.58f);
        for (var i = 0; i < _stages.Count; i++)
        {
            renderer.FillCircle(new Vector2(center + (i - (_stages.Count - 1) / 2f) * 28f, y + 62f), 9f, i < number ? theme.Accent : theme.Background);
        }

        renderer.DrawText(renderer.UiFont, Text.Format("career.multiplier", stage.Multiplier), new Vector2(center, y + 86f), theme.TextDim, TextAlign.Center, 0.58f);
        var titles = _career.Titles.Count(id => id == stage.Id);
        if (titles > 0)
        {
            renderer.DrawText(renderer.UiFont, Text.Format("career.titles", titles), new Vector2(center, y + 116f), theme.Accent, TextAlign.Center, 0.62f);
        }

        if (WhyNot(stage) is { } reason)
        {
            renderer.DrawWrapped(renderer.UiFont, reason, center, Top + 392f, RightWidth, theme.Accent, 0.6f);
        }
    }

    /// <summary>True if the row does something.</summary>
    private bool CanPlay(CareerStage stage) => WhyNot(stage) is null;

    /// <summary>Why a stage cannot be played now, or null.</summary>
    private string? WhyNot(CareerStage stage) =>
        _career.Run is { } run && run.Id != stage.Id ? Text.Format("career.busy", Championship.Of(run.Id).Name)
        : _career.Reputation < stage.RequiredReputation ? Text.Format("career.needsReputation", stage.RequiredReputation)
        : _career.LacksInvitation(stage) ? Text.Format("career.needsInvitation", Championship.Of(_career.StageBefore(stage).Id).Name)
        : null;

    /// <summary>A word for the right side of the row.</summary>
    private string StatusOf(CareerStage stage) => Text.Get(
        _career.Run?.Id == stage.Id ? "career.status.playing"
        : _career.Titles.Contains(stage.Id) ? "career.status.champion"
        : _career.IsOpen(stage) ? "career.status.open"
        : "career.status.locked");

    /// <summary>Goes to a stage.</summary>
    private void Play(CareerStage stage) => Services.Scenes.Switch(OpenStage(Services, stage));

    /// <summary>Continues the championship of a stage, or draws it, with its chapter the first time.</summary>
    private static IScene OpenStage(GameServices services, CareerStage stage)
    {
        var career = services.Career.Progress;
        if (career.Run is null)
        {
            career.Enter(stage, new Random(GameServices.NewSeed()));
        }

        IScene next = new ChampionshipScene(services, new CareerChampionship(services, stage));
        if (!career.SeenChapters.Contains(stage.Id))
        {
            career.SeenChapters.Add(stage.Id);
            var team = TeamCatalog.Find(career.Team)!;
            next = new ChapterScene(services, $"{team.Country}.{stage.Id}", career.Stages().TakeWhile(other => other != stage).Count() + 1, team.Name, next);
        }

        services.SaveCareer();
        return next;
    }

    /// <summary>Asks before erasing everything.</summary>
    private void AskReset()
    {
        _resetMenu.Select(0);
        _isResetting = true;
    }

    /// <summary>Back to the choice of a team.</summary>
    private void Reset()
    {
        Services.Career.Progress = new CareerProgress();
        Services.SaveCareer();
        Services.Scenes.Switch(new CareerTeamScene(Services));
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoToMenu() => Services.Scenes.Switch(new MainMenuScene(Services));

    /// <summary>A championship that is worth reputation.</summary>
    private sealed class CareerChampionship(GameServices services, CareerStage stage) : IChampionshipHost
    {
        private CareerProgress Career => services.Career.Progress;

        private Localizer Text => services.Localizer;

        public ChampionshipRun Run { get; } = services.Career.Progress.Run!;

        public QuickMatchSettings Match => services.Career.Match;

        // The teammates improve too, but never play worse than a Sunday regular.
        public float MateLevel => MathF.Max(CpuProfile.MateLevel, stage.RivalLevel);

        public float RivalLevel => stage.RivalLevel;

        public Difficulty Difficulty => (Difficulty)(int)MathF.Round(stage.RivalLevel);

        public string CloseKey => "career.return";

        public string[] Record(PlayerScore score)
        {
            var report = Career.Record(score, new Random(GameServices.NewSeed()));
            services.SaveCareer();

            var gain = report.Gain;
            var parts = new List<string> { Text.Format($"career.gain.{(score.Difference > 0 ? "won" : score.Difference < 0 ? "lost" : "draw")}", gain.Result) };
            if (gain.CleanSheet > 0)
            {
                parts.Add(Text.Format("career.gain.cleanSheet", gain.CleanSheet));
            }

            if (gain.Title > 0)
            {
                parts.Add(Text.Format("career.gain.title", gain.Title));
            }

            var sum = string.Join("  ·  ", parts) + (gain.Multiplier > 1 ? $"  (x{gain.Multiplier})" : string.Empty) + "  =  " + Text.Format("career.gain.total", gain.Total);
            var news = new List<string>();
            if (report.NewRank is { } rank)
            {
                news.Add(Text.Format("career.newRank", Text.Get($"rank.{rank}")));
            }

            if (report.Opened is { } opened)
            {
                news.Add(Text.Format("career.opened", Championship.Of(opened).Name));
            }

            return news.Count == 0 ? new[] { sum } : new[] { sum, string.Join("  ·  ", news) };
        }

        public Celebration Celebrate()
        {
            var team = TeamCatalog.Find(Career.Team)!;
            var after = Career.Stages().SkipWhile(other => other != stage).Skip(1).FirstOrDefault();

            // The world title has its own page in the story, and it comes right after this one.
            if (after is null)
            {
                return Celebration.Simple;
            }

            // The story moves on once: the second title of the same cup is only a title.
            var isFirst = Career.Titles.Count(title => title == stage.Id) == 1;
            var story = isFirst ? Text.Format($"epilogue.{team.Country}.{stage.Id}", team.Name) : null;
            var name = Championship.Of(after.Id).Name;
            if (!Career.IsOpen(after))
            {
                return new Celebration(story, $"{name}: {Text.Format("career.needsReputation", after.RequiredReputation)}", null, null);
            }

            return new Celebration(story, null, Text.Format("trophy.next", name), () =>
            {
                Career.Run = null;
                return OpenStage(services, after);
            });
        }

        public IScene Close()
        {
            Career.Run = null;
            var team = TeamCatalog.Find(Career.Team)!;
            var deservesEnding = Career.DeservesEnding();
            Career.HasSeenEnding |= deservesEnding;
            services.SaveCareer();
            var next = new CareerScene(services);
            return deservesEnding ? new ChapterScene(services, $"{team.Country}.End", 0, team.Name, next) : next;
        }
    }
}
