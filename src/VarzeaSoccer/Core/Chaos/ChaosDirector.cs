using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VarzeaSoccer.Core.Events;

namespace VarzeaSoccer.Core.Chaos;

/// <summary>
/// Directs the comedy. It measures the time since the last gag and starts another one when
/// the match has been normal for too long, never repeating the previous ones.
/// </summary>
/// <remarks>
/// Golden rule: no gag scores a goal by itself. Creatures can take the ball, block it and
/// knock people down, but only players put it in the net.
/// </remarks>
public sealed class ChaosDirector
{
    /// <summary>Warning before a big gag: enough to read it and run.</summary>
    public const float WarningSeconds = 1.6f;

    /// <summary>A watermelon that nobody dares to kick explodes by itself after this long.</summary>
    private const float WatermelonSeconds = 8f;

    /// <summary>How long the sock lasts, until somebody finds a real ball.</summary>
    private const float SockSeconds = 20f;

    /// <summary>Whoever is this close to the explosion slips on it.</summary>
    private const float PulpRadius = 62f;

    /// <summary>How many recent gags cannot be chosen again.</summary>
    private const int MemoryLength = 2;

    private static readonly GagKind[] SmallGags =
    {
        GagKind.FlyingBoot, GagKind.KeeperPhone, GagKind.DogThief, GagKind.IceCream, GagKind.Slipper, GagKind.Laser,
        GagKind.Drone, GagKind.Shortcut, GagKind.Cat,
    };

    /// <summary>What fans bring from home.</summary>
    private static readonly FlyingKind[] Throwables =
    {
        FlyingKind.Clog, FlyingKind.Popcorn, FlyingKind.PigHead, FlyingKind.PaperRoll,
        FlyingKind.Radio, FlyingKind.Hen, FlyingKind.Dentures, FlyingKind.Cup,
    };

    /// <summary>How many of the last things thrown cannot be thrown again.</summary>
    private const int ThrowMemoryLength = 4;

    /// <summary>Whoever is this close to where something falls is hit by it.</summary>
    private const float HitRadius = Footballer.Radius + 21f;

    private const float DazzleSeconds = 4f;

    private const float AmbulanceSpeed = 250f;

    /// <summary>What one person can push, in units per second. Four of them are almost an engine.</summary>
    private const float PushSpeed = 34f;

    /// <summary>Chance of a fan jumping the fence for a shot that is going in. Once per match.</summary>
    private const double InvasionChance = 0.2;

    /// <summary>Two of three fans have talent.</summary>
    private const double GiftedChance = 2.0 / 3.0;

    private const float CatSpeed = 270f;

    private const float BeeSpeed = 205f;
    private const float StungSeconds = 6f;
    private const float HiveFallSeconds = 1.2f;

    private const float PopcornRadius = 58f;
    private const float ScareRadius = 90f;
    private const float PuddleRadius = 24f;
    private const float HenSpeed = 150f;

    private static readonly GagKind[] BigGags = { GagKind.Stampede, GagKind.PoppedBall, GagKind.Ambulance, GagKind.Bees };

    private readonly Match _match;
    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly ChaosPlan _plan;
    private readonly Queue<GagKind> _recent = new();
    private readonly List<FlyingThing> _flying = new();
    private readonly List<float> _bigMoments = new();
    private readonly Queue<FlyingKind> _thrown = new();
    private float _playedSeconds;
    private float _quietSeconds;
    private float _nextQuietLimit;
    private float _nextThrow;
    private float _warningLeft;
    private float _substituteLeft;
    private bool _bootIsLoose;
    private bool _hasInvaded;
    private bool _allowsDrone = true;
    private float _catMoment = float.PositiveInfinity;
    private GagKind? _announced;
    private GagKind? _lastBig;

    /// <summary>Plans the gags of a match.</summary>
    /// <param name="match">The match.</param>
    /// <param name="events">Receives the gags.</param>
    /// <param name="random">Randomness of the match.</param>
    internal ChaosDirector(Match match, IEventBus events, Random random)
    {
        _match = match;
        _events = events;
        _random = random;
        _plan = ChaosPlan.Of(match.Rules.Chaos);
        _nextQuietLimit = NextQuietLimit();
        _nextThrow = NextThrow();

        // A match without the cat is a match without the cat. Quiet afternoons may live with that.
        if (_plan.SmallGagSeconds is > 0f and <= 15f)
        {
            _catMoment = match.Rules.HalfSeconds * 2f * (0.25f + 0.5f * (float)random.NextDouble());
        }

        // Big gags are spread over the match, one per slice, at a random moment of the slice.
        var slice = match.Rules.HalfSeconds * 2f / Math.Max(1, _plan.BigGags);
        for (var i = 0; i < _plan.BigGags; i++)
        {
            _bigMoments.Add(slice * (i + 0.2f + 0.6f * (float)random.NextDouble()));
        }
    }

    /// <summary>The dog, or null.</summary>
    public Dog? Dog { get; private set; }

    /// <summary>The ice cream seller, or null.</summary>
    public IceCreamSeller? Seller { get; private set; }

    /// <summary>The ambulance, or null.</summary>
    public Ambulance? Ambulance { get; private set; }

    /// <summary>The cat, or null.</summary>
    public Cat? Cat { get; private set; }

    /// <summary>Whoever takes the shortcut, or null.</summary>
    public Walker? Walker { get; private set; }

    /// <summary>The drone, or null.</summary>
    public Drone? Drone { get; private set; }

    /// <summary>False if nobody wants the banner of the drone: then it does not come, or leaves.</summary>
    public bool AllowsDrone
    {
        get => _allowsDrone;
        set
        {
            _allowsDrone = value;
            Drone = value ? Drone : null;
        }
    }

    /// <summary>The bees, or null.</summary>
    public Swarm? Swarm { get; private set; }

    /// <summary>The fan on the pitch, or null.</summary>
    public Invader? Invader { get; private set; }

    /// <summary>The laser of a fan, or null.</summary>
    public Laser? Laser { get; private set; }

    /// <summary>Boots and flip-flops in the air or on the ground.</summary>
    public IReadOnlyList<FlyingThing> Flying => _flying;

    /// <summary>Longest time the match went without a gag so far, for the tests.</summary>
    public float LongestQuiet { get; private set; }

    /// <summary>True while the dog has the ball.</summary>
    internal bool IsDogCarrying => Dog is { HasBall: true };

    /// <summary>Starts gags when it is time and moves the creatures.</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    internal void Update(float deltaSeconds)
    {
        _playedSeconds += deltaSeconds;
        _quietSeconds += deltaSeconds;
        LongestQuiet = MathF.Max(LongestQuiet, _quietSeconds);

        if (_announced is { } big)
        {
            _warningLeft -= deltaSeconds;
            if (_warningLeft <= 0f)
            {
                _announced = null;
                Start(big);
            }
        }
        else if (_bigMoments.Count > 0 && _playedSeconds >= _bigMoments[0])
        {
            _bigMoments.RemoveAt(0);
            Announce(PickBig());
        }
        else if (_playedSeconds >= _catMoment && CanReleaseCat())
        {
            Start(GagKind.Cat);
        }
        else if (_plan.SmallGagSeconds > 0f && _quietSeconds >= _nextQuietLimit)
        {
            Start(PickSmall());
        }

        _nextThrow -= deltaSeconds;
        if (_plan.ThrowSeconds > 0f && _nextThrow <= 0f)
        {
            _nextThrow = NextThrow();
            ThrowFromTheStands(PickThrowable(), SomebodyNearTheBall());
        }

        if (_substituteLeft > 0f)
        {
            _substituteLeft -= deltaSeconds;
            if (_substituteLeft <= 0f && _match.Ball.Kind == BallKind.Watermelon)
            {
                ExplodeWatermelon(null);
            }
            else if (_substituteLeft <= 0f)
            {
                _match.Ball.Kind = BallKind.Football;
            }
        }

        MoveCreatures(deltaSeconds);
    }

    /// <summary>Warns about a big gag that starts shortly.</summary>
    /// <param name="gag">Which one.</param>
    internal void Announce(GagKind gag)
    {
        _announced = gag;
        _warningLeft = WarningSeconds;
        _lastBig = gag;
        _events.Publish(new GagWarned(gag));
    }

    /// <summary>Starts a gag now.</summary>
    /// <param name="gag">Which one.</param>
    internal void Start(GagKind gag)
    {
        _quietSeconds = 0f;
        _nextQuietLimit = NextQuietLimit();
        _recent.Enqueue(gag);
        while (_recent.Count > MemoryLength)
        {
            _recent.Dequeue();
        }

        var pitch = _match.Rules.Pitch;
        var position = _match.Ball.Position;
        switch (gag)
        {
            case GagKind.FlyingBoot:
                // The boot leaves with the next kick, whoever takes it.
                _bootIsLoose = true;
                return;

            case GagKind.KeeperPhone:
                var keeper = FarKeeper();
                keeper.PhoneSeconds = 3.5f;
                position = keeper.Position;
                break;

            case GagKind.DogThief:
                Dog = new Dog { Position = new Vector2(_random.Next(2) == 0 ? 10f : pitch.Width - 10f, pitch.Height * 0.2f) };
                position = Dog.Position;
                break;

            case GagKind.IceCream:
                var fromTop = _random.Next(2) == 0;
                Seller = new IceCreamSeller
                {
                    Position = new Vector2(pitch.Width * Range(0.3f, 0.7f), fromTop ? -20f : pitch.Height + 20f),
                    Velocity = new Vector2(Range(-10f, 10f), fromTop ? 62f : -62f),
                };
                position = Seller.Position;
                break;

            case GagKind.Slipper:
                position = ThrowSlipper();
                break;

            case GagKind.Laser:
                position = TurnLaserOn();
                break;

            case GagKind.Ambulance:
                position = CallAmbulance();
                break;

            case GagKind.Drone:
                position = LaunchDrone();
                break;

            case GagKind.Shortcut:
                position = TakeShortcut();
                break;

            case GagKind.Cat:
                position = ReleaseCat();
                break;

            case GagKind.Bees:
                var landing = pitch.Clamp(_match.Ball.Position, 90f);
                Swarm = new Swarm { Hive = landing, Position = landing, Height = 380f };
                position = landing;
                break;

            case GagKind.Stampede:
                StartStampede();
                break;

            case GagKind.PoppedBall:
                _match.Ball.Kind = BallKind.Watermelon;
                _substituteLeft = WatermelonSeconds;
                break;
        }

        _events.Publish(new GagStarted(gag, position));
    }

    /// <summary>Somebody kicked: a loose boot goes with the ball.</summary>
    /// <param name="player">Who.</param>
    /// <param name="velocity">Velocity of the ball.</param>
    internal void OnKick(Footballer player, Vector2 velocity)
    {
        TemptFan(player);
        if (!_bootIsLoose || player.IsKeeper)
        {
            return;
        }

        _bootIsLoose = false;
        player.BootlessSeconds = 5f;
        var direction = Match.SafeNormalize(velocity, player.Facing);
        Throw(FlyingKind.Boot, player.Position, player.Position + direction * Range(120f, 220f), 260f);
        _events.Publish(new GagStarted(GagKind.FlyingBoot, player.Position));
    }

    /// <summary>Someone sent the ball to the neighborhood: the fans answer with popcorn.</summary>
    /// <param name="shooter">Who, if anybody admits it.</param>
    internal void OnShotOver(Footballer? shooter)
    {
        if (_plan.ThrowSeconds > 0f && shooter is not null)
        {
            ThrowFromTheStands(FlyingKind.Popcorn, shooter);
        }
    }

    /// <summary>A fan throws something at somebody, with the aim of a fan.</summary>
    /// <param name="kind">What.</param>
    /// <param name="target">At whom, or null for the middle of the pitch.</param>
    internal void ThrowFromTheStands(FlyingKind kind, Footballer? target)
    {
        var pitch = _match.Rules.Pitch;
        var aim = target is null ? pitch.Center : target.Position + target.Velocity * 0.6f;
        var landing = pitch.Clamp(aim + new Vector2(Range(-24f, 24f), Range(-24f, 24f)), 24f);

        // Never at the feet of a goal: things on the line would score or save by themselves.
        landing.X = Math.Clamp(landing.X, 110f, pitch.Width - 110f);
        var from = new Vector2(landing.X + Range(-160f, 160f), landing.Y < pitch.Height / 2f ? -30f : pitch.Height + 30f);
        Throw(kind, from, landing, 330f);
        _events.Publish(new ThingThrown(kind, landing));
    }

    /// <summary>Something solid that a ball at a point touches, or null.</summary>
    /// <param name="point">Center of the ball.</param>
    /// <returns>The circle to bounce off.</returns>
    internal (Vector2 Center, float Radius)? SolidAt(Vector2 point)
    {
        if (Ambulance is { } ambulance && Vector2.Distance(ambulance.AxisPointNear(point), point) < Ambulance.Radius + Ball.Radius)
        {
            return (ambulance.AxisPointNear(point), Ambulance.Radius);
        }

        if (Walker is { } walker && Vector2.Distance(walker.Position, point) < Walker.Radius + Ball.Radius)
        {
            return (walker.Position, Walker.Radius);
        }

        var thing = _flying.FirstOrDefault(other => other is { HasLanded: true, Kind: FlyingKind.PigHead }
            && Vector2.Distance(other.Position, point) < FlyingThing.SolidRadius + Ball.Radius);
        return thing is null ? null : (thing.Position, FlyingThing.SolidRadius);
    }

    /// <summary>
    /// The end of the watermelon. The kicker stays on their feet, to be looked at; everybody
    /// else nearby slips, and the match goes on with a sock.
    /// </summary>
    /// <param name="kicker">Who kicked it, or null if it exploded by itself.</param>
    internal void ExplodeWatermelon(Footballer? kicker)
    {
        var position = _match.Ball.Position;
        var angle = Range(0f, MathF.Tau);
        _match.LoseBall(new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 90f, climb: 170f);
        _match.Ball.Kind = BallKind.Sock;
        _substituteLeft = SockSeconds;
        _events.Publish(new WatermelonExploded(kicker, position));
        foreach (var player in _match.Everybody)
        {
            var delta = player.Position - position;
            if (player != kicker && !player.IsKeeper && delta.Length() < PulpRadius)
            {
                _match.KnockDown(player, Match.SafeNormalize(delta, Vector2.UnitX) * 90f, FallCause.Pulp);
            }
        }
    }

    /// <summary>Sends every visitor away before a kickoff. Cows that live here stay.</summary>
    internal void SendCreaturesHome()
    {
        Dog = null;
        Seller = null;
        Ambulance = null;
        Laser = null;
        Cat = null;
        Walker = null;
        Drone = null;
        Swarm = null;
        Invader = null;
        _flying.Clear();
        _match.CowList.RemoveAll(cow => cow.IsRunning);
    }

    /// <summary>Moves everything that is not a player.</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    internal void MoveCreatures(float deltaSeconds)
    {
        MoveCows(deltaSeconds);
        MoveDog(deltaSeconds);
        MoveSeller(deltaSeconds);
        MoveAmbulance(deltaSeconds);
        MoveLaser(deltaSeconds);
        MoveCat(deltaSeconds);
        MoveWalker(deltaSeconds);
        MoveDrone(deltaSeconds);
        MoveSwarm(deltaSeconds);
        MoveInvader(deltaSeconds);
        MoveFlying(deltaSeconds);
    }

    /// <summary>A quiet limit a little shorter than the plan, so gags do not arrive like a bus.</summary>
    private float NextQuietLimit() => _plan.SmallGagSeconds * Range(0.6f, 1f);

    /// <summary>Time until the next thing leaves the stands.</summary>
    private float NextThrow() => _plan.ThrowSeconds * Range(0.6f, 1f);

    /// <summary>Something that was not thrown recently.</summary>
    private FlyingKind PickThrowable()
    {
        var options = Throwables.Where(kind => !_thrown.Contains(kind)).ToArray();
        var kind = options[_random.Next(options.Length)];
        _thrown.Enqueue(kind);
        while (_thrown.Count > ThrowMemoryLength)
        {
            _thrown.Dequeue();
        }

        return kind;
    }

    /// <summary>One of the four outfield players closest to the ball.</summary>
    private Footballer? SomebodyNearTheBall() => _match.Everybody
        .Where(player => !player.IsKeeper && player.CanPlay)
        .OrderBy(player => Vector2.DistanceSquared(player.Position, _match.Ball.Position))
        .ElementAtOrDefault(_random.Next(4));

    /// <summary>Goalkeeper with less to do right now.</summary>
    private Footballer FarKeeper() =>
        _match.Team(_match.Ball.Position.X < _match.Rules.Pitch.Width / 2f ? Side.Right : Side.Left)[0];

    /// <summary>A small gag that was not used recently and makes sense now.</summary>
    private GagKind PickSmall()
    {
        var options = SmallGags
            .Where(gag => !_recent.Contains(gag))
            .Where(gag => gag != GagKind.DogThief || Dog is null)
            .Where(gag => gag != GagKind.IceCream || Seller is null)
            .Where(gag => gag != GagKind.Laser || Laser is null)
            .Where(gag => gag != GagKind.Drone || (Drone is null && AllowsDrone))
            .Where(gag => gag != GagKind.Shortcut || Walker is null)
            .Where(gag => gag != GagKind.Cat || CanReleaseCat())
            .Where(gag => gag != GagKind.FlyingBoot || !_bootIsLoose)
            .ToArray();
        return options.Length > 0 ? options[_random.Next(options.Length)] : GagKind.Slipper;
    }

    /// <summary>Not together with the herd or a hen: there is a limit of animals per square meter.</summary>
    private bool CanReleaseCat() => Cat is null && !_match.CowList.Any(cow => cow.IsRunning) && !_flying.Any(thing => thing.Kind == FlyingKind.Hen);

    /// <summary>A big gag different from the previous one.</summary>
    private GagKind PickBig()
    {
        var options = BigGags.Where(gag => gag != _lastBig).ToArray();
        return options[_random.Next(options.Length)];
    }

    /// <summary>A herd crosses the pitch from top to bottom, avoiding both goals.</summary>
    private void StartStampede()
    {
        var pitch = _match.Rules.Pitch;
        var x = pitch.Width * Range(0.32f, 0.62f);
        for (var i = 0; i < 5; i++)
        {
            _match.CowList.Add(new Cow
            {
                IsRunning = true,
                Position = new Vector2(x + Range(-70f, 70f), -60f - i * 85f),
                Velocity = new Vector2(Range(-14f, 14f), Range(190f, 225f)),
                LooksLeft = _random.Next(2) == 0,
            });
        }
    }

    /// <summary>
    /// Annoys the goalkeeper with more to do. One of four times the fan finds a cow instead, and
    /// the cow does not forget.
    /// </summary>
    private Vector2 TurnLaserOn()
    {
        var side = _match.Ball.Position.X < _match.Rules.Pitch.Width / 2f ? Side.Left : Side.Right;
        var cow = _random.Next(4) == 0 ? _match.CowList.FirstOrDefault(other => !other.IsRunning) : null;
        var keeper = _match.Team(side)[0];
        Laser = new Laser { From = side.Opponent(), Cow = cow, Keeper = cow is null ? keeper : null };
        return cow?.Position ?? keeper.Position;
    }

    /// <summary>It comes through the fence at an angle and aims for the middle, never for a goal.</summary>
    private Vector2 CallAmbulance()
    {
        var pitch = _match.Rules.Pitch;
        var isGoingLeft = _random.Next(2) == 0;
        var target = pitch.Center + new Vector2(Range(-90f, 90f), Range(-70f, 70f));
        Ambulance = new Ambulance
        {
            Position = new Vector2(target.X + (isGoingLeft ? 300f : -300f), _random.Next(2) == 0 ? -50f : pitch.Height + 50f),
            Target = target,
            LooksLeft = isGoingLeft,
            MiddleY = pitch.Height / 2f,
            RepairSeconds = _random.Next(3) == 0 ? Range(3f, 5f) : 12f,
        };
        return Ambulance.Position;
    }

    /// <summary>Aims a flip-flop at somebody standing near the ball.</summary>
    private Vector2 ThrowSlipper()
    {
        var target = _match.Everybody
            .Where(player => !player.IsKeeper && player.CanPlay)
            .OrderBy(player => Vector2.DistanceSquared(player.Position, _match.Ball.Position))
            .ElementAtOrDefault(_random.Next(3));
        var landing = target is null
            ? _match.Rules.Pitch.Center
            : _match.Rules.Pitch.Clamp(target.Position + target.Velocity * 0.8f, 20f);

        Throw(FlyingKind.Slipper, new Vector2(landing.X + Range(-160f, 160f), -30f), landing, 330f);
        return landing;
    }

    /// <summary>Throws something so that it lands exactly on a point.</summary>
    private void Throw(FlyingKind kind, Vector2 from, Vector2 landing, float climb)
    {
        // Up and down with constant gravity takes 2v / g seconds.
        var flight = 2f * climb / Match.Gravity;
        _flying.Add(new FlyingThing
        {
            Kind = kind,
            Position = from,
            Landing = landing,
            Velocity = (landing - from) / flight,
            Climb = climb,
        });
    }

    /// <summary>Grazing cows stroll; running ones run until they leave.</summary>
    private void MoveCows(float deltaSeconds)
    {
        var pitch = _match.Rules.Pitch;
        foreach (var cow in _match.CowList)
        {
            cow.OffendedSeconds = MathF.Max(0f, cow.OffendedSeconds - deltaSeconds);
            if (!cow.IsRunning)
            {
                cow.MoodSeconds -= deltaSeconds;
                if (cow.MoodSeconds <= 0f)
                {
                    cow.MoodSeconds = Range(3f, 7f);
                    var angle = Range(0f, MathF.Tau);
                    cow.Velocity = _random.Next(2) == 0 ? Vector2.Zero : new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 16f;
                }

                if (cow.OffendedSeconds > 0f)
                {
                    cow.Velocity = Vector2.Zero;
                }
            }

            cow.Position += cow.Velocity * deltaSeconds;
            if (MathF.Abs(cow.Velocity.X) > 4f)
            {
                cow.LooksLeft = cow.Velocity.X < 0f;
            }

            if (!cow.IsRunning)
            {
                // Far from the goals: a cow in the mouth would decide the match by itself.
                cow.Position = new Vector2(
                    Math.Clamp(cow.Position.X, pitch.Width * 0.24f, pitch.Width * 0.76f),
                    Math.Clamp(cow.Position.Y, 62f, pitch.Height - 62f));
            }
        }

        _match.CowList.RemoveAll(cow => cow.IsRunning && cow.Position.Y > pitch.Height + 60f);
    }

    /// <summary>The dog chases the ball, shows off with it, and goes home.</summary>
    private void MoveDog(float deltaSeconds)
    {
        if (Dog is not { } dog)
        {
            return;
        }

        var pitch = _match.Rules.Pitch;
        dog.Age += deltaSeconds;
        if (dog.IsAfterCat)
        {
            // Balls are for later.
            dog.Position += dog.Velocity * deltaSeconds;
            KnockOver(dog.Position, dog.Velocity);
            if (dog.Position.Y * MathF.Sign(dog.Velocity.Y) > (dog.Velocity.Y > 0f ? pitch.Height : 0f) + 60f)
            {
                Dog = null;
            }

            return;
        }

        if (dog.HasBall)
        {
            dog.CarrySeconds += deltaSeconds;

            // A lazy eight around the middle of the pitch, never close to a goal.
            var phase = dog.CarrySeconds * 2.3f;
            var target = pitch.Center + new Vector2(MathF.Cos(phase) * pitch.Width * 0.24f, MathF.Sin(phase * 2f) * pitch.Height * 0.34f);
            Steer(dog, target, 330f, deltaSeconds);
            _match.Ball.Position = pitch.Clamp(dog.Position + Match.SafeNormalize(dog.Velocity, Vector2.UnitX) * 20f, Ball.Radius);
            _match.Ball.Height = 0f;
            if (dog.CarrySeconds > 3f)
            {
                dog.HasBall = false;
                dog.IsLeaving = true;
                _match.LoseBall(Match.SafeNormalize(dog.Velocity, Vector2.UnitX) * 120f, climb: 60f);
            }
        }
        else if (dog.IsLeaving || dog.Age > 9f)
        {
            dog.IsLeaving = true;
            var exit = new Vector2(dog.Position.X, dog.Position.Y < pitch.Height / 2f ? -80f : pitch.Height + 80f);
            Steer(dog, exit, 300f, deltaSeconds);
            if (dog.Position.Y < -40f || dog.Position.Y > pitch.Height + 40f)
            {
                Dog = null;
            }
        }
        else
        {
            Steer(dog, _match.Ball.Position, 290f, deltaSeconds);

            // It takes the ball from anybody except a goalkeeper, whose hands are too high,
            // and never a shot: that would steal a goal.
            var canTake = _match is { Phase: MatchPhase.Playing, Carrier: null or { IsKeeper: false } }
                && !(_match.Ball.IsShot && _match.Ball.Speed > 330f)
                && _match.Ball.Height < 25f;
            if (canTake && Vector2.Distance(dog.Position, _match.Ball.Position) < 20f)
            {
                _match.LoseBall(Vector2.Zero);
                _match.Ball.LastTouch = null;
                _match.Ball.LastKicker = null;
                dog.HasBall = true;
            }
        }
    }

    /// <summary>Turns the dog towards a point.</summary>
    private static void Steer(Dog dog, Vector2 target, float speed, float deltaSeconds)
    {
        var wanted = Match.SafeNormalize(target - dog.Position, Vector2.UnitX) * speed;
        dog.Velocity = Vector2.Lerp(dog.Velocity, wanted, 1f - MathF.Exp(-6f * deltaSeconds));
        dog.Position += dog.Velocity * deltaSeconds;
    }

    /// <summary>The seller walks in a straight line. Whoever runs into the cart trips.</summary>
    private void MoveSeller(float deltaSeconds)
    {
        if (Seller is not { } seller)
        {
            return;
        }

        seller.Position += seller.Velocity * deltaSeconds;
        foreach (var player in _match.Everybody)
        {
            var delta = player.Position - seller.Position;
            var overlap = Footballer.Radius + IceCreamSeller.Radius - delta.Length();
            if (overlap <= 0f || player.State == BodyState.Tumbling)
            {
                continue;
            }

            var away = Match.SafeNormalize(delta, Vector2.UnitX);
            if (player.Velocity.Length() > 150f && Vector2.Dot(player.Velocity, away) < -90f)
            {
                _match.KnockDown(player, player.Velocity * 0.7f, FallCause.Seller);
            }

            player.Position = _match.Rules.Pitch.Clamp(player.Position + away * overlap, Footballer.Radius);
        }

        if (seller.Position.Y < -40f || seller.Position.Y > _match.Rules.Pitch.Height + 40f)
        {
            Seller = null;
        }
    }

    /// <summary>
    /// A drone shows the banner of one team to the other. It flies from fence to fence, the short
    /// way, over the half without the ball: a joke that hides the match is not a joke.
    /// </summary>
    private Vector2 LaunchDrone()
    {
        var from = _random.Next(2) == 0 ? Side.Left : Side.Right;
        var fromTop = _random.Next(2) == 0;
        var pitch = _match.Rules.Pitch;
        Drone = new Drone
        {
            From = from,
            Position = new Vector2(pitch.Width * (_match.Ball.Position.X < pitch.Width / 2f ? Range(0.68f, 0.8f) : Range(0.2f, 0.32f)), fromTop ? -20f : pitch.Height + 130f),
            Velocity = new Vector2(0f, fromTop ? 150f : -150f),
        };
        return Drone.Position;
    }

    /// <summary>Straight across, from one fence to the other. It saves four minutes.</summary>
    private Vector2 TakeShortcut()
    {
        var pitch = _match.Rules.Pitch;
        var fromTop = _random.Next(2) == 0;
        Walker = new Walker
        {
            Position = new Vector2(pitch.Width * Range(0.28f, 0.72f), fromTop ? -20f : pitch.Height + 20f),
            Velocity = new Vector2(Range(-12f, 12f), fromTop ? 58f : -58f),
        };
        return Walker.Position;
    }

    /// <summary>The cat crosses near the ball, where people are. Sometimes the dog explains why.</summary>
    private Vector2 ReleaseCat()
    {
        _catMoment = float.PositiveInfinity;
        var pitch = _match.Rules.Pitch;
        var fromTop = _random.Next(2) == 0;
        var middle = Math.Clamp(_match.Ball.Position.X, pitch.Width * 0.22f, pitch.Width * 0.78f);
        var lean = Range(-110f, 110f);
        var start = new Vector2(middle - lean, fromTop ? -30f : pitch.Height + 30f);
        var end = new Vector2(middle + lean, fromTop ? pitch.Height + 30f : -30f);
        var velocity = Match.SafeNormalize(end - start, Vector2.UnitY) * CatSpeed;
        Cat = new Cat { Position = start, Velocity = velocity };
        if (Dog is null && _random.Next(3) == 0)
        {
            Dog = new Dog { IsAfterCat = true, Position = start - velocity * (Cat.WarningSeconds + 0.35f), Velocity = velocity };
        }

        return start;
    }

    /// <summary>A shot that is going in may be too much for somebody behind the fence.</summary>
    private void TemptFan(Footballer shooter)
    {
        var ball = _match.Ball;
        if (_hasInvaded || _plan.ThrowSeconds <= 0f || Invader is not null || !ball.IsShot || _random.NextDouble() >= InvasionChance)
        {
            return;
        }

        Invade(shooter.Side.Opponent(), _random.NextDouble() < GiftedChance);
    }

    /// <summary>Jumps the fence, if the ball is really going in.</summary>
    /// <param name="side">Team of the fan.</param>
    /// <param name="isGifted">True to save it.</param>
    internal void Invade(Side side, bool isGifted)
    {
        var pitch = _match.Rules.Pitch;
        var goal = pitch.GoalOf(side);
        if (CrossingOf(goal.X) is not { Seconds: < 1.1f } crossing || !pitch.IsInMouth(crossing.Y, Ball.Radius))
        {
            return;
        }

        _hasInvaded = true;
        var post = crossing.Y < goal.Y ? -1f : 1f;
        Invader = new Invader
        {
            Side = side,
            IsGifted = isGifted,
            Position = goal + new Vector2(side.Attack() * 26f, post * (pitch.GoalWidth / 2f + 110f)),
            Velocity = new Vector2(0f, -post * 240f),
        };
    }

    /// <summary>When and where the ball crosses a vertical line, or null if it goes away from it.</summary>
    private (float Seconds, float Y)? CrossingOf(float x)
    {
        var ball = _match.Ball;
        var seconds = MathF.Abs(ball.Velocity.X) < 1f ? -1f : (x - ball.Position.X) / ball.Velocity.X;
        return seconds < 0f ? null : (seconds, ball.Position.Y + ball.Velocity.Y * seconds);
    }

    /// <summary>He waits by the post for the last moment, because it looks better.</summary>
    private void MoveInvader(float deltaSeconds)
    {
        if (Invader is not { } invader)
        {
            return;
        }

        var pitch = _match.Rules.Pitch;
        var goal = pitch.GoalOf(invader.Side);
        var ball = _match.Ball;
        invader.StateSeconds += deltaSeconds;
        invader.Position += invader.Velocity * deltaSeconds;
        switch (invader.State)
        {
            case InvaderState.Arriving:
                if (MathF.Abs(invader.Position.Y - goal.Y) < pitch.GoalWidth / 2f + 12f)
                {
                    invader.Velocity = Vector2.Zero;
                }

                var isLastMoment = _match.Carrier is null && MathF.Abs(ball.Position.X - goal.X) < 58f && ball.Height < Pitch.CrossbarHeight
                    && CrossingOf(goal.X) is { } crossing && pitch.IsInMouth(crossing.Y) && ball.Speed > 200f;
                if (isLastMoment && _match.Phase == MatchPhase.Playing)
                {
                    Dive(invader, ball);
                }
                else if (invader.StateSeconds > 1.4f || _match.Phase != MatchPhase.Playing)
                {
                    Flee(invader);
                }

                break;

            case InvaderState.Diving when invader.StateSeconds > 0.16f:
                invader.State = InvaderState.Down;
                invader.StateSeconds = 0f;
                invader.Velocity = Vector2.Zero;
                break;

            case InvaderState.Down when invader.StateSeconds > 0.8f:
                Flee(invader);
                break;

            case InvaderState.Fleeing when invader.Position.Y < -40f || invader.Position.Y > pitch.Height + 40f:
                Invader = null;
                break;
        }
    }

    /// <summary>The jump. With talent, the ball comes back; without it, only he does.</summary>
    private void Dive(Invader invader, Ball ball)
    {
        var target = invader.IsGifted ? ball.Position : ball.Position + new Vector2(invader.Side.Attack() * 34f, 0f);
        invader.State = InvaderState.Diving;
        invader.StateSeconds = 0f;
        invader.Velocity = (target - invader.Position) / 0.16f;
        if (invader.IsGifted)
        {
            var speed = ball.Speed;
            _match.LoseBall(new Vector2(invader.Side.Attack() * speed * 0.5f, Range(-150f, 150f)), climb: 130f);
            ball.LastTouch = null;
            ball.LastKicker = null;
        }

        _events.Publish(new InvaderDived(invader.Side, invader.Position, invader.IsGifted));
    }

    /// <summary>Runs to the closest fence.</summary>
    private void Flee(Invader invader)
    {
        invader.State = InvaderState.Fleeing;
        invader.StateSeconds = 0f;
        invader.Velocity = new Vector2(invader.Side.Attack() * 60f, invader.Position.Y < _match.Rules.Pitch.Height / 2f ? -250f : 250f);
    }

    /// <summary>Everybody in front of something small and fast goes over it.</summary>
    private void KnockOver(Vector2 position, Vector2 velocity)
    {
        foreach (var player in PeopleNear(position, Footballer.Radius + 9f))
        {
            _match.KnockDown(player, velocity * 0.35f, FallCause.Cat);
        }
    }

    /// <summary>In a straight line, from fence to fence.</summary>
    private void MoveCat(float deltaSeconds)
    {
        if (Cat is not { } cat)
        {
            return;
        }

        cat.Age += deltaSeconds;
        if (cat.Age < Cat.WarningSeconds)
        {
            return;
        }

        cat.Position += cat.Velocity * deltaSeconds;
        KnockOver(cat.Position, cat.Velocity);
        var ball = _match.Ball;
        if (!cat.HasTouchedBall && _match.Carrier is null && !IsDogCarrying && ball.Height < 16f && Vector2.Distance(ball.Position, cat.Position) < 20f)
        {
            // From fence to fence, so never towards a goal.
            cat.HasTouchedBall = true;
            _match.LoseBall(cat.Velocity * 0.9f, climb: 60f);
        }

        var pitch = _match.Rules.Pitch;
        if (cat.Velocity.Y > 0f ? cat.Position.Y > pitch.Height + 40f : cat.Position.Y < -40f)
        {
            Cat = null;
        }
    }

    /// <summary>Walks. Whoever runs into him falls; he is thinking about dinner.</summary>
    private void MoveWalker(float deltaSeconds)
    {
        if (Walker is not { } walker)
        {
            return;
        }

        walker.Position += walker.Velocity * deltaSeconds;
        foreach (var player in _match.Everybody.Where(player => player.State != BodyState.Tumbling))
        {
            var delta = player.Position - walker.Position;
            var overlap = Footballer.Radius + Walker.Radius - delta.Length();
            if (overlap <= 0f)
            {
                continue;
            }

            var away = Match.SafeNormalize(delta, Vector2.UnitX);
            if (!player.IsKeeper && player.Velocity.Length() > 120f && Vector2.Dot(player.Velocity, away) < -60f)
            {
                _match.KnockDown(player, away * 130f, FallCause.Walker);
            }

            player.Position = _match.Rules.Pitch.Clamp(player.Position + away * overlap, Footballer.Radius);
        }

        if (walker.Velocity.Y > 0f ? walker.Position.Y > _match.Rules.Pitch.Height + 40f : walker.Position.Y < -40f)
        {
            Walker = null;
        }
    }

    /// <summary>Flies over everybody until a high ball disagrees with the banner.</summary>
    private void MoveDrone(float deltaSeconds)
    {
        if (Drone is not { } drone)
        {
            return;
        }

        var ball = _match.Ball;
        drone.Position += drone.Velocity * deltaSeconds;
        if (!drone.IsBroken)
        {
            if (_match.Carrier is null && MathF.Abs(ball.Height - drone.Height) < 52f && Vector2.Distance(ball.Position, drone.Position) < 64f)
            {
                drone.IsBroken = true;
                drone.Velocity = ball.Velocity * 0.12f;
                _match.LoseBall(ball.Velocity * 0.4f);
                _events.Publish(new DroneShotDown(drone.Position));
            }
        }
        else if (drone.WreckSeconds <= 0f)
        {
            drone.Climb -= Match.Gravity * deltaSeconds;
            drone.Height += drone.Climb * deltaSeconds;
            if (drone.Height <= 0f)
            {
                drone.Height = 0f;
                drone.Velocity = Vector2.Zero;
                drone.WreckSeconds = deltaSeconds;
                foreach (var player in PeopleNear(drone.Position, 62f))
                {
                    player.WrappedSeconds = 4f;
                }
            }
        }
        else
        {
            drone.WreckSeconds += deltaSeconds;
        }

        var pitch = _match.Rules.Pitch;
        var isGone = !drone.IsBroken && (drone.Velocity.Y > 0f ? drone.Position.Y > pitch.Height + 130f : drone.Position.Y < -20f);
        if (isGone || drone.WreckSeconds > 4f)
        {
            Drone = null;
        }
    }

    /// <summary>Home falls, somebody pays, somebody else pays too, and they leave.</summary>
    private void MoveSwarm(float deltaSeconds)
    {
        if (Swarm is not { } swarm)
        {
            return;
        }

        swarm.StateSeconds += deltaSeconds;
        switch (swarm.State)
        {
            case SwarmState.Falling:
                var left = MathF.Max(0f, 1f - swarm.StateSeconds / HiveFallSeconds);
                swarm.Height = 380f * (1f - (1f - left) * (1f - left));
                if (left <= 0f)
                {
                    ChooseVictim(swarm);
                }

                break;

            case SwarmState.Chasing when swarm.Victim is { StungSeconds: > 0f } victim:
                var delta = victim.Position - swarm.Position;
                swarm.Position += Match.SafeNormalize(delta, Vector2.UnitX) * MathF.Min(delta.Length(), BeeSpeed * deltaSeconds);

                // Away from the bees, back from the fences, and never quite in a straight line.
                var center = _match.Rules.Pitch.Center;
                var home = (center - victim.Position) / center;
                var panic = Match.SafeNormalize(delta, Vector2.UnitX) + home * MathF.Max(MathF.Abs(home.X), MathF.Abs(home.Y)) * 1.5f;
                victim.PanicMove = Match.SafeNormalize(panic + new Vector2(MathF.Sin(swarm.StateSeconds * 7f), MathF.Cos(swarm.StateSeconds * 5f)) * 0.9f, Vector2.UnitX);
                break;

            case SwarmState.Chasing when swarm.VictimCount < 2:
                ChooseVictim(swarm);
                break;

            case SwarmState.Chasing:
                swarm.State = SwarmState.Leaving;
                swarm.StateSeconds = 0f;
                break;

            default:
                swarm.Height += 190f * deltaSeconds;
                if (swarm.StateSeconds > 3f)
                {
                    Swarm = null;
                }

                break;
        }
    }

    /// <summary>The closest one on their feet, except the previous victim.</summary>
    private void ChooseVictim(Swarm swarm)
    {
        var next = _match.Everybody
            .Where(player => !player.IsKeeper && player.CanPlay && player != swarm.Victim)
            .MinBy(player => Vector2.DistanceSquared(player.Position, swarm.Position));
        swarm.State = SwarmState.Chasing;
        swarm.StateSeconds = 0f;
        swarm.Height = 0f;
        swarm.Victim = next;
        swarm.VictimCount++;
        if (next is null)
        {
            return;
        }

        if (_match.Carrier == next)
        {
            _match.LoseBall(next.Velocity * 0.5f);
        }

        next.StungSeconds = StungSeconds;
        _events.Publish(new BeesAttacked(next));
    }

    /// <summary>Rushes in, breaks down, and leaves by the strength of other people or by its own.</summary>
    private void MoveAmbulance(float deltaSeconds)
    {
        if (Ambulance is not { } ambulance)
        {
            return;
        }

        ambulance.StateSeconds += deltaSeconds;
        switch (ambulance.State)
        {
            case AmbulanceState.Arriving:
                var way = ambulance.Target - ambulance.Position;
                ambulance.Velocity = Match.SafeNormalize(way, Vector2.UnitX) * MathF.Min(AmbulanceSpeed, 60f + way.Length() * 2f);
                if (way.Length() < 8f)
                {
                    SetState(ambulance, AmbulanceState.Broken);
                    ambulance.Velocity = Vector2.Zero;
                    _events.Publish(new AmbulanceBroke(ambulance.Position));
                }

                break;

            case AmbulanceState.Broken:
                ambulance.Velocity = new Vector2(0f, ambulance.ExitSide * PushSpeed * Pushers(ambulance).Length);
                if (ambulance.Position.Y < -6f || ambulance.Position.Y > _match.Rules.Pitch.Height + 6f)
                {
                    // Past the fence nobody can reach it, but the street goes downhill.
                    SetState(ambulance, AmbulanceState.Leaving);
                }
                else if (ambulance.StateSeconds > ambulance.RepairSeconds)
                {
                    // Whoever was pushing now pushes nothing.
                    foreach (var player in Pushers(ambulance))
                    {
                        _match.KnockDown(player, new Vector2(0f, ambulance.ExitSide * 120f), FallCause.Ambulance);
                    }

                    SetState(ambulance, AmbulanceState.Leaving);
                }

                break;

            default:
                ambulance.Velocity += new Vector2((ambulance.LooksLeft ? -90f : 90f), ambulance.ExitSide * 260f) * deltaSeconds;
                break;
        }

        ambulance.Position += ambulance.Velocity * deltaSeconds;
        PushAside(ambulance);
        var isOut = ambulance.Position.Y < -40f || ambulance.Position.Y > _match.Rules.Pitch.Height + 40f;
        if (isOut && ambulance.State != AmbulanceState.Arriving)
        {
            Ambulance = null;
        }
    }

    /// <summary>Changes what the ambulance is doing.</summary>
    private static void SetState(Ambulance ambulance, AmbulanceState state)
    {
        ambulance.State = state;
        ambulance.StateSeconds = 0f;
    }

    /// <summary>Everybody leaning on the right side of the ambulance.</summary>
    private Footballer[] Pushers(Ambulance ambulance) => _match.Everybody
        .Where(player => player.CanPlay && player != _match.Carrier && (ambulance.Position.Y - player.Position.Y) * ambulance.ExitSide > 0f
            && Vector2.Distance(ambulance.AxisPointNear(player.Position), player.Position) < Ambulance.Radius + Footballer.Radius + 7f)
        .Take(4)
        .ToArray();

    /// <summary>A moving ambulance knocks people down; a broken one is only in the way.</summary>
    private void PushAside(Ambulance ambulance)
    {
        foreach (var player in _match.Everybody)
        {
            var axis = ambulance.AxisPointNear(player.Position);
            var delta = player.Position - axis;
            var overlap = Ambulance.Radius + Footballer.Radius - delta.Length();
            if (overlap <= 0f || player.State == BodyState.Tumbling)
            {
                continue;
            }

            var away = Match.SafeNormalize(delta, new Vector2(0f, -ambulance.ExitSide));
            if (ambulance.State != AmbulanceState.Broken && !player.IsKeeper)
            {
                _match.KnockDown(player, away * 190f + ambulance.Velocity * 0.4f, FallCause.Ambulance);
            }

            player.Position = _match.Rules.Pitch.Clamp(player.Position + away * overlap, Footballer.Radius);
        }
    }

    /// <summary>The dot searches, finds, and annoys.</summary>
    private void MoveLaser(float deltaSeconds)
    {
        if (Laser is not { } laser)
        {
            return;
        }

        var hadFound = laser.Age >= Laser.SearchSeconds;
        laser.Age += deltaSeconds;
        if (!hadFound && laser.Age >= Laser.SearchSeconds)
        {
            if (laser.Keeper is { } keeper)
            {
                keeper.DazzledSeconds = DazzleSeconds;
            }
            else if (laser.Cow is { } cow)
            {
                cow.OffendedSeconds = DazzleSeconds;
            }
        }

        if (laser.Age > Laser.SearchSeconds + DazzleSeconds)
        {
            Laser = null;
        }
    }

    /// <summary>Things fly, fall on people, and some of them have a life after that.</summary>
    private void MoveFlying(float deltaSeconds)
    {
        foreach (var thing in _flying)
        {
            thing.Age += deltaSeconds;
            if (thing.HasLanded)
            {
                Linger(thing, deltaSeconds);
                continue;
            }

            thing.Position += thing.Velocity * deltaSeconds;
            thing.Climb -= Match.Gravity * deltaSeconds;
            thing.Height += thing.Climb * deltaSeconds;
            if (thing.Height > 0f)
            {
                continue;
            }

            thing.Height = 0f;
            thing.HasLanded = true;
            Land(thing);
        }

        _flying.RemoveAll(thing => thing.IsSpent || thing.Age > LifeOf(thing.Kind));
    }

    /// <summary>Seconds that each thing stays, flight included.</summary>
    private static float LifeOf(FlyingKind kind) => kind switch
    {
        FlyingKind.PigHead => 14f,
        FlyingKind.Hen => 12f,
        FlyingKind.Radio or FlyingKind.Cup => 9f,
        _ => 7f,
    };

    /// <summary>What happens when something reaches the ground, or a head on the way to it.</summary>
    private void Land(FlyingThing thing)
    {
        var push = new Vector2(thing.Velocity.X * 0.3f, thing.Velocity.Y > 0f ? 110f : -110f);
        switch (thing.Kind)
        {
            case FlyingKind.Boot:
                return;
            case FlyingKind.Slipper:
                foreach (var player in PeopleNear(thing.Position, HitRadius, includeKeepers: true))
                {
                    _match.KnockDown(player, push, FallCause.Slipper);
                }

                return;
            case FlyingKind.Clog or FlyingKind.Radio:
                foreach (var player in PeopleNear(thing.Position, HitRadius))
                {
                    _match.KnockDown(player, push, FallCause.Object);
                }

                break;
            case FlyingKind.Popcorn:
                foreach (var player in PeopleNear(thing.Position, PopcornRadius))
                {
                    if (_match.Carrier == player)
                    {
                        _match.LoseBall(player.Velocity * 0.6f);
                    }

                    player.SnackSeconds = 1.6f;
                }

                break;
            case FlyingKind.PigHead:
                foreach (var player in PeopleNear(thing.Position, ScareRadius))
                {
                    player.Facing = Match.SafeNormalize(player.Position - thing.Position, player.Facing);
                    player.FooledSeconds = 0.7f;
                }

                break;
            case FlyingKind.PaperRoll:
                foreach (var player in PeopleNear(thing.Position, HitRadius + 8f))
                {
                    player.WrappedSeconds = 4f;
                    thing.IsSpent = true;
                }

                break;
        }

        _events.Publish(new ThingLanded(thing.Kind, thing.Position));
    }

    /// <summary>What a thing does while it is on the ground.</summary>
    private void Linger(FlyingThing thing, float deltaSeconds)
    {
        switch (thing.Kind)
        {
            case FlyingKind.Hen:
                RunAround(thing, deltaSeconds);
                foreach (var player in PeopleNear(thing.Position, Footballer.Radius + 9f).Where(player => player.Velocity.Length() > 110f))
                {
                    _match.KnockDown(player, player.Velocity * 0.7f, FallCause.Hen);
                }

                break;
            case FlyingKind.Dentures:
                if (PeopleNear(thing.Position, HitRadius).FirstOrDefault(player => player.CanPlay) is { } bitten)
                {
                    bitten.BittenSeconds = 4f;
                    thing.IsSpent = true;
                }

                break;
            case FlyingKind.Cup:
                foreach (var player in PeopleNear(thing.Position, PuddleRadius).Where(player => player.Velocity.Length() > 110f))
                {
                    _match.KnockDown(player, player.Velocity * 0.9f, FallCause.Puddle);
                }

                break;
        }
    }

    /// <summary>A hen has no plan, but it has speed.</summary>
    private void RunAround(FlyingThing hen, float deltaSeconds)
    {
        hen.MoodSeconds -= deltaSeconds;
        if (hen.MoodSeconds <= 0f)
        {
            hen.MoodSeconds = Range(0.4f, 1.1f);
            var angle = Range(0f, MathF.Tau);
            hen.Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * HenSpeed;
        }

        var pitch = _match.Rules.Pitch;
        var next = hen.Position + hen.Velocity * deltaSeconds;
        var inside = new Vector2(Math.Clamp(next.X, 110f, pitch.Width - 110f), Math.Clamp(next.Y, 24f, pitch.Height - 24f));
        if (inside != next)
        {
            hen.MoodSeconds = 0f;
        }

        hen.Position = inside;
    }

    /// <summary>
    /// Players close to a point. Fans respect goalkeepers more than mothers do: only a flip-flop
    /// reaches them, and never while they hold the ball.
    /// </summary>
    private Footballer[] PeopleNear(Vector2 point, float radius, bool includeKeepers = false) => _match.Everybody
        .Where(player => !player.IsKeeper || (includeKeepers && _match.Carrier != player))
        .Where(player => player.State is BodyState.Standing or BodyState.Sliding && Vector2.Distance(player.Position, point) < radius)
        .ToArray();

    /// <summary>Random number in a range.</summary>
    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
}
