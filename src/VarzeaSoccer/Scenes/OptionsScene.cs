using System;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// Global preferences: language, volumes, display and looks. Every change is
/// applied and saved immediately. Reachable from the main menu and from the pause menu
/// (it returns to whichever scene opened it).
/// </summary>
public sealed class OptionsScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly MenuItem _effectsItem;
    private readonly MenuItem _tauntsItem;
    private readonly MenuItem _strengthItem;

    /// <summary>Builds the options menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public OptionsScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var settings = services.Settings;

        _effectsItem = new ChoiceItem<bool>(
            () => Text.Get("options.visualEffects"),
            OnOff,
            () => settings.VisualEffects,
            Services.SetVisualEffects,
            OnOffText);

        _tauntsItem = new ChoiceItem<bool>(
            () => Text.Get("options.taunts"),
            OnOff,
            () => settings.Taunts,
            Services.SetTaunts,
            OnOffText);

        _strengthItem = new ChoiceItem<bool>(
            () => Text.Get("options.teamStrength"),
            OnOff,
            () => settings.TeamStrength,
            Services.SetTeamStrength,
            OnOffText);

        _menu = new Menu { Top = 116f, Width = 780f, RowHeight = 37.5f, TextScale = 0.86f, OnBack = GoBack }
            .Add(new ChoiceItem<Language>(
                () => Text.Get("options.language"),
                LanguageCatalog.All,
                () => Text.Current,
                language => Services.SetLanguage(language.Code),
                language => language.NativeName))
            .Add(new SliderItem(
                () => Text.Get("options.masterVolume"),
                () => settings.MasterVolume,
                value => Services.SetVolumes(value, settings.MusicVolume, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.musicVolume"),
                () => settings.MusicVolume,
                value => Services.SetVolumes(settings.MasterVolume, value, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.sfxVolume"),
                () => settings.SfxVolume,
                value => Services.SetVolumes(settings.MasterVolume, settings.MusicVolume, value)));

        if (services.Platform.HasWindow)
        {
            _menu.Add(new ChoiceItem<bool>(
                () => Text.Get("options.display"),
                OnOff,
                () => settings.Fullscreen,
                Services.SetFullscreen,
                fullscreen => Text.Get(fullscreen ? "display.fullscreen" : "display.windowed")));
        }

        _menu.Add(new ChoiceItem<ThemeId>(
                () => Text.Get("options.theme"),
                Enum.GetValues<ThemeId>(),
                () => settings.Theme,
                Services.SetTheme,
                theme => Text.Get($"theme.{theme}")))
            .Add(_effectsItem)
            .Add(_tauntsItem)
            .Add(_strengthItem);

        // Nobody changes shirts in the middle of a match.
        if (returnTo is MainMenuScene)
        {
            _menu.Add(new ButtonItem(() => Text.Get("options.favorites"), () => Services.Scenes.Switch(new FavoritesScene(Services, this))));
            _menu.Add(new ButtonItem(() => Text.Get("options.editTeams"), () => Services.Scenes.Switch(new TeamEditorScene(Services, this))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("options.varzea"), () => Services.Scenes.Switch(ChapterScene.AboutVarzea(Services, this))))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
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
        ScreenDrawing.DrawTitle(renderer, Text.Get("options.title"), 40f);
        _menu.Draw(renderer);

        ScreenDrawing.DrawFooter(renderer, ContextHelp(), 610f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Explains the highlighted row when it needs explaining; otherwise the controls.</summary>
    private string ContextHelp() =>
        _menu.Selected == _effectsItem ? Text.Get("options.visualEffects.help") : _menu.Selected == _tauntsItem ? Text.Get("options.taunts.help") : _menu.Selected == _strengthItem ? Text.Get("options.teamStrength.help") : Services.Hint("controls.line1");

    /// <summary>"On" or "Off" in the current language.</summary>
    private string OnOffText(bool value) => Text.Get(value ? "options.on" : "options.off");

    /// <summary>Returns to the scene that opened the options.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);
}
