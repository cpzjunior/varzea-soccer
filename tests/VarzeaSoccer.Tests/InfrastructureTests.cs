using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Career;
using VarzeaSoccer.Core.Championships;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Events;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Scenes;
using VarzeaSoccer.Settings;
using Xunit;

namespace VarzeaSoccer.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= ' ' and <= 'ÿ';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names, so a new enum value without its text
        // would only show up as [missing.key] on the screen. This test lists them all.
        var keys = new List<string>();
        foreach (var topic in Enum.GetValues<Topic>())
        {
            keys.AddRange(Enumerable.Range(0, Narrator.LinesOf(topic)).Select(i => $"say.{topic}.{i}"));
        }

        foreach (var outcome in new[] { "won", "lost", "draw" })
        {
            keys.Add($"result.{outcome}");
        }

        keys.AddRange(Enum.GetValues<FallCause>().SelectMany(c => Enumerable.Range(0, MatchScene.ShoutsOf(c)).Select(i => $"fall.{c}.{i}")));
        keys.AddRange(Enum.GetValues<ChaosLevel>().SelectMany(c => new[] { $"chaos.{c}", $"chaos.{c}.help" }));
        keys.AddRange(Enum.GetValues<Difficulty>().Select(d => $"difficulty.{d}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(t => $"theme.{t}"));
        keys.AddRange(TeamCatalog.All.SelectMany(t => Enumerable.Range(0, Narrator.LinesPerTeam).Select(i => $"say.team.{t.Tag}.{i}")));
        keys.AddRange(TeamCatalog.All.SelectMany(t => Enumerable.Range(0, Narrator.TauntsPerTeam).Select(i => $"taunt.{t.Tag}.{i}")));
        keys.AddRange(TeamCatalog.All.SelectMany(t => new[] { $"team.{t.Tag}.about", $"country.{t.Country}" }));

        keys.AddRange(Enum.GetValues<ChampionshipId>().Select(id => $"champ.{id}.about"));
        keys.AddRange(Enum.GetValues<ChampionshipView>().Select(view => $"champ.view.{view}"));
        keys.AddRange(Enum.GetValues<Stage>().Select(stage => $"champ.stage.{stage}"));
        keys.AddRange(Enum.GetValues<Stage>().Where(stage => stage != Stage.Group).Select(stage => $"champ.short.{stage}"));
        keys.AddRange(new[] { "won", "lost" }.SelectMany(end => Enumerable.Range(0, ChampionshipScene.EndingLines).Select(i => $"champ.{end}.{i}")));
        keys.AddRange(Enum.GetValues<KitColor>().Select(color => $"kit.{color}"));
        keys.AddRange(Enum.GetValues<CareerRank>().Select(rank => $"rank.{rank}"));
        keys.AddRange(Enum.GetValues<ChampionshipId>().Select(id => $"trophy.{id}"));
        keys.AddRange(CareerPath.Countries.SelectMany(country => CareerPath.Of(country).SkipLast(1).Select(stage => $"epilogue.{country}.{stage.Id}")));
        keys.AddRange(Enum.GetValues<HeadlineKind>().SelectMany(kind => Enumerable.Range(0, Headlines.LinesOf(kind)).Select(i => $"headline.{kind}.{i}")));
        keys.AddRange(Enum.GetValues<PitchId>().SelectMany(id => new[] { $"pitch.{id}", $"pitch.{id}.about" }));
        keys.AddRange(["chapter.Varzea.title", "chapter.Varzea.text"]);
        keys.AddRange(CareerPath.Countries.SelectMany(country => CareerPath.Of(country).Select(stage => $"{stage.Id}").Append("End").SelectMany(id => new[] { $"chapter.{country}.{id}.title", $"chapter.{country}.{id}.text" })));
        keys.AddRange(Enum.GetValues<PenaltyOutcome>().Select(outcome => $"shootout.{outcome}"));

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));

        // The other way around: a line that no count reaches would never be heard.
        var unused = table.Keys.Where(key => key.StartsWith("say.", StringComparison.Ordinal) || key.StartsWith("fall.", StringComparison.Ordinal)).Except(keys).ToArray();
        Assert.True(unused.Length == 0, "Lines that nobody says: " + string.Join(", ", unused));
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Concat(TeamCatalog.All.Select(team => team.Name));

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Every_line_can_be_formatted_with_the_arguments_the_game_sends()
    {
        foreach (var language in LanguageCatalog.All)
        {
            foreach (var (key, text) in Table(language.Code))
            {
                if (key.StartsWith("say.", StringComparison.Ordinal))
                {
                    Assert.NotEmpty(string.Format(text, "Team"));
                }
                else if (key.StartsWith("headline.", StringComparison.Ordinal) || key.StartsWith("champ.", StringComparison.Ordinal))
                {
                    Assert.NotEmpty(string.Format(text, "Mine", "Rival"));
                }
            }
        }
    }

    [Fact]
    public void Every_line_is_used_before_any_comes_back()
    {
        var deck = new LineDeck(new Random(5));
        var previous = -1;
        for (var round = 0; round < 20; round++)
        {
            var lines = Enumerable.Range(0, 8).Select(_ => deck.Draw("topic", 8)).ToArray();
            Assert.Equal(Enumerable.Range(0, 8), lines.Order());
            Assert.NotEqual(previous, lines[0]);
            previous = lines[^1];
        }
    }

    [Fact]
    public void Narrator_does_not_comment_on_every_tackle()
    {
        var narrator = new Narrator(new LineDeck(new Random(1)), "TAP", "LEC");
        var comments = 0;
        for (var second = 0; second < 180; second++)
        {
            comments += narrator.Say(Topic.Tackle, 0) ? 1 : 0;
            narrator.Update(1f);
        }

        Assert.InRange(comments, 5, 12);
    }

    [Fact]
    public void Small_talk_includes_jokes_about_both_teams()
    {
        var narrator = new Narrator(new LineDeck(new Random(1)), "TAP", "LEC");
        var keys = new HashSet<string>();
        for (var i = 0; i < 60; i++)
        {
            narrator.Update(1f);
            keys.Add(narrator.Key ?? string.Empty);
        }

        Assert.Contains(keys, key => key.StartsWith("say.team.TAP.", StringComparison.Ordinal));
        Assert.Contains(keys, key => key.StartsWith("say.team.LEC.", StringComparison.Ordinal));
        Assert.Contains(keys, key => key.StartsWith("say.Idle.", StringComparison.Ordinal));
    }

    [Fact]
    public void Small_talk_does_not_interrupt_a_goal()
    {
        var narrator = new Narrator(new LineDeck(new Random(1)));
        narrator.Say(Topic.Goal, priority: 2);

        Assert.False(narrator.Say(Topic.Miss, priority: 0));
        Assert.StartsWith("say.Goal.", narrator.Key, StringComparison.Ordinal);
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick match", localizer.Get("menu.quickMatch"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Partida rápida", localizer.Get("menu.quickMatch"));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "varzea-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "es",
            MasterVolume = 30,
            MusicVolume = 10,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.QuickMatch.MyTeam = "PIN";
        original.QuickMatch.PlayersPerSide = 7;
        original.QuickMatch.Chaos = ChaosLevel.EndTimes;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("es", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal("PIN", loaded.QuickMatch.MyTeam);
        Assert.Equal(7, loaded.QuickMatch.PlayersPerSide);
        Assert.Equal(ChaosLevel.EndTimes, loaded.QuickMatch.Chaos);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickMatch": { "PlayersPerSide": 99, "HalfSeconds": 1, "MyTeam": "???", "RivalTeam": "TAP" }, "FavoriteTeam": "PIN", "FavoriteRival": "???" }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(7, settings.QuickMatch.PlayersPerSide);
        Assert.Equal(60, settings.QuickMatch.HalfSeconds);
        Assert.Equal("TAP", settings.QuickMatch.RivalTeam);
        Assert.Equal("PIN", settings.FavoriteTeam);
        Assert.Null(settings.FavoriteRival);
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "varzea-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Fact]
    public void Samples_stay_within_the_requested_amplitude()
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, Waveform.Triangle, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }
}
