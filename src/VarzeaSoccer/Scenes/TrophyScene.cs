using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>What the owner of a championship adds to the ceremony of its title.</summary>
/// <param name="Story">What happens next in the story, or null.</param>
/// <param name="Notice">A line about the next stage, or null.</param>
/// <param name="NextLabel">Name of the button that goes straight to the next stage, or null if there is none.</param>
/// <param name="Next">Leaves the championship and builds the next stage.</param>
public sealed record Celebration(string? Story, string? Notice, string? NextLabel, Func<IScene>? Next)
{
    /// <summary>Only the trophy.</summary>
    public static Celebration Simple { get; } = new(null, null, null, null);
}

/// <summary>The ceremony after a title: the trophy, confetti, and where the story goes from here.</summary>
public sealed class TrophyScene : Scene
{
    private const float DeafSeconds = 0.8f;
    private const float LettersPerSecond = 60f;
    private const float StoryScale = 0.72f;

    private readonly ChampionshipRun _run;
    private readonly Team _team;
    private readonly Celebration _celebration;
    private readonly string _story;
    private readonly MatchEffects _effects = new();
    private readonly Menu _menu;
    private float _seconds;
    private float _nextParty;

    /// <summary>Creates the ceremony.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="host">Who owns the championship that was just won.</param>
    public TrophyScene(GameServices services, IChampionshipHost host)
        : base(services)
    {
        _run = host.Run;
        _team = TeamCatalog.Find(_run.MyTeam)!;
        _celebration = host.Celebrate();
        _story = _celebration.Story ?? Text.Format($"champ.won.{Random.Shared.Next(ChampionshipScene.EndingLines)}", _team.Name);

        void Leave() => Services.Scenes.Switch(host.Close());
        _menu = new Menu { Top = 566f, Width = 640f, RowHeight = 36f, TextScale = 0.72f, OnBack = Leave };
        if (_celebration is { NextLabel: { } label, Next: { } next })
        {
            _menu.Add(new ButtonItem(() => label, () => Services.Scenes.Switch(next())));
        }

        _menu.Add(new ButtonItem(() => Text.Get(host.CloseKey), Leave))
            .Add(new ButtonItem(() => Text.Get("trophy.results"), () => Services.Scenes.Switch(new ChampionshipScene(Services, host))));
    }

    /// <summary>The screen that follows a match of a championship: the ceremony, if it was the last step to the title.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="host">Who owns the championship.</param>
    public static IScene AfterMatch(GameServices services, IChampionshipHost host) =>
        host.Run.IsOver() && host.Run.Champion() == host.Run.MyTeam ? new TrophyScene(services, host) : new ChampionshipScene(services, host);

    /// <inheritdoc />
    public override void Enter()
    {
        _effects.Enabled = Services.Settings.VisualEffects;
        Services.Audio.Play(SoundCue.Cheer);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _effects.Update(deltaSeconds);
        _seconds += deltaSeconds;
        _nextParty -= deltaSeconds;
        if (_nextParty <= 0f)
        {
            _nextParty = 5f;
            var paint = KitPaint.Of(_team.FirstKit);
            _effects.StartParty(0f, GameInfo.VirtualWidth, new[] { paint, paint, new Color(255, 214, 90), Color.White });
        }

        // Whoever was still pressing the button of the last match would skip the whole party.
        if (_seconds > DeafSeconds)
        {
            _menu.Update(Input, Services.Audio);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var theme = renderer.Theme;
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.3f);
        _effects.DrawRockets(renderer);
        _effects.DrawParticles(renderer);

        renderer.DrawText(renderer.TitleFont, Text.Get("champ.youWon"), new Vector2(640f, 12f), theme.Accent, TextAlign.Center, 0.8f);
        var foot = new Vector2(640f, 288f);
        renderer.FillEllipse(foot + new Vector2(0f, 52f), 120f, 12f, Color.Black * 0.35f);

        // Something quiet behind the words: confetti is not easy to read through.
        renderer.FillRect(110f, 342f, 1060f, 336f, theme.Panel * 0.78f);

        // It lands on its base like somebody dropped it there, because somebody did.
        var drop = MathF.Max(0f, 1f - _seconds / 0.35f);
        TrophyArt.Draw(renderer, _run.Id, foot - new Vector2(0f, drop * drop * 300f));
        TeamCard.DrawShirt(renderer, new Vector2(400f, 240f), _team.FirstKit);
        TeamCard.DrawShirt(renderer, new Vector2(880f, 240f), _team.SecondKit);

        var title = $"{_team.Name}  ·  {_run.Championship().Name}";
        renderer.DrawText(renderer.UiFont, title, new Vector2(640f, 350f), theme.Accent, TextAlign.Center, MathF.Min(0.85f, 1180f / renderer.MeasureWidth(renderer.UiFont, title)));
        renderer.DrawText(renderer.UiFont, Text.Get($"trophy.{_run.Id}"), new Vector2(640f, 384f), theme.TextDim, TextAlign.Center, 0.62f);

        var budget = (int)((_seconds - DeafSeconds) * LettersPerSecond);
        var y = 418f;
        foreach (var line in Renderer.WrapLines(renderer.UiFont, _story, 980f, StoryScale))
        {
            // Wrapped before being cut, like the chapters.
            var left = 640f - renderer.MeasureWidth(renderer.UiFont, line, StoryScale) / 2f;
            renderer.DrawText(renderer.UiFont, line[..Math.Clamp(budget, 0, line.Length)], new Vector2(left, y), theme.Text, TextAlign.Left, StoryScale);
            budget -= line.Length + 1;
            y += renderer.UiFont.LineSpacing * StoryScale;
        }

        if (_celebration.Notice is { } notice)
        {
            renderer.DrawText(renderer.UiFont, notice, new Vector2(640f, 536f), theme.Accent, TextAlign.Center, 0.6f);
        }

        _menu.Draw(renderer);
    }
}
