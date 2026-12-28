using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>Choice of the team that every setup screen starts with, and of its usual rival.</summary>
public sealed class FavoritesScene : Scene
{
    /// <summary>First option of the countries: no favorite at all.</summary>
    private const string None = "";

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly MenuItem _rivalCountryItem;
    private readonly MenuItem _rivalItem;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public FavoritesScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var settings = services.Settings;
        _rivalCountryItem = Country("quick.rivalCountry", () => settings.FavoriteRival, tag => settings.FavoriteRival = tag);
        _rivalItem = Favorite("favorites.rival", () => settings.FavoriteRival, tag => settings.FavoriteRival = tag);
        _menu = new Menu { Top = 150f, Width = 980f, RowHeight = 54f, TextScale = 0.9f, OnBack = GoBack }
            .Add(Country("quick.myCountry", () => settings.FavoriteTeam, tag => settings.FavoriteTeam = tag))
            .Add(Favorite("favorites.team", () => settings.FavoriteTeam, tag => settings.FavoriteTeam = tag))
            .Add(_rivalCountryItem)
            .Add(_rivalItem)
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <summary>The team shown on the card: the one of the selected row.</summary>
    private Team? Shown => TeamCatalog.Find(
        (_menu.Selected == _rivalItem || _menu.Selected == _rivalCountryItem ? Services.Settings.FavoriteRival : Services.Settings.FavoriteTeam) ?? None);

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
        ScreenDrawing.DrawTitle(renderer, Text.Get("options.favorites"), 40f);
        _menu.Draw(renderer);
        renderer.FillRect(110f, 494f, 1060f, 150f, renderer.Theme.Panel * 0.94f);
        if (Shown is { } team)
        {
            TeamCard.Draw(renderer, Text, team, Services.Settings.TeamStrength);
        }
        else
        {
            renderer.DrawWrapped(renderer.UiFont, Text.Get("favorites.help"), 640f, 532f, 980f, renderer.Theme.Text, 0.68f);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>The country, or nobody. Another country starts with its first team.</summary>
    private ChoiceItem<string> Country(string label, Func<string?> get, Action<string?> set) => new(
        () => Text.Get(label),
        TeamCatalog.Countries.Prepend(None).ToArray(),
        () => TeamCatalog.Find(get() ?? None)?.Country ?? None,
        country => Change(() => set(country == None ? null : TeamCatalog.Of(country).First().Tag)),
        country => Text.Get(country == None ? "favorites.none" : $"country.{country}"));

    /// <summary>The team. Without a favorite, the first arrow already chooses one.</summary>
    private TeamItem Favorite(string label, Func<string?> get, Action<string?> set) =>
        new(() => Text.Get(label), () => get() ?? "-", _ => true, tag => Change(() => set(tag)));

    /// <summary>Applies a change and saves.</summary>
    private void Change(Action apply)
    {
        apply();
        Services.SaveSettings();
    }

    /// <summary>Returns to the options.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);
}
