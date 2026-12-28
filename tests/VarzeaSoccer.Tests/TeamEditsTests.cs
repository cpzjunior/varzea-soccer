using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Scenes;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;
using Xunit;

namespace VarzeaSoccer.Tests;

public class TeamEditsTests
{
    [Fact]
    public void Without_changes_the_teams_are_the_original_ones()
    {
        var edits = new TeamEdits();

        Assert.Equal(TeamCatalog.Originals, edits.EditedTeams());
        Assert.Empty(edits.Texts());
        Assert.Equal(new[] { 0, 1, 2 }, edits.LinesOf("TAP"));
    }

    [Fact]
    public void A_change_only_touches_what_was_changed()
    {
        var edits = With("TAP", new TeamEdit { Name = "Meu Time", Initials = "MEU" });
        var team = edits.EditedTeams().First(team => team.Tag == "TAP");
        var original = TeamCatalog.Originals.First(team => team.Tag == "TAP");

        Assert.Equal(original with { Name = "Meu Time", Initials = "MEU" }, team);
        Assert.Equal(TeamCatalog.Originals.Count - 1, edits.EditedTeams().Intersect(TeamCatalog.Originals).Count());
    }

    [Fact]
    public void A_renamed_team_only_keeps_the_lines_that_the_player_wrote()
    {
        var edits = With("TAP", new TeamEdit { Name = "Meu Time", Lines = new[] { null, "O Meu Time chegou.", null } });
        Assert.Equal(new[] { 1 }, edits.LinesOf("TAP"));

        edits.Teams["TAP"].Name = null;
        Assert.Equal(3, edits.LinesOf("TAP").Count);
    }

    [Fact]
    public void The_narrator_never_mentions_a_name_that_is_gone()
    {
        var edits = With("TAP", new TeamEdit { Name = "Meu Time" });
        var narrator = new Narrator(new LineDeck(new Random(1)), "TAP") { LinesOfTeam = edits.LinesOf };
        for (var i = 0; i < 6000; i++)
        {
            narrator.Update(0.1f);
            Assert.DoesNotContain("say.team", narrator.Key ?? string.Empty);
        }
    }

    [Fact]
    public void The_text_of_the_player_replaces_every_language()
    {
        var tables = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en"] = new Dictionary<string, string> { ["taunt.TAP.0"] = "ENGLISH" },
            ["pt-BR"] = new Dictionary<string, string> { ["taunt.TAP.0"] = "ORIGINAL" },
        };
        var edits = With("TAP", new TeamEdit { Taunts = new[] { "MEU", null, null } });
        var localizer = new Localizer(tables, "pt-BR") { Overrides = edits.Texts() };

        Assert.Equal("MEU", localizer.Get("taunt.TAP.0"));
        localizer.SetLanguage("en");
        Assert.Equal("MEU", localizer.Get("taunt.TAP.0"));
        Assert.Equal("ENGLISH", localizer.GetIn("en", "taunt.TAP.0"));
    }

    [Fact]
    public void Kits_that_look_like_another_team_are_refused()
    {
        var team = TeamCatalog.Originals.First(team => team.Tag == "TAP");

        // White against white, and the light blue second shirt does not help.
        Assert.False(TeamEdits.AcceptsKits(team, KitColor.White, KitColor.LightBlue, TeamCatalog.Originals));
        Assert.True(TeamEdits.AcceptsKits(team, KitColor.White, KitColor.Red, TeamCatalog.Originals));

        var edits = With("TAP", new TeamEdit { FirstKit = KitColor.White, SecondKit = KitColor.LightBlue });
        Assert.Equal(TeamCatalog.Originals, edits.EditedTeams());
    }

    [Fact]
    public void Every_team_can_change_at_least_one_color()
    {
        foreach (var team in TeamCatalog.Originals)
        {
            Assert.Contains(Enum.GetValues<KitColor>(), color => color != team.SecondKit && TeamEdits.AcceptsKits(team, team.FirstKit, color, TeamCatalog.Originals));
        }
    }

    [Fact]
    public void A_file_written_by_hand_cannot_break_the_game()
    {
        var folder = Path.Combine(Path.GetTempPath(), "varzea-soccer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "teams.json"), """
                { "Teams": {
                    "TAP": { "Name": "  {0} Ação \u65E5 ", "Initials": "abcdef", "FirstKit": "White", "Lines": ["um"], "Taunts": null },
                    "LEC": { "About": "   " },
                    "XXX": { "Name": "Nobody" },
                    "BAI": null } }
                """);
            var store = new JsonFileStore<TeamEdits>(new FileSaves(new SaveFolder(folder, IsTemporary: false)), "teams.json", edits => edits.Sanitize());
            var edits = store.Load();

            var edit = Assert.Single(edits.Teams).Value;
            Assert.Equal("0 Ação", edit.Name);
            Assert.Equal("ABC", edit.Initials);
            Assert.Null(edit.FirstKit);
            Assert.Equal(new[] { "um", null, null }, edit.Lines);
            Assert.Equal(3, edit.Taunts.Length);

            store.Save(edits);
            Assert.Equal("0 Ação", store.Load().Teams["TAP"].Name);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_original_texts_fit_in_the_editor()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Content", "Lang"), "*.json"))
        {
            using var stream = File.OpenRead(file);
            foreach (var (key, text) in Localizer.ParseTable(stream))
            {
                var limit = key.StartsWith("team.", StringComparison.Ordinal) ? TeamEdits.AboutLength
                    : key.StartsWith("say.team.", StringComparison.Ordinal) ? TeamEdits.LineLength
                    : key.StartsWith("taunt.", StringComparison.Ordinal) ? TeamEdits.TauntLength
                    : int.MaxValue;
                Assert.True(text.Length <= limit, $"{file}: {key} has {text.Length} letters.");
                Assert.True(limit == int.MaxValue || text.All(TeamEdits.IsAllowed), key);
            }
        }

        Assert.All(TeamCatalog.Originals, team => Assert.InRange(team.Name.Length, 1, TeamEdits.NameLength));
    }

    private static TeamEdits With(string tag, TeamEdit edit) => new() { Teams = { [tag] = edit } };
}

public class TextBoxTests
{
    [Fact]
    public void Letters_go_in_and_out_at_the_cursor()
    {
        var box = Box("Varzea");
        Assert.Equal(6, box.Cursor);

        box.MoveTo(1);
        box.Delete();
        box.Insert('á');
        Assert.Equal("Várzea", box.Text);
        Assert.Equal(2, box.Cursor);

        box.Backspace();
        Assert.Equal("Vrzea", box.Text);
        box.MoveTo(-5);
        box.Backspace();
        box.MoveTo(99);
        box.Delete();
        Assert.Equal("Vrzea", box.Text);
        Assert.Equal(5, box.Cursor);
    }

    [Fact]
    public void Nothing_goes_in_beyond_the_limit_or_out_of_the_font()
    {
        var box = Box("1234567890ABC", maxLength: 10);
        Assert.Equal("1234567890", box.Text);

        box.Backspace();
        box.Insert('{');
        box.Insert('\r');
        Assert.Equal("123456789", box.Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("um")]
    [InlineData("um dois tres quatro")]
    [InlineData("palavramuitocompridademais e outra")]
    [InlineData("1234567890 1234567890 ")]
    public void Wrapping_keeps_every_letter_in_one_line_that_fits(string text)
    {
        var lines = TextBox.Wrap(text, 10);

        Assert.Equal(text, string.Concat(lines.Select(line => text.Substring(line.Start, line.Length))));
        Assert.All(lines, line => Assert.True(text.Substring(line.Start, line.Length).TrimEnd().Length <= 10));
    }

    [Fact]
    public void Up_and_down_keep_the_column()
    {
        // "um dois " / "tres " / "quatro"
        var box = Box("um dois tres quatro");
        box.MoveTo(5);
        box.MoveLine(1, 8);
        Assert.Equal(12, box.Cursor);

        box.MoveLine(1, 8);
        Assert.Equal(17, box.Cursor);
        box.MoveLine(1, 8);
        Assert.Equal(19, box.Cursor);
        box.MoveLine(-1, 8);
        box.MoveLine(-1, 8);
        Assert.Equal(4, box.Cursor);
        box.MoveLine(-1, 8);
        Assert.Equal(0, box.Cursor);
    }

    private static TextBox Box(string text, int maxLength = 100) => new(default, maxLength, TeamEdits.IsAllowed, text);
}
