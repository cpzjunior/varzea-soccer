using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Input;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>What a <see cref="MatchScene"/> needs to know.</summary>
/// <param name="Rules">Rules and ground.</param>
/// <param name="Mine">The player's team, always on the left.</param>
/// <param name="Rival">The other team.</param>
/// <param name="AtHome">True if the player's team is the home team.</param>
/// <param name="MateLevel">Level of the player's teammates, before counting the strength of the team.</param>
/// <param name="RivalLevel">Level of the rival, before counting its strength.</param>
/// <param name="OnFinished">Builds the scene to show after the match.</param>
public sealed record MatchSetup(
    MatchRules Rules,
    Team Mine,
    Team Rival,
    bool AtHome,
    float MateLevel,
    float RivalLevel,
    Func<MatchFinished, IScene> OnFinished);

/// <summary>
/// Shows a match: feeds it with the controls, draws it, and turns its events into sounds,
/// effects and comments. No rule lives here.
/// </summary>
public sealed class MatchScene : Scene
{
    private const float EndSeconds = 1.8f;

    /// <summary>How long the arrow of a new player blinks.</summary>
    private const float NewMarkSeconds = 0.45f;
    private static readonly Color[] MudColors = { new(112, 78, 50), new(128, 156, 168), new(92, 62, 40) };

    private readonly MatchSetup _setup;
    private readonly EventBus _events = new();
    private readonly List<IDisposable> _subscriptions = new();
    private readonly Match _match;
    private readonly HumanSquad _human;
    private readonly PitchView _view;
    private readonly MatchEffects _effects = new();
    private readonly Narrator _narrator;
    private readonly Menu _pauseMenu;
    private readonly KitColor _leftKit;
    private readonly KitColor _rightKit;
    private bool _isPaused;
    private float _seconds;
    private readonly float[] _joy = new float[2];
    private readonly float[] _grief = new float[2];
    private float _ballRoll;
    private float _bannerAge = 99f;
    private readonly TouchControls _touch = new();
    private string _bannerKey = string.Empty;
    private float _endSeconds;
    private MatchFinished? _result;
    private bool _hasPlayed;
    private Footballer? _marked;
    private float _markedAt = -9f;
    private Footballer? _stained;
    private float _stainSeconds;
    private float _lastShout = -9f;
    private float _nextSmoke;
    private bool _hasSwappedEnds;
    private string _droneTaunt = string.Empty;
    private string _bannerTaunt = string.Empty;
    private Side _bannerSide;
    private float _fanBannerAge = 99f;

    /// <summary>Creates a match, ready to start.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">Teams, rules and what comes next.</param>
    public MatchScene(GameServices services, MatchSetup setup)
        : base(services)
    {
        _setup = setup;
        _narrator = new Narrator(LineDeck.Shared, setup.Mine.Tag, setup.Rival.Tag) { LinesOfTeam = services.TeamEdits.LinesOf };
        var seed = GameServices.NewSeed();
        _human = new HumanSquad(ReadControls, new CpuSquad(CpuProfile.At(setup.MateLevel + TeamStrength.Skill(setup.Mine.Strength)), seed + 1));
        var rules = setup.Rules with { LeftStrength = setup.Mine.Strength, RightStrength = setup.Rival.Strength };
        _match = new Match(rules, _human, new CpuSquad(CpuProfile.At(setup.RivalLevel + TeamStrength.Skill(setup.Rival.Strength)), seed + 2), _events, seed);
        _view = new PitchView(setup.Rules.Pitch);

        if (setup.AtHome)
        {
            (_leftKit, _rightKit) = Kit.Choose(setup.Mine, setup.Rival);
        }
        else
        {
            (_rightKit, _leftKit) = Kit.Choose(setup.Rival, setup.Mine);
        }

        _pauseMenu = new Menu { Top = 330f, Width = 520f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(new MainMenuScene(Services))));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => false;

    /// <summary>The match being shown.</summary>
    public IMatchView Match => _match;

    /// <summary>Pauses, unless it is already over.</summary>
    public void Pause()
    {
        if (_match.Phase != MatchPhase.Finished)
        {
            _isPaused = true;
        }
    }

    /// <inheritdoc />
    public override void Enter()
    {
        // Also after a visit to the options in the middle of the match.
        _match.Chaos.AllowsDrone = Services.Settings.Taunts;
        _effects.Enabled = Services.Settings.VisualEffects;
        _effects.RocketLaunched = x => PlayAt(SoundCue.Rocket, x, Random.Shared.NextSingle() * 0.5f - 0.2f);
        _effects.Exploded = x => PlayAt(SoundCue.Bang, x, Random.Shared.NextSingle() * 1.2f - 0.6f);
        Listen<KickedOff>(OnKickedOff);
        Listen<BallKicked>(OnKicked);
        Listen<BallHeaded>(OnHeaded);
        Listen<BallBounced>(e => Play(SoundCue.Bounce, e.Position.X, e.Speed / 900f - 0.3f));
        Listen<ShotOver>(e => _narrator.Say(Topic.Over, 1, NameOf(e.Side)));
        Listen<BallSaved>(OnSaved);
        Listen<PlayerFell>(OnFell);
        Listen<TackleMissed>(OnTackleMissed);
        Listen<BallCut>(OnCut);
        Listen<DummyPlayed>(OnDummy);
        Listen<GoalScored>(OnGoal);
        Listen<HalfTimeReached>(_ => OnHalfTime());
        Listen<GoldenGoalStarted>(_ => OnGoldenGoal());
        Listen<MatchFinished>(OnFinished);
        Listen<CowDribbled>(OnCowDribbled);
        Listen<WatermelonExploded>(OnWatermelonExploded);
        Listen<GagWarned>(OnGagWarned);
        Listen<GagStarted>(OnGagStarted);
        Listen<AmbulanceBroke>(OnAmbulanceBroke);
        Listen<InvaderDived>(OnInvaderDived);
        Listen<BeesAttacked>(OnBeesAttacked);
        Listen<DroneShotDown>(OnDroneShotDown);
        Listen<ThingThrown>(OnThrown);
        Listen<ThingLanded>(OnLanded);
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _touch.Update(Input.Touches);
        if (_isPaused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if ((Input.Pause || Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position))) && _match.Phase != MatchPhase.Finished)
        {
            Services.Audio.Play(SoundCue.MenuBack);
            _pauseMenu.Select(0);
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && _match.Phase != MatchPhase.Finished)
        {
            if (Input.DebugForceWin)
            {
                _match.ForceResult(3, 0);
            }
            else if (Input.DebugForceLoss)
            {
                _match.ForceResult(0, 3);
            }
        }

        _seconds += deltaSeconds;
        _bannerAge += deltaSeconds;
        _fanBannerAge += deltaSeconds;
        _stainSeconds = MathF.Max(0f, _stainSeconds - deltaSeconds);
        for (var side = 0; side < 2; side++)
        {
            // A goal lasts until the kickoff; everything else is forgotten in a moment.
            var fade = _match.Phase == MatchPhase.Celebration ? 0f : 0.9f;
            _joy[side] = MathF.Max(0f, _joy[side] - deltaSeconds * fade);
            _grief[side] = MathF.Max(0f, _grief[side] - deltaSeconds * fade);
        }

        _ballRoll += _match.Ball.Velocity.X * (IsMirrored ? -1f : 1f) * deltaSeconds / Ball.Radius;
        _match.Step(deltaSeconds);
        if (IsMirrored && !_hasSwappedEnds)
        {
            _hasSwappedEnds = true;
            ShowBanner("match.swap");
        }

        _nextSmoke -= deltaSeconds;
        if (_match.Ambulance is { State: AmbulanceState.Broken } broken && _nextSmoke <= 0f)
        {
            _nextSmoke = 0.09f;
            _effects.Smoke(ToScreen(broken.Position) + new Vector2(broken.LooksLeft != IsMirrored ? -44f : 44f, -22f));
        }

        _effects.Update(deltaSeconds);
        _narrator.Update(deltaSeconds);

        if (_result is { } result)
        {
            _endSeconds += deltaSeconds;
            if (_endSeconds >= EndSeconds)
            {
                Services.Scenes.Switch(_setup.OnFinished(result));
            }
        }
    }

    /// <summary>
    /// In the second half the teams swap ends. The match does not know: its left team attacks to
    /// the right forever. Only what a person sees, hears and presses is mirrored, all of it here.
    /// </summary>
    private bool IsMirrored => _match.Half == 2;

    /// <summary>Screen position of a point of the pitch.</summary>
    private Vector2 ToScreen(System.Numerics.Vector2 point) =>
        _view.ToScreen(IsMirrored ? point with { X = _setup.Rules.Pitch.Width - point.X } : point);

    /// <summary>What the person wants, in the coordinates of the match.</summary>
    private HumanInput ReadControls()
    {
        var input = PlayerControls.Read(Input, _touch);
        return IsMirrored ? input with { Move = input.Move with { X = -input.Move.X } } : input;
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var shake = _effects.ShakeOffset;
        var leftPaint = KitPaint.Of(_leftKit);
        var rightPaint = KitPaint.Of(_rightKit);

        _view.DrawGround(renderer, shake);
        _view.DrawCrowd(renderer, shake, _seconds, MoodOf(Side.Left), MoodOf(Side.Right), leftPaint, rightPaint, isFront: false);
        DrawFigures(renderer, shake);
        _view.DrawCrowd(renderer, shake, _seconds, MoodOf(Side.Left), MoodOf(Side.Right), leftPaint, rightPaint, isFront: true);
        DrawFanBanner(renderer);
        _effects.DrawRockets(renderer);
        _effects.DrawParticles(renderer);
        _effects.DrawTexts(renderer);

        DrawScoreboard(renderer);
        DrawNarrator(renderer);
        if (Input.UsingTouch && !_isPaused && _match.Phase != MatchPhase.Finished)
        {
            DrawTouchControls(renderer);
        }

        DrawBanner(renderer);
        if (_isPaused)
        {
            DrawPause(renderer);
        }
    }

    /// <summary>Stick and buttons. The words on them change with what each one would do now.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        TouchDrawing.DrawPause(renderer);
        TouchDrawing.DrawStick(renderer, _touch);
        void Button(MatchButton button, string key, bool isUseful = true) =>
            TouchDrawing.DrawButton(renderer, button, Text.Get(key), _touch.IsHeld(button), isUseful);

        var selected = _human.Selected;
        if (selected is not null && _match.Carrier == selected)
        {
            Button(MatchButton.Pass, "touch.pass");
            Button(MatchButton.Shoot, "touch.shoot");
            Button(MatchButton.Cross, "touch.cross");
            Button(MatchButton.Trick, "touch.cut", selected.CutCooldown <= 0f);
            return;
        }

        Button(MatchButton.Pass, "touch.change");
        Button(MatchButton.Shoot, _match.Ball.IsLofted && _match.Carrier is null ? "touch.header" : "touch.mark");
        Button(MatchButton.Cross, "touch.slide", _match.SlideRestOf(Side.Left) <= 0f);
        Button(MatchButton.Trick, "touch.dummy", selected is not null && _match.Receiver == selected && !_match.Ball.IsLofted);
    }

    /// <summary>Opens fast, stays to be read, and folds before the kickoff.</summary>
    private void DrawFanBanner(Renderer renderer)
    {
        const float openSeconds = 0.35f;
        const float totalSeconds = 3f;
        var amount = MathF.Min(1f, MathF.Min(_fanBannerAge - 0.3f, totalSeconds - _fanBannerAge) / openSeconds);
        if (amount > 0f && Services.Settings.Taunts)
        {
            var kit = _bannerSide == Side.Left ? _leftKit : _rightKit;
            _view.DrawFanBanner(renderer, _bannerSide == Side.Left, Text.Get(_bannerTaunt), KitPaint.Of(kit), KitPaint.TextOver(kit), amount, _seconds);
        }
    }

    /// <summary>Key of something rude about a team, different every time.</summary>
    private string TauntAbout(Side side)
    {
        var tag = side == Side.Left ? _setup.Mine.Tag : _setup.Rival.Tag;
        return $"taunt.{tag}.{LineDeck.Shared.Draw($"taunt.{tag}", Narrator.TauntsPerTeam)}";
    }

    /// <summary>Everything that stands on the ground, the farthest first.</summary>
    private void DrawFigures(Renderer renderer, Vector2 shake)
    {
        var chaos = _match.Chaos;
        var figures = new List<(float Depth, Action Draw)>();
        Vector2 Screen(System.Numerics.Vector2 point) => ToScreen(point) + shake;

        foreach (var player in _match.Team(Side.Left).Concat(_match.Team(Side.Right)))
        {
            var paint = KitPaint.Of(player.Side == Side.Left ? _leftKit : _rightKit);
            figures.Add((player.Position.Y, () => FigureArt.DrawPlayer(
                renderer, Screen(player.Position), player, paint, _seconds,
                isWinning: _match.Phase == MatchPhase.Celebration && _joy[(int)player.Side] > 0.9f,
                isStained: player == _stained && _stainSeconds > 0f,
                isMirrored: IsMirrored)));
        }

        foreach (var cow in _match.Cows.Where(cow => cow.Position.Y > -40f))
        {
            // The herd waits behind the crowd: until it reaches the fence, it is not visible.
            figures.Add((cow.Position.Y + 4f, () => FigureArt.DrawCow(renderer, Screen(cow.Position), cow, _seconds, IsMirrored)));
        }

        if (chaos.Dog is { } dog)
        {
            figures.Add((dog.Position.Y, () => FigureArt.DrawDog(renderer, Screen(dog.Position), dog, _seconds, IsMirrored)));
        }

        if (chaos.Seller is { } seller)
        {
            figures.Add((seller.Position.Y, () => FigureArt.DrawSeller(renderer, Screen(seller.Position), _seconds)));
        }

        if (chaos.Ambulance is { } ambulance)
        {
            figures.Add((ambulance.Position.Y + 6f, () => FigureArt.DrawAmbulance(renderer, Screen(ambulance.Position), ambulance, _seconds, IsMirrored)));
        }

        if (chaos.Cat is { } cat)
        {
            figures.Add((cat.Position.Y, () => FigureArt.DrawCat(renderer, Screen(cat.Position), cat, IsMirrored)));
        }

        if (chaos.Walker is { } walker)
        {
            figures.Add((walker.Position.Y, () => FigureArt.DrawWalker(renderer, Screen(walker.Position), walker, _seconds, IsMirrored)));
        }

        if (chaos.Invader is { } invader)
        {
            figures.Add((invader.Position.Y, () => FigureArt.DrawInvader(renderer, Screen(invader.Position), invader, KitPaint.Of(invader.Side == Side.Left ? _leftKit : _rightKit), _seconds, IsMirrored)));
        }

        if (chaos.Swarm is { } swarm)
        {
            figures.Add((swarm.Position.Y + 8f, () => FigureArt.DrawSwarm(renderer, Screen(swarm.Position), Screen(swarm.Hive), swarm, _seconds)));
        }

        if (chaos.Drone is { } drone)
        {
            var kit = drone.From == Side.Left ? _leftKit : _rightKit;
            figures.Add((9990f, () => FigureArt.DrawDrone(renderer, Screen(drone.Position), drone, Text.Get(_droneTaunt), KitPaint.Of(kit), KitPaint.TextOver(kit), _seconds)));
        }

        if (chaos.Laser is { } laser && (laser.Keeper?.Position ?? laser.Cow?.Position) is { } face)
        {
            // Fans keep their seats all match: the ones of the left team are on the left.
            var hand = new Vector2(laser.From == Side.Left ? 250f : 1030f, 128f);
            figures.Add((9998f, () => FigureArt.DrawLaser(renderer, hand + shake, Screen(face) + new Vector2(0f, laser.Keeper is null ? -26f : -34f), laser)));
        }

        foreach (var thing in chaos.Flying)
        {
            figures.Add((thing.HasLanded ? thing.Position.Y : 9999f, () => FigureArt.DrawFlying(renderer, Screen(thing.Position), Screen(thing.Landing), thing, IsMirrored)));
        }

        var ball = _match.Ball;
        figures.Add((ball.Position.Y + 2f, () => FigureArt.DrawBall(renderer, Screen(ball.Position), ball, _ballRoll)));

        if (ball.IsLofted)
        {
            // Where the cross lands: without it, meeting a high ball would be guessing.
            var landing = Screen(ball.Landing);
            renderer.FillEllipse(landing, 24f, 12f, Color.White * 0.55f);
            renderer.FillEllipse(landing, 19f, 8f, new Color(178, 124, 76));
        }

        DrawSelection(renderer, Screen, isGround: true);
        foreach (var figure in figures.OrderBy(figure => figure.Depth))
        {
            figure.Draw();
        }

        DrawSelection(renderer, Screen, isGround: false);
    }

    /// <summary>Marks the controlled player: a ring on the ground, an arrow and the shot meter.</summary>
    private void DrawSelection(Renderer renderer, Func<System.Numerics.Vector2, Vector2> screen, bool isGround)
    {
        if (_human.Selected is not { } selected)
        {
            return;
        }

        var ground = screen(selected.Position);
        var accent = new Color(255, 226, 70);
        if (isGround)
        {
            renderer.FillEllipse(ground + new Vector2(0f, 7f), 22f, 11f, accent * 0.75f);
            renderer.FillEllipse(ground + new Vector2(0f, 7f), 18f, 8f, new Color(178, 124, 76));
            return;
        }

        if (_marked != selected)
        {
            _marked = selected;
            _markedAt = _seconds;
        }

        // Whoever has just been taken over gets a bigger arrow that blinks: the eyes find it at once.
        var isNew = _seconds - _markedAt < NewMarkSeconds;
        var rows = isNew ? 15 : 8;
        var tip = ground - new Vector2(0f, 48f + MathF.Sin(_seconds * 6f) * 3f);
        for (var row = 0; row < rows; row++)
        {
            renderer.FillRect(tip.X - row, tip.Y - row, row * 2f + 1f, 1.5f, isNew && MathF.Sin(_seconds * 50f) > 0f ? Color.White : accent);
        }

        var rest = _match.SlideRestOf(selected.Side);
        if (rest > 0f && _match.Carrier != selected)
        {
            // Out of breath: the bar fills until the next slide.
            var bar = ground + new Vector2(-16f, 22f);
            renderer.FillRect(bar.X - 1f, bar.Y - 1f, 34f, 5f, Color.Black * 0.6f);
            renderer.FillRect(bar.X, bar.Y, 32f * (1f - rest / Core.Match.SlideRestSeconds), 3f, new Color(130, 200, 255));
        }

        if (selected.Charge > 0f)
        {
            var meter = ground + new Vector2(-24f, 20f);
            var isSky = selected.Charge > 0.92f;
            renderer.FillRect(meter.X - 2f, meter.Y - 2f, 52f, 10f, Color.Black * 0.7f);
            renderer.FillRect(meter.X, meter.Y, 48f * selected.Charge, 6f, isSky ? new Color(255, 60, 40) : Color.Lerp(Color.White, new Color(255, 170, 40), selected.Charge));
        }
    }

    /// <summary>Tags, score and clock. Three letters always fit; full names would not.</summary>
    private void DrawScoreboard(Renderer renderer)
    {
        const float top = 8f;
        renderer.FillRect(414f, top, 452f, 52f, new Color(20, 22, 28));
        DrawTag(renderer, _setup.Mine.Initials, _leftKit, 418f, top + 4f);
        DrawTag(renderer, _setup.Rival.Initials, _rightKit, 752f, top + 4f);
        renderer.DrawTextCentered(renderer.UiFont, $"{_match.LeftGoals}", new Vector2(557f, top + 26f), Color.White, 1.4f);
        renderer.DrawTextCentered(renderer.UiFont, $"{_match.RightGoals}", new Vector2(723f, top + 26f), Color.White, 1.4f);

        var left = (int)MathF.Ceiling(_match.SecondsLeft);
        var isEnding = left <= 10 && _match.Phase == MatchPhase.Playing;
        renderer.DrawTextCentered(renderer.UiFont, $"{left / 60}:{left % 60:00}", new Vector2(640f, top + 18f), isEnding ? new Color(255, 110, 90) : new Color(255, 214, 90), 0.95f);
        renderer.DrawTextCentered(renderer.UiFont, _match.Half == 3 ? Text.Get("match.golden") : Text.Format("match.half", _match.Half), new Vector2(640f, top + 40f), new Color(170, 176, 190), 0.5f);
    }

    /// <summary>A tag over the color of the kit.</summary>
    private static void DrawTag(Renderer renderer, string tag, KitColor kit, float x, float y)
    {
        renderer.FillRect(x, y, 110f, 44f, KitPaint.Of(kit));
        renderer.DrawTextCentered(renderer.UiFont, tag, new Vector2(x + 55f, y + 22f), KitPaint.TextOver(kit), 1.05f);
    }

    /// <summary>The narrator's line, under the score: the eyes already go there.</summary>
    private void DrawNarrator(Renderer renderer)
    {
        var opacity = _narrator.Opacity;
        var line = _narrator.Read(Text);
        if (opacity <= 0f || line.Length == 0)
        {
            return;
        }

        // Long lines shrink a little instead of leaving the box.
        var scale = MathF.Min(0.78f, 1180f / MathF.Max(1f, renderer.MeasureWidth(renderer.UiFont, line)));
        var width = renderer.MeasureWidth(renderer.UiFont, line, scale) + 40f;
        renderer.FillRect(640f - width / 2f, 64f, width, 34f, new Color(16, 18, 24) * (0.9f * opacity));
        renderer.DrawTextCentered(renderer.UiFont, line, new Vector2(640f, 81f), Color.White * opacity, scale);
    }

    /// <summary>Large text in the middle: goal, half time, and the controls before the first kickoff.</summary>
    private void DrawBanner(Renderer renderer)
    {
        if (!_hasPlayed && _match.Phase == MatchPhase.Kickoff)
        {
            renderer.FillRect(150f, 296f, 980f, 158f, Color.Black * 0.72f);
            renderer.DrawTextCentered(renderer.UiFont, $"{_setup.Mine.Initials} x {_setup.Rival.Initials}", new Vector2(640f, 326f), new Color(255, 214, 90), 1.3f);
            renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line1"), new Vector2(640f, 366f), Color.White, 0.68f);
            renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line2"), new Vector2(640f, 396f), Color.White, 0.68f);
            renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line3"), new Vector2(640f, 426f), new Color(255, 214, 90), 0.68f);
            return;
        }

        if (_bannerAge > 2.2f)
        {
            return;
        }

        var pop = 1f + MathF.Max(0f, 0.35f - _bannerAge) * 2f;
        var fade = MathF.Min(1f, (2.2f - _bannerAge) * 3f);
        var text = Text.Get(_bannerKey);
        var center = new Vector2(640f, 210f);
        renderer.DrawTextCentered(renderer.TitleFont, text, center + new Vector2(4f, 5f), Color.Black * 0.7f * fade, pop);
        renderer.DrawTextCentered(renderer.TitleFont, text, center, new Color(255, 224, 80) * fade, pop);
    }

    /// <summary>The pause menu over the match.</summary>
    private void DrawPause(Renderer renderer)
    {
        ScreenDrawing.Dim(renderer, 0.6f);
        renderer.FillRect(170f, 190f, 940f, 400f, renderer.Theme.Panel);
        ScreenDrawing.DrawTitle(renderer, Text.Get("pause.title"), 214f);
        _pauseMenu.Draw(renderer);
        renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line1"), new Vector2(640f, 516f), renderer.Theme.TextDim, 0.62f);
        renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line2"), new Vector2(640f, 541f), renderer.Theme.TextDim, 0.62f);
        renderer.DrawTextCentered(renderer.UiFont, Services.Hint("controls.line3"), new Vector2(640f, 566f), renderer.Theme.TextDim, 0.62f);
    }

    /// <summary>Closes the pause menu.</summary>
    private void Resume() => _isPaused = false;

    /// <summary>Subscribes until the scene closes.</summary>
    private void Listen<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    /// <summary>Plays a sound on the side of the screen where it happened.</summary>
    private void Play(SoundCue cue, float x, float pitch = 0f) =>
        Services.Audio.Play(cue, pitch, (x / _setup.Rules.Pitch.Width * 2f - 1f) * (IsMirrored ? -0.6f : 0.6f));

    /// <summary>Plays a sound at a screen position.</summary>
    private void PlayAt(SoundCue cue, float screenX, float pitch) =>
        Services.Audio.Play(cue, pitch, (screenX / GameInfo.VirtualWidth * 2f - 1f) * 0.7f);

    /// <summary>Mood of the fans of a team.</summary>
    private Mood MoodOf(Side side) => new(_joy[(int)side], _grief[(int)side]);

    /// <summary>Makes the fans of one team jump, and only them.</summary>
    private void Cheer(Side side, float joy) => _joy[(int)side] = MathF.Max(_joy[(int)side], joy);

    /// <summary>Name of a team.</summary>
    private string NameOf(Side side) => side == Side.Left ? _setup.Mine.Name : _setup.Rival.Name;

    /// <summary>Shows a large text.</summary>
    private void ShowBanner(string key)
    {
        _bannerKey = key;
        _bannerAge = 0f;
    }

    private void OnKickedOff(KickedOff e)
    {
        Services.Audio.Play(SoundCue.Whistle);
        _effects.StopParty();
        if (!_hasPlayed)
        {
            _narrator.Say(Narrator.KickoffOn(_setup.Rules.Pitch.Id), 1);
        }

        _hasPlayed = true;
    }

    private void OnKicked(BallKicked e)
    {
        Play(e.IsShot ? SoundCue.Shot : SoundCue.Pass, e.Player.Position.X, e.IsShot ? e.Power * 0.4f : 0f);
        if (e.IsShot)
        {
            _effects.Dust(ToScreen(e.Player.Position), 4 + (int)(e.Power * 8f));
        }
    }

    private void OnHeaded(BallHeaded e)
    {
        Play(SoundCue.Save, e.Player.Position.X, 0.5f);
        _narrator.Say(Topic.Header, 0, NameOf(e.Player.Side));
    }

    private void OnSaved(BallSaved e)
    {
        Play(SoundCue.Save, e.Keeper.Position.X);
        Cheer(e.Keeper.Side, 0.4f);
        if (!e.IsHeld)
        {
            _narrator.Say(Topic.Save, 0, NameOf(e.Keeper.Side));
        }
    }

    private void OnFell(PlayerFell e)
    {
        var position = ToScreen(e.Player.Position);
        Play(SoundCue.Fall, e.Player.Position.X, Random.Shared.NextSingle() * 0.6f - 0.3f);
        _effects.Dust(position, 10);
        _effects.Shake(e.Cause == FallCause.Cow ? 5f : 2.5f);
        Shout(position, e.Cause);
        switch (e.Cause)
        {
            case FallCause.Cow:
                Play(SoundCue.Moo, e.Player.Position.X);
                _narrator.Say(Topic.CowHit, 1, NameOf(e.Player.Side));
                break;
            case FallCause.Mud:
                _effects.Burst(position, MudColors, 16);
                break;
            case FallCause.Ball:
                _narrator.Say(Topic.Face, 1, NameOf(e.Player.Side));
                break;
            case FallCause.Air:
                _narrator.Say(Topic.HeaderMiss, 1, NameOf(e.Player.Side));
                break;
            case FallCause.OwnBall:
                _narrator.Say(Topic.Trip, 1, NameOf(e.Player.Side));
                break;
            case FallCause.Tackle:
                _narrator.Say(Topic.Tackle, 0, NameOf(e.Player.Side));
                break;
        }
    }

    /// <summary>Lines of <c>fall.Cause.0</c> and so on.</summary>
    /// <param name="cause">What hit the player.</param>
    public static int ShoutsOf(FallCause cause) => cause switch
    {
        FallCause.Tackle => 12,
        FallCause.Ball or FallCause.Cow => 6,
        FallCause.Air => 5,
        _ => 4,
    };

    /// <summary>
    /// What the victim has to say. Tackles are too common to comment on every one, and two
    /// shouts at once cannot be read.
    /// </summary>
    private void Shout(Vector2 position, FallCause cause)
    {
        var isTooSoon = _seconds - _lastShout < 1.2f;
        if (isTooSoon || (cause == FallCause.Tackle && Random.Shared.Next(3) > 0))
        {
            return;
        }

        _lastShout = _seconds;
        var line = LineDeck.Shared.Draw($"fall.{cause}", ShoutsOf(cause));
        _effects.AddText(position, Text.Get($"fall.{cause}.{line}"), Color.White, 0.62f);
    }

    private void OnTackleMissed(TackleMissed e)
    {
        _effects.Dust(ToScreen(e.Player.Position), 6);
        _narrator.Say(Topic.Miss, 0, NameOf(e.Player.Side));
    }

    private void OnCut(BallCut e)
    {
        Play(SoundCue.Pass, e.Player.Position.X, 0.5f);
        _effects.Dust(ToScreen(e.Player.Position), 5);
        if (e.Fooled > 0)
        {
            Cheer(e.Player.Side, 0.3f);
            _narrator.Say(Topic.Cut, 0, NameOf(e.Player.Side));
        }
    }

    private void OnDummy(DummyPlayed e)
    {
        Cheer(e.Player.Side, e.Next is null ? 0f : 0.4f);
        _narrator.Say(Topic.Dummy, 1, NameOf(e.Player.Side));
    }

    private void OnGoal(GoalScored e)
    {
        var goal = ToScreen(_setup.Rules.Pitch.GoalOf(e.Side.Opponent()));
        Services.Audio.Play(SoundCue.Goal);
        Cheer(e.Side, 1f);
        _grief[(int)e.Side.Opponent()] = 1f;
        _effects.Shake(8f);
        Services.Audio.Play(SoundCue.Cheer, 0f, e.Side == Side.Left ? -0.5f : 0.5f);
        ShowBanner(e.IsOwnGoal ? "match.ownGoal" : "match.goal");

        var paint = KitPaint.Of(e.Side == Side.Left ? _leftKit : _rightKit);
        _effects.Burst(goal, new[] { paint, Color.White, new Color(255, 214, 90) }, 70);
        var gold = new Color(255, 214, 90);
        var colors = new[] { paint, paint, gold, Color.White };
        _effects.StartParty(
            e.Side == Side.Left ? 0f : PitchView.CrowdBorder,
            e.Side == Side.Left ? PitchView.CrowdBorder : GameInfo.VirtualWidth,
            colors);
        _bannerSide = e.Side;
        _bannerTaunt = TauntAbout(e.Side.Opponent());
        _fanBannerAge = 0f;
        _narrator.Say(e.IsOwnGoal ? Topic.OwnGoal : Topic.Goal, 2, NameOf(e.IsOwnGoal ? e.Side.Opponent() : e.Side));
    }

    private void OnHalfTime()
    {
        Services.Audio.Play(SoundCue.Whistle, -0.2f);
        ShowBanner("match.halfTime");
        _narrator.Say(Topic.HalfTime, 2);
    }

    private void OnGoldenGoal()
    {
        Services.Audio.Play(SoundCue.Whistle, -0.2f);
        ShowBanner("match.goldenGoal");
        _narrator.Say(Topic.GoldenGoal, 2);
    }

    private void OnFinished(MatchFinished e)
    {
        Services.Audio.Play(SoundCue.Whistle, -0.4f);
        ShowBanner("match.end");
        _result = e;
    }

    private void OnCowDribbled(CowDribbled e)
    {
        var position = ToScreen(e.Cow.Position);
        Services.Audio.Play(SoundCue.CowDribble);
        Play(SoundCue.Moo, e.Cow.Position.X, 0.4f);
        Cheer(e.Player.Side, 0.9f);
        ShowBanner("match.cowDribble");
        _effects.Burst(position, new[] { new Color(255, 214, 90), Color.White }, 26);
        _narrator.Say(Topic.CowDribble, 2, NameOf(e.Player.Side));
    }

    private void OnWatermelonExploded(WatermelonExploded e)
    {
        var position = ToScreen(e.Position);
        Play(SoundCue.Bang, e.Position.X, -0.6f);
        Play(SoundCue.Splat, e.Position.X);
        _effects.Shake(6f);
        _effects.Burst(position, new[] { new Color(236, 62, 74), new Color(255, 122, 126), new Color(236, 62, 74), new Color(60, 160, 76), new Color(34, 26, 30) }, 90);
        _effects.AddText(position, Text.Get("match.splash"), new Color(255, 130, 130), 0.95f);
        _stained = e.Player;
        _stainSeconds = 20f;
        _narrator.Say(Topic.Watermelon, 2);
    }

    private void OnGagWarned(GagWarned e)
    {
        Services.Audio.Play(SoundCue.Warning);
        _narrator.Say(e.Gag switch
        {
            GagKind.Stampede => Topic.StampedeWarning,
            GagKind.Ambulance => Topic.AmbulanceWarning,
            GagKind.Bees => Topic.BeesWarning,
            _ => Topic.PoppedBallWarning,
        }, 2);
        if (e.Gag == GagKind.Stampede)
        {
            _effects.Shake(4f);
        }
    }

    private void OnThrown(ThingThrown e)
    {
        Play(SoundCue.Whoosh, e.Landing.X);

        // Topics and things share their names.
        _narrator.Say(Enum.Parse<Topic>(e.Kind.ToString()), 1);
    }

    private void OnLanded(ThingLanded e)
    {
        var position = ToScreen(e.Position);
        var (cue, pitch) = e.Kind switch
        {
            FlyingKind.Clog => (SoundCue.Save, 0.9f),
            FlyingKind.Radio => (SoundCue.Phone, -0.5f),
            FlyingKind.Hen => (SoundCue.Cluck, 0f),
            FlyingKind.Dentures => (SoundCue.Bounce, 0.9f),
            FlyingKind.Popcorn => (SoundCue.Pop, 0.5f),
            FlyingKind.PaperRoll => (SoundCue.Bounce, -0.3f),
            _ => (SoundCue.Splat, 0.2f),
        };
        Play(cue, e.Position.X, pitch);
        _effects.Land(e.Kind, position);
        if (e.Kind == FlyingKind.Clog)
        {
            _effects.AddText(position, Text.Get("match.knock"), new Color(255, 214, 140), 0.8f);
        }
    }

    private void OnInvaderDived(InvaderDived e)
    {
        Play(SoundCue.Save, e.Position.X, 0.2f);
        _effects.Dust(ToScreen(e.Position), 10);
        if (e.HasSaved)
        {
            Cheer(e.Side, 0.9f);
            _effects.Shake(4f);
        }

        _narrator.Say(e.HasSaved ? Topic.InvaderSave : Topic.InvaderMiss, 2, NameOf(e.Side));
    }

    private void OnBeesAttacked(BeesAttacked e)
    {
        Play(SoundCue.Buzz, e.Victim.Position.X);
        _effects.AddText(ToScreen(e.Victim.Position), Text.Get("match.sting"), new Color(255, 214, 90), 0.8f);
    }

    private void OnDroneShotDown(DroneShotDown e)
    {
        Play(SoundCue.Breakdown, e.Position.X, 0.8f);
        _effects.Dust(ToScreen(e.Position) - new Vector2(0f, Drone.Altitude), 8);
        _narrator.Say(Topic.DroneDown, 2);
    }

    private void OnAmbulanceBroke(AmbulanceBroke e)
    {
        Play(SoundCue.Breakdown, e.Position.X);
        _effects.Shake(4f);
        _narrator.Say(Topic.Ambulance, 2);
    }

    private void OnGagStarted(GagStarted e)
    {
        if (e.Gag == GagKind.Ambulance)
        {
            // The narrator already announced it, and has more to say when it breaks down.
            Play(SoundCue.Siren, e.Position.X);
            return;
        }

        if (e.Gag == GagKind.Drone && _match.Chaos.Drone is { } drone)
        {
            _droneTaunt = TauntAbout(drone.From.Opponent());
        }

        var (topic, cue) = e.Gag switch
        {
            GagKind.FlyingBoot => (Topic.FlyingBoot, SoundCue.Whoosh),
            GagKind.KeeperPhone => (Topic.KeeperPhone, SoundCue.Phone),
            GagKind.DogThief => (Topic.DogThief, SoundCue.Bark),
            GagKind.IceCream => (Topic.IceCream, SoundCue.Bell),
            GagKind.Slipper => (Topic.Slipper, SoundCue.Whoosh),
            GagKind.Drone => (Topic.Drone, SoundCue.Buzz),
            GagKind.Shortcut => (Topic.Shortcut, SoundCue.Bell),
            GagKind.Cat => (Topic.Cat, SoundCue.Meow),
            GagKind.Bees => (Topic.Bees, SoundCue.Buzz),
            GagKind.Laser => (Topic.Laser, SoundCue.Laser),
            GagKind.Stampede => (Topic.Stampede, SoundCue.Moo),
            _ => (Topic.PoppedBall, SoundCue.Pop),
        };
        Play(cue, e.Position.X);
        _narrator.Say(topic, 2);
        if (e.Gag == GagKind.PoppedBall)
        {
            _effects.Burst(ToScreen(e.Position), new[] { Color.White, new Color(40, 40, 44) }, 24);
        }
        else if (e.Gag == GagKind.Stampede)
        {
            _effects.Shake(9f);
        }
    }
}
