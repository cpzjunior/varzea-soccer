using System;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>Choice of a championship, a team that may enter it, and how to play.</summary>
public sealed class ChampionshipSelectScene : Scene
{
    private static readonly int[] TeamSizes = Enumerable.Range(MatchRules.MinPlayers, MatchRules.MaxPlayers - MatchRules.MinPlayers + 1).ToArray();

    private readonly Menu _menu;
    private readonly MenuItem _championshipItem;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public ChampionshipSelectScene(GameServices services)
        : base(services)
    {
        var save = services.Championship;
        if (TeamCatalog.Find(services.Settings.FavoriteTeam ?? string.Empty) is { } favorite && Accepts(favorite))
        {
            save.Team = favorite.Tag;
        }

        bool Accepts(Team team) => Championship.Of(save.Championship).Accepts(team);

        _championshipItem = new ChoiceItem<ChampionshipId>(
            () => Text.Get("champ.championship"),
            Championship.All.Where(championship => !championship.IsCareerOnly).Select(championship => championship.Id).ToArray(),
            () => save.Championship,
            id => Change(() =>
            {
                save.Championship = id;
                if (TeamCatalog.Find(save.Team) is not { } team || !Accepts(team))
                {
                    save.Team = services.Settings.FavoriteTeam ?? save.Team;
                }

                save.FixTeam();
            }),
            id => Championship.Of(id).Name);

        _menu = new Menu { Top = 100f, Width = 980f, RowHeight = 42f, TextScale = 0.8f, OnBack = GoBack, ConfirmGoesToStart = true }
            .Add(new ButtonItem(() => Text.Get("champ.start"), Start))
            .Add(_championshipItem)
            .Add(new CountryItem(() => Text.Get("quick.myCountry"), code => Text.Get($"country.{code}"), () => save.Team, Accepts, tag => Change(() => save.Team = tag)))
            .Add(new TeamItem(() => Text.Get("quick.myTeam"), () => save.Team, Accepts, tag => Change(() => save.Team = tag)))
            .Add(new ChoiceItem<int>(() => Text.Get("quick.players"), TeamSizes, () => save.Match.PlayersPerSide, v => Change(() => save.Match.PlayersPerSide = v), v => $"{v} x {v}"))
            .Add(new ChoiceItem<int>(() => Text.Get("quick.half"), QuickMatchSettings.HalfOptions, () => save.Match.HalfSeconds, v => Change(() => save.Match.HalfSeconds = v), v => $"{v} s"))
            .Add(new ChoiceItem<Difficulty>(() => Text.Get("quick.difficulty"), Enum.GetValues<Difficulty>(), () => save.Match.Difficulty, v => Change(() => save.Match.Difficulty = v), v => Text.Get($"difficulty.{v}")))
            .Add(new ButtonItem(() => Text.Get("quick.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("champ.title"), 22f);
        _menu.Draw(renderer);

        renderer.FillRect(110f, 494f, 1060f, 150f, renderer.Theme.Panel * 0.94f);
        var save = Services.Championship;
        if (_menu.Selected == _championshipItem || _menu.SelectedIndex == 0)
        {
            renderer.DrawWrapped(renderer.UiFont, Text.Get($"champ.{save.Championship}.about"), 640f, 516f, 980f, renderer.Theme.Text, 0.68f);
        }
        else
        {
            TeamCard.Draw(renderer, Text, TeamCatalog.Find(save.Team)!, Services.Settings.TeamStrength);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Draws the teams and shows the first round.</summary>
    private void Start()
    {
        var save = Services.Championship;
        save.Run = ChampionshipRun.Start(Championship.Of(save.Championship), TeamCatalog.Find(save.Team)!, new Random(GameServices.NewSeed()));
        Services.SaveChampionship();
        Services.Scenes.Switch(new ChampionshipScene(Services, new LooseChampionship(Services)));
    }

    /// <summary>Applies a change and saves.</summary>
    private void Change(Action apply)
    {
        apply();
        Services.SaveChampionship();
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}
