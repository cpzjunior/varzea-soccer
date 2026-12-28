using System;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Career;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>Choice of the team that will leave the barbecue to conquer the world.</summary>
public sealed class CareerTeamScene : Scene
{
    private static readonly int[] TeamSizes = Enumerable.Range(MatchRules.MinPlayers, MatchRules.MaxPlayers - MatchRules.MinPlayers + 1).ToArray();

    private readonly Menu _menu;
    private string _team = TeamCatalog.All.First(CareerPath.Accepts).Tag;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public CareerTeamScene(GameServices services)
        : base(services)
    {
        if (TeamCatalog.Find(services.Settings.FavoriteTeam ?? string.Empty) is { } favorite && CareerPath.Accepts(favorite))
        {
            _team = favorite.Tag;
        }

        _menu = new Menu { Top = 144f, Width = 980f, RowHeight = 48f, TextScale = 0.85f, OnBack = GoBack, ConfirmGoesToStart = true }
            .Add(new ButtonItem(() => Text.Get("career.begin"), Begin));
        if (CareerPath.Countries.Count > 1)
        {
            _menu.Add(new CountryItem(() => Text.Get("quick.myCountry"), code => Text.Get($"country.{code}"), () => _team, CareerPath.Accepts, tag => _team = tag));
        }

        _menu.Add(new TeamItem(() => Text.Get("quick.myTeam"), () => _team, CareerPath.Accepts, tag => _team = tag));
        AddMatchRows(_menu, services);
        _menu.Add(new ButtonItem(() => Text.Get("quick.back"), GoBack));
    }

    /// <summary>Rows for the players and the length of the matches, also used by the career screen.</summary>
    /// <param name="menu">Receives the rows.</param>
    /// <param name="services">Shared game services.</param>
    public static void AddMatchRows(Menu menu, GameServices services)
    {
        var match = services.Career.Match;
        menu.Add(new ChoiceItem<int>(() => services.Localizer.Get("quick.players"), TeamSizes, () => match.PlayersPerSide, v => Change(() => match.PlayersPerSide = v), v => $"{v} x {v}"));
        menu.Add(new ChoiceItem<int>(() => services.Localizer.Get("quick.half"), QuickMatchSettings.HalfOptions, () => match.HalfSeconds, v => Change(() => match.HalfSeconds = v), v => $"{v} s"));

        void Change(Action apply)
        {
            apply();
            services.SaveCareer();
        }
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
        ScreenDrawing.DrawTitle(renderer, Text.Get("career.title"), 40f);
        _menu.Draw(renderer);
        renderer.FillRect(110f, 494f, 1060f, 150f, renderer.Theme.Panel * 0.94f);
        TeamCard.Draw(renderer, Text, TeamCatalog.Find(_team)!, Services.Settings.TeamStrength);

        // In two lines when the buttons for fingers are on both sides.
        renderer.DrawWrapped(renderer.UiFont, Text.Get("career.countries"), 640f, Input.UsingTouch ? 444f : 456f, Input.UsingTouch ? 860f : 1240f, renderer.Theme.TextDim, 0.6f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Starts the career.</summary>
    private void Begin()
    {
        Services.Career.Progress.Begin(TeamCatalog.Find(_team)!);
        Services.SaveCareer();
        Services.Scenes.Switch(new CareerScene(Services));
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}
