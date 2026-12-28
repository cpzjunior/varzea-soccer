using System;
using System.Collections.Generic;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Localization;

namespace VarzeaSoccer.Scenes;

/// <summary>What the narrator may comment on. Each value has its lines in every language.</summary>
public enum Topic
{
    /// <summary>Nothing happens, which never stopped a narrator.</summary>
    Idle,

    /// <summary>The match starts.</summary>
    Kickoff,

    /// <summary>A goal.</summary>
    Goal,

    /// <summary>An own goal.</summary>
    OwnGoal,

    /// <summary>A save.</summary>
    Save,

    /// <summary>A shot over the crossbar.</summary>
    Over,

    /// <summary>A slide tackle that hurt.</summary>
    Tackle,

    /// <summary>A slide tackle that hurt only the dirt.</summary>
    Miss,

    /// <summary>A shot in the face.</summary>
    Face,

    /// <summary>A header.</summary>
    Header,

    /// <summary>A header at nothing.</summary>
    HeaderMiss,

    /// <summary>A collision with a cow.</summary>
    CowHit,

    /// <summary>The cow dribble.</summary>
    CowDribble,

    /// <summary>A cut that left somebody behind.</summary>
    Cut,

    /// <summary>One cut too many.</summary>
    Trip,

    /// <summary>A pass that went through on purpose.</summary>
    Dummy,

    /// <summary>Half time.</summary>
    HalfTime,

    /// <summary>The next goal decides.</summary>
    GoldenGoal,

    /// <summary>A boot flies off.</summary>
    FlyingBoot,

    /// <summary>The goalkeeper is on the phone.</summary>
    KeeperPhone,

    /// <summary>The dog has the ball.</summary>
    DogThief,

    /// <summary>The ice cream seller.</summary>
    IceCream,

    /// <summary>The flip-flop.</summary>
    Slipper,

    /// <summary>Warning: the herd is coming.</summary>
    StampedeWarning,

    /// <summary>The herd is here.</summary>
    Stampede,

    /// <summary>Warning: the neighbor lost her patience.</summary>
    PoppedBallWarning,

    /// <summary>The ball is gone, and somebody brings a watermelon.</summary>
    PoppedBall,

    /// <summary>The watermelon is gone too.</summary>
    Watermelon,

    /// <summary>Warning: an ambulance is coming.</summary>
    AmbulanceWarning,

    /// <summary>The ambulance needs an ambulance.</summary>
    Ambulance,

    /// <summary>A laser in the eyes of somebody.</summary>
    Laser,

    /// <summary>A drone with a banner.</summary>
    Drone,

    /// <summary>A drone without a future.</summary>
    DroneDown,

    /// <summary>Somebody crossing the pitch with the bread.</summary>
    Shortcut,

    /// <summary>A cat.</summary>
    Cat,

    /// <summary>Warning: something buzzes up there.</summary>
    BeesWarning,

    /// <summary>The bees are here.</summary>
    Bees,

    /// <summary>A fan saved a goal.</summary>
    InvaderSave,

    /// <summary>A fan tried to.</summary>
    InvaderMiss,

    /// <summary>A wooden flip-flop.</summary>
    Clog,

    /// <summary>Popcorn.</summary>
    Popcorn,

    /// <summary>A pig's head.</summary>
    PigHead,

    /// <summary>Toilet paper.</summary>
    PaperRoll,

    /// <summary>A pocket radio.</summary>
    Radio,

    /// <summary>A hen.</summary>
    Hen,

    /// <summary>Dentures.</summary>
    Dentures,

    /// <summary>A cup of something.</summary>
    Cup,

    /// <summary>The match starts, in a pasture.</summary>
    Pasture,

    /// <summary>The match starts, between two houses.</summary>
    Cage,

    /// <summary>The match starts, and the river was here.</summary>
    Flood,

    /// <summary>The match starts, on concrete.</summary>
    Concrete,

    /// <summary>The match starts, in an abandoned stadium.</summary>
    Ruin,
}

/// <summary>
/// Deals the lines of every topic like a deck of cards: a line only comes back after all the
/// others of its topic were used. The deck outlives the match, so the next one starts where
/// this one stopped.
/// </summary>
public sealed class LineDeck
{
    private readonly Dictionary<string, List<int>> _left = new();
    private readonly Dictionary<string, int> _last = new();
    private readonly Random _random;

    /// <summary>Creates a deck.</summary>
    /// <param name="random">Shuffles the lines.</param>
    public LineDeck(Random random)
    {
        _random = random;
    }

    /// <summary>The deck of the whole session.</summary>
    public static LineDeck Shared { get; } = new(new Random());

    /// <summary>Takes a line.</summary>
    /// <param name="topic">Name of the topic.</param>
    /// <param name="count">How many lines the topic has.</param>
    /// <returns>Number of the line, from 0 to <paramref name="count"/> - 1.</returns>
    public int Draw(string topic, int count)
    {
        if (!_left.TryGetValue(topic, out var left) || left.Count == 0)
        {
            left = Enumerable.Range(0, count).ToList();
            _left[topic] = left;
        }

        var index = _random.Next(left.Count);
        if (left.Count > 1 && _last.TryGetValue(topic, out var last) && left[index] == last)
        {
            // Only possible right after reshuffling: the last card cannot open the new deck.
            index = (index + 1) % left.Count;
        }

        var line = left[index];
        left.RemoveAt(index);
        _last[topic] = line;
        return line;
    }
}

/// <summary>
/// Comments on everything in complete seriousness. It stores the key of the line, not the
/// text, so changing the language changes the line that is already on the screen.
/// </summary>
public sealed class Narrator
{
    /// <summary>Jokes about each team: <c>say.team.TAG.0</c> to <c>say.team.TAG.2</c>.</summary>
    public const int LinesPerTeam = 3;

    /// <summary>What the fans write about each team: <c>taunt.TAG.0</c> to <c>taunt.TAG.2</c>.</summary>
    public const int TauntsPerTeam = 3;

    private const float ReadSeconds = 4.2f;
    private const float SilenceSeconds = 6f;

    private readonly LineDeck _deck;
    private readonly IReadOnlyList<string> _teams;
    private readonly Dictionary<Topic, float> _saidAt = new();
    private string _team = string.Empty;
    private float _age;
    private float _clock;
    private int _priority;
    private int _smallTalk;

    /// <summary>Creates a narrator.</summary>
    /// <param name="deck">Where the lines come from.</param>
    /// <param name="teams">Tags of the teams on the pitch, for the jokes about them.</param>
    public Narrator(LineDeck deck, params string[] teams)
    {
        _deck = deck;
        _teams = teams;
    }

    /// <summary>Lines that may be said about a team: some are lost when the player renames it.</summary>
    public Func<string, IReadOnlyList<int>> LinesOfTeam { get; init; } = _ => Enumerable.Range(0, LinesPerTeam).ToArray();

    /// <summary>Key of the current line, or null.</summary>
    public string? Key { get; private set; }

    /// <summary>From 0 to 1: how much of the line should be visible.</summary>
    public float Opacity => Key is null ? 0f : Math.Clamp((ReadSeconds - _age) * 2f, 0f, 1f);

    /// <summary>
    /// How many lines a topic has: <c>say.Topic.0</c> and so on. What happens often has more.
    /// </summary>
    /// <param name="topic">The topic.</param>
    public static int LinesOf(Topic topic) => topic switch
    {
        Topic.Idle => 20,
        Topic.Tackle => 16,
        Topic.Goal => 14,
        Topic.Save or Topic.CowHit => 12,
        Topic.Face => 10,
        Topic.StampedeWarning or Topic.Stampede or Topic.PoppedBallWarning or Topic.PoppedBall or Topic.Watermelon
            or Topic.AmbulanceWarning or Topic.Ambulance or Topic.BeesWarning or Topic.Bees or Topic.InvaderSave => 6,
        Topic.Cut or Topic.Trip or Topic.Dummy or Topic.DroneDown or Topic.InvaderMiss or Topic.GoldenGoal => 4,
        >= Topic.Clog and <= Topic.Ruin => 4,
        _ => 8,
    };

    /// <summary>What to say when a match starts on a ground.</summary>
    /// <param name="pitch">The ground.</param>
    public static Topic KickoffOn(PitchId pitch) => pitch switch
    {
        PitchId.Pasture => Topic.Pasture,
        PitchId.Cage => Topic.Cage,
        PitchId.Flood => Topic.Flood,
        PitchId.Concrete => Topic.Concrete,
        PitchId.Ruin => Topic.Ruin,
        _ => Topic.Kickoff,
    };

    /// <summary>
    /// Seconds before the same topic may come back. Without it, a match with forty tackles
    /// would have a narrator who only talks about tackles.
    /// </summary>
    private static float RestOf(Topic topic) => topic switch
    {
        Topic.Tackle or Topic.Miss or Topic.Cut => 16f,
        Topic.Save or Topic.Face or Topic.CowHit or Topic.Header => 9f,
        _ => 0f,
    };

    /// <summary>Says something, unless a more important line was just said.</summary>
    /// <param name="topic">What happened.</param>
    /// <param name="priority">0 for small talk, 1 for the match, 2 for what cannot wait.</param>
    /// <param name="team">Team in the line, if it names one.</param>
    /// <returns>True if the line is being shown.</returns>
    public bool Say(Topic topic, int priority, string team = "")
    {
        var hasBeenRead = _age > ReadSeconds * 0.6f;
        var isResting = _saidAt.TryGetValue(topic, out var saidAt) && _clock - saidAt < RestOf(topic);
        if (isResting || (Key is not null && !hasBeenRead && priority <= _priority))
        {
            return false;
        }

        _saidAt[topic] = _clock;
        Show($"say.{topic}.{_deck.Draw(topic.ToString(), LinesOf(topic))}", priority, team);
        return true;
    }

    /// <summary>Ages the line and fills the silence.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _clock += deltaSeconds;
        _age += deltaSeconds;
        if (_age <= SilenceSeconds)
        {
            return;
        }

        // Small talk alternates between life in general and the two teams.
        _smallTalk++;
        var tag = _smallTalk % 2 == 0 && _teams.Count > 0 ? _teams[_smallTalk / 2 % _teams.Count] : null;
        if (tag is not null && LinesOfTeam(tag) is { Count: > 0 } lines)
        {
            Show($"say.team.{tag}.{lines[_deck.Draw($"{tag}{lines.Count}", lines.Count)]}", 0, string.Empty);
        }
        else
        {
            Say(Topic.Idle, 0);
        }
    }

    /// <summary>The current line in the current language.</summary>
    /// <param name="localizer">Translations.</param>
    public string Read(Localizer localizer) => Key is null ? string.Empty : localizer.Format(Key, _team);

    /// <summary>Replaces the line on the screen.</summary>
    private void Show(string key, int priority, string team)
    {
        Key = key;
        _priority = priority;
        _team = team;
        _age = 0f;
    }
}
