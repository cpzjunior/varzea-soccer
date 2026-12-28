using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Input;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Platform;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// Everything a scene may use, created once in <see cref="VarzeaGame"/> (the composition root).
/// Scenes receive this object instead of reaching for globals, which keeps dependencies visible.
/// Methods that change settings also apply and save them, so scenes stay simple.
/// </summary>
public sealed class GameServices
{
    private readonly VarzeaGame _game;
    private readonly JsonFileStore<GameSettings> _settingsStore;
    private readonly JsonFileStore<ChampionshipSave> _championshipStore;
    private readonly JsonFileStore<CareerSave> _careerStore;
    private readonly JsonFileStore<TeamEdits> _teamEditsStore;

    /// <summary>Wires the services together.</summary>
    /// <param name="game">The MonoGame game (window, fullscreen, exit).</param>
    /// <param name="platform">What this system can do.</param>
    /// <param name="settings">Loaded settings.</param>
    /// <param name="settingsStore">Persists the settings.</param>
    /// <param name="championshipStore">Persists the championship in progress.</param>
    /// <param name="careerStore">Persists the career.</param>
    /// <param name="teamEditsStore">Persists the changes to the teams.</param>
    /// <param name="localizer">Translations.</param>
    /// <param name="audio">Sound effects.</param>
    /// <param name="music">Menu music.</param>
    /// <param name="renderer">Drawing.</param>
    /// <param name="input">Input snapshot.</param>
    /// <param name="scenes">Scene state machine.</param>
    public GameServices(
        VarzeaGame game,
        IGamePlatform platform,
        GameSettings settings,
        JsonFileStore<GameSettings> settingsStore,
        JsonFileStore<ChampionshipSave> championshipStore,
        JsonFileStore<CareerSave> careerStore,
        JsonFileStore<TeamEdits> teamEditsStore,
        Localizer localizer,
        AudioService audio,
        MusicService music,
        Renderer renderer,
        InputState input,
        SceneManager scenes)
    {
        _game = game;
        Platform = platform;
        _settingsStore = settingsStore;
        _championshipStore = championshipStore;
        Championship = championshipStore.Load();
        _careerStore = careerStore;
        Career = careerStore.Load();
        _teamEditsStore = teamEditsStore;
        TeamEdits = teamEditsStore.Load();
        Settings = settings;
        Localizer = localizer;
        Audio = audio;
        Music = music;
        Renderer = renderer;
        Input = input;
        Scenes = scenes;
        Backdrop = new Backdrop();
        UseTeamEdits();
    }

    /// <summary>What this system can do.</summary>
    public IGamePlatform Platform { get; }

    /// <summary>Player preferences.</summary>
    public GameSettings Settings { get; }

    /// <summary>The championship in progress and the choices of its menu.</summary>
    public ChampionshipSave Championship { get; }

    /// <summary>The career.</summary>
    public CareerSave Career { get; }

    /// <summary>What the player changed in the teams.</summary>
    public TeamEdits TeamEdits { get; }

    /// <summary>Translations.</summary>
    public Localizer Localizer { get; }

    /// <summary>Sound effects.</summary>
    public AudioService Audio { get; }

    /// <summary>Menu music.</summary>
    public MusicService Music { get; }

    /// <summary>Drawing.</summary>
    public Renderer Renderer { get; }

    /// <summary>Input snapshot.</summary>
    public InputState Input { get; }

    /// <summary>Scene state machine.</summary>
    public SceneManager Scenes { get; }

    /// <summary>Animated background shared by the menus, so it doesn't restart between screens.</summary>
    public Backdrop Backdrop { get; }

    /// <summary>
    /// A hint about which key to press, or its touch version ("tap...") while the player is
    /// using a finger.
    /// </summary>
    /// <param name="key">Translation key; the touch version is <c>key.touch</c>.</param>
    public string Hint(string key) => Localizer.Get(Input.UsingTouch ? key + ".touch" : key);

    /// <summary>A random seed for a new match.</summary>
    public static int NewSeed() => Random.Shared.Next();

    /// <summary>Changes the language and saves it.</summary>
    /// <param name="languageCode">Culture code.</param>
    public void SetLanguage(string languageCode)
    {
        Settings.Language = languageCode;
        Localizer.SetLanguage(languageCode);
        SaveSettings();
    }

    /// <summary>Changes the three volumes, applies and saves them.</summary>
    /// <param name="master">Overall volume.</param>
    /// <param name="music">Music volume.</param>
    /// <param name="sfx">Effects volume.</param>
    public void SetVolumes(int master, int music, int sfx)
    {
        Settings.MasterVolume = Math.Clamp(master, 0, GameSettings.MaxVolume);
        Settings.MusicVolume = Math.Clamp(music, 0, GameSettings.MaxVolume);
        Settings.SfxVolume = Math.Clamp(sfx, 0, GameSettings.MaxVolume);
        Audio.ApplySettings(Settings);
        Music.ApplySettings(Settings);
        SaveSettings();
    }

    /// <summary>Changes the theme, applies and saves it.</summary>
    /// <param name="theme">New theme.</param>
    public void SetTheme(ThemeId theme)
    {
        Settings.Theme = theme;
        Renderer.Theme = ThemeCatalog.Get(theme);
        SaveSettings();
    }

    /// <summary>Turns motion effects on or off and saves it.</summary>
    /// <param name="enabled">True to enable screen shake and dust.</param>
    public void SetVisualEffects(bool enabled)
    {
        Settings.VisualEffects = enabled;
        SaveSettings();
    }

    /// <summary>Switches between window and fullscreen and saves it.</summary>
    /// <param name="fullscreen">True for fullscreen.</param>
    public void SetFullscreen(bool fullscreen)
    {
        Settings.Fullscreen = fullscreen;
        _game.SetFullscreen(fullscreen);
        SaveSettings();
    }

    /// <summary>Saves the current settings (used after editing the quick match options).</summary>
    public void SaveSettings() => _settingsStore.Save(Settings);

    /// <summary>Saves the championship in progress.</summary>
    public void SaveChampionship() => _championshipStore.Save(Championship);

    /// <summary>Saves the career.</summary>
    public void SaveCareer() => _careerStore.Save(Career);

    /// <summary>Uses the changes to the teams from now on, and saves them.</summary>
    public void ApplyTeamEdits()
    {
        UseTeamEdits();
        _teamEditsStore.Save(TeamEdits);
    }

    /// <summary>Turns the banners of the fans on or off and saves it.</summary>
    /// <param name="enabled">True to show them.</param>
    public void SetTaunts(bool enabled)
    {
        Settings.Taunts = enabled;
        SaveSettings();
    }

    /// <summary>Makes some teams better than others, or everybody equal, and saves it.</summary>
    /// <param name="enabled">True for different teams.</param>
    public void SetTeamStrength(bool enabled)
    {
        Settings.TeamStrength = enabled;
        UseTeamEdits();
        SaveSettings();
    }

    /// <summary>Shows or hides the mouse cursor.</summary>
    /// <param name="visible">True to show it.</param>
    public void SetMouseVisible(bool visible) => _game.IsMouseVisible = visible;

    /// <summary>Gives the changes to whoever shows the teams.</summary>
    private void UseTeamEdits()
    {
        var teams = TeamEdits.EditedTeams();
        TeamCatalog.Replace(Settings.TeamStrength ? teams : teams.Select(team => team with { Strength = TeamStrength.Average }).ToArray());
        Localizer.Overrides = TeamEdits.Texts();
    }

    /// <summary>Closes the game.</summary>
    public void Quit() => Platform.Quit(_game);
}
