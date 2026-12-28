using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.Settings;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// For whoever does not like a pun: name, initials, kits and texts of any team can be changed.
/// The rows show the texts, and Enter opens a box to write. An empty text, or one equal to the
/// original, means "as it came".
/// </summary>
public sealed class TeamEditorScene : Scene
{
    /// <summary>Longer texts are cut in the rows; the panel and the box show them whole.</summary>
    private const int VisibleLetters = 76;

    /// <summary>With the buttons for fingers beside them, the rows are narrower.</summary>
    private const int VisibleLettersWithTouch = 38;

    private static readonly KitColor[] Colors = Enum.GetValues<KitColor>();
    private static readonly Rectangle OkButton = new(430, 474, 200, 50);
    private static readonly Rectangle CancelButton = new(650, 474, 200, 50);

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly Menu _restoreMenu;
    private readonly Dictionary<MenuItem, Field> _fields = new();
    private readonly MenuItem _nameItem;
    private readonly MenuItem _firstKit;
    private readonly MenuItem _secondKit;
    private string _tag;
    private TextBox? _box;
    private bool _isRestoringAll;
    private Task<string?>? _question;
    private Field? _asked;

    /// <summary>Builds the editor.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public TeamEditorScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        _tag = services.Settings.QuickMatch.MyTeam;

        _firstKit = new KitItem(() => Text.Get("editor.firstKit"), KitName, () => Current.FirstKit, color => AcceptsKits(color, Current.SecondKit), color => SetKits(color, Current.SecondKit));
        _secondKit = new KitItem(() => Text.Get("editor.secondKit"), KitName, () => Current.SecondKit, color => AcceptsKits(Current.FirstKit, color), color => SetKits(Current.FirstKit, color));
        _nameItem = Row(new Field(() => Text.Get("editor.name"), TeamEdits.NameLength, () => Current.Name, () => Original.Name, (edit, text) => edit.Name = text));

        _menu = new Menu { Top = 66f, Width = 1200f, RowHeight = 28f, TextScale = 0.6f, OnBack = GoBack }
            .Add(new CountryItem(() => Text.Get("editor.country"), code => Text.Get($"country.{code}"), () => _tag, _ => true, tag => _tag = tag))
            .Add(new TeamItem(() => Text.Get("editor.team"), () => _tag, _ => true, tag => _tag = tag))
            .Add(_nameItem)
            .Add(Row(new Field(() => Text.Get("editor.initials"), TeamEdits.InitialsLength, () => Current.Initials, () => Original.Initials, (edit, text) => edit.Initials = text?.ToUpperInvariant())))
            .Add(_firstKit)
            .Add(_secondKit)
            .Add(new SliderItem(() => Text.Get("editor.strength"), StrengthNow, SetStrength, step: 5, min: TeamStrength.Min, max: TeamStrength.Max, format: value => $"{value}"))
            .Add(TextRow(() => Text.Get("editor.about"), TeamEdits.AboutLength, () => $"team.{_tag}.about", (edit, text) => edit.About = text));
        for (var i = 0; i < TeamEdits.TextsPerKind; i++)
        {
            var number = i;
            _menu.Add(TextRow(() => Text.Format("editor.line", number + 1), TeamEdits.LineLength, () => $"say.team.{_tag}.{number}", (edit, text) => edit.Lines[number] = text));
        }

        for (var i = 0; i < TeamEdits.TextsPerKind; i++)
        {
            var number = i;
            _menu.Add(TextRow(() => Text.Format("editor.taunt", number + 1), TeamEdits.TauntLength, () => $"taunt.{_tag}.{number}", (edit, text) => edit.Taunts[number] = text));
        }

        _menu.Add(new ButtonItem(() => Text.Get("editor.restore"), () => Save(new TeamEdit()), enabled: () => Services.TeamEdits.Teams.ContainsKey(_tag)))
            .Add(new ButtonItem(() => Text.Get("editor.restoreAll"), AskRestoreAll, enabled: () => Services.TeamEdits.Teams.Count > 0))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
        _menu.Select(1);

        // "Cancel" comes first, so it is the one selected.
        _restoreMenu = new Menu { Top = 360f, Width = 520f, OnBack = () => _isRestoringAll = false }
            .Add(new ButtonItem(() => Text.Get("quit.no"), () => _isRestoringAll = false))
            .Add(new ButtonItem(() => Text.Get("editor.restoreAll.yes"), RestoreAll));
    }

    /// <summary>The team as it is now, changes included.</summary>
    private Team Current => TeamCatalog.Find(_tag)!;

    private Team Original => TeamCatalog.Originals.First(team => team.Tag == _tag);

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        if (_question is not null)
        {
            // The keyboard of the system is over the game.
            ReadAnswer(_question);
        }
        else if (_isRestoringAll)
        {
            _restoreMenu.Update(Input, Services.Audio);
        }
        else if (_box is not null)
        {
            UpdateBox(_box, deltaSeconds);
        }
        else
        {
            _menu.Update(Input, Services.Audio);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.35f);
        renderer.DrawText(renderer.UiFont, Text.Get("editor.title"), new Vector2(640f, 16f), renderer.Theme.Accent, TextAlign.Center, 1.05f);
        _menu.Draw(renderer);
        DrawPanel(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));

        if (_box is not null)
        {
            DrawBox(renderer, _box);
        }
        else if (_isRestoringAll)
        {
            ScreenDrawing.Dim(renderer, 0.7f);
            renderer.FillRect(280f, 262f, 720f, 238f, renderer.Theme.Panel);
            renderer.DrawWrapped(renderer.UiFont, Text.Get("editor.restoreAll.ask"), 640f, 282f, 660f, renderer.Theme.Accent, 0.8f);
            _restoreMenu.Draw(renderer);
        }
    }

    /// <summary>Kits, and the whole text of the selected row.</summary>
    private void DrawPanel(Renderer renderer)
    {
        renderer.FillRect(40f, 544f, 1200f, 120f, renderer.Theme.Panel * 0.94f);
        TeamCard.DrawShirt(renderer, new Vector2(100f, 596f), Current.FirstKit);
        TeamCard.DrawShirt(renderer, new Vector2(170f, 596f), Current.SecondKit);
        var selected = _menu.Selected;
        if (_fields.TryGetValue(selected, out var field))
        {
            renderer.DrawWrapped(renderer.UiFont, field.Get(), 700f, 558f, 920f, renderer.Theme.Text, 0.66f);
        }

        var help = selected == _firstKit || selected == _secondKit ? "editor.kit.help" : selected == _nameItem ? "editor.name.help" : field is not null ? "editor.text.help" : "editor.help";
        var line = help == "editor.text.help" ? Services.Hint(help) : Text.Get(help);
        if (field is not null)
        {
            // The limit is on the screen before anybody starts to write.
            line = $"{Text.Format("editor.count", field.Get().Length, field.MaxLength)}  ·  {line}";
        }

        renderer.DrawText(renderer.UiFont, line, new Vector2(700f, 636f), renderer.Theme.TextDim, TextAlign.Center, 0.55f);
    }

    /// <summary>The window to write in.</summary>
    private void DrawBox(Renderer renderer, TextBox box)
    {
        ScreenDrawing.Dim(renderer, 0.7f);
        renderer.FillRect(170f, 170f, 940f, 376f, renderer.Theme.Panel);
        renderer.DrawText(renderer.UiFont, $"{Current.Name}  ·  {_menu.Selected.Label()}", new Vector2(200f, 186f), renderer.Theme.Accent, TextAlign.Left, 0.72f);
        renderer.DrawText(renderer.UiFont, $"{box.Text.Length}/{box.MaxLength}", new Vector2(1080f, 186f), renderer.Theme.TextDim, TextAlign.Right, 0.72f);
        box.Draw(renderer);
        renderer.DrawText(renderer.UiFont, Services.Hint("editor.box.help"), new Vector2(640f, 430f), renderer.Theme.TextDim, TextAlign.Center, 0.58f);
        DrawButton(renderer, OkButton, Text.Get("editor.box.ok"));
        DrawButton(renderer, CancelButton, Text.Get("quit.no"));
    }

    /// <summary>A button for the mouse; the keys are written on it.</summary>
    private void DrawButton(Renderer renderer, Rectangle bounds, string label)
    {
        var isHovered = bounds.Contains(Input.MousePosition.ToPoint());
        renderer.FillRect(bounds, renderer.Theme.Accent * (isHovered ? 0.3f : 0.12f));
        renderer.DrawTextCentered(renderer.UiFont, label, bounds.Center.ToVector2(), renderer.Theme.Text, 0.7f);
    }

    /// <summary>Writes, and closes the box with Enter, Esc or the buttons.</summary>
    private void UpdateBox(TextBox box, float deltaSeconds)
    {
        bool Clicked(Rectangle button) => Input.LeftClicked && button.Contains(Input.MousePosition.ToPoint());

        if (Input.ConfirmWithoutSpace || Clicked(OkButton))
        {
            Services.Audio.Play(SoundCue.MenuConfirm);
            Write(_fields[_menu.Selected], box.Text);
            _box = null;
        }
        else if (Input.Back || Clicked(CancelButton))
        {
            Services.Audio.Play(SoundCue.MenuBack);
            _box = null;
        }
        else
        {
            box.Update(Input, Services.Renderer, deltaSeconds);
        }
    }

    /// <summary>A row that opens the box.</summary>
    private MenuItem Row(Field field)
    {
        string Shown()
        {
            var text = field.Get();
            var limit = Input.UsingTouch ? VisibleLettersWithTouch : VisibleLetters;
            return text.Length > limit ? text[..limit].TrimEnd() + "..." : text;
        }

        var item = new ButtonItem(field.Label, () => Ask(field), Shown);
        _fields[item] = field;
        return item;
    }

    /// <summary>
    /// Opens a place to write: the keyboard of the system for fingers, the box for everybody else.
    /// A system without such a keyboard answers null at once, and then the box opens too.
    /// </summary>
    private void Ask(Field field)
    {
        if (Input.UsingTouch)
        {
            var question = Services.Platform.AskTextAsync($"{field.Label()} ({Text.Format("editor.limit", field.MaxLength)})", field.Get());
            if (!question.IsCompleted)
            {
                _question = question;
                _asked = field;
                return;
            }
        }

        _box = new TextBox(new Rectangle(200, 226, 880, 190), field.MaxLength, TeamEdits.IsAllowed, field.Get());
    }

    /// <summary>Takes the answer once it arrives. Null means cancelled; a failed question changes nothing either.</summary>
    private void ReadAnswer(Task<string?> question)
    {
        if (!question.IsCompleted)
        {
            return;
        }

        if (question.IsCompletedSuccessfully && question.Result is { } text && _asked is { } field)
        {
            Write(field, text);
        }

        _question = null;
        _asked = null;
    }

    /// <summary>A row for a text that has a translation key.</summary>
    private MenuItem TextRow(Func<string> label, int maxLength, Func<string> key, Action<TeamEdit, string?> set) =>
        Row(new Field(label, maxLength, () => Text.Get(key()), () => Text.GetIn(Text.Current.Code, key()), set));

    private string KitName(KitColor color) => Text.Get($"kit.{color}");

    private bool AcceptsKits(KitColor first, KitColor second) => TeamEdits.AcceptsKits(Current, first, second, TeamCatalog.All);

    /// <summary>Saves a text, or forgets the change if it is back to the original.</summary>
    private void Write(Field field, string text)
    {
        if (text == field.Get())
        {
            return;
        }

        var clean = TeamEdits.Clean(text, field.MaxLength);
        var edit = EditOfTeam();
        field.Set(edit, clean == field.Original() ? null : clean);
        Save(edit);
    }

    /// <summary>Saves the colors.</summary>
    private void SetKits(KitColor first, KitColor second)
    {
        var edit = EditOfTeam();
        var isOriginal = first == Original.FirstKit && second == Original.SecondKit;
        edit.FirstKit = isOriginal ? null : first;
        edit.SecondKit = isOriginal ? null : second;
        Save(edit);
    }

    /// <summary>The number of the team, even while the option that ignores it is on.</summary>
    private int StrengthNow() => EditOfTeam().Strength ?? Original.Strength;

    private void SetStrength(int strength)
    {
        var edit = EditOfTeam();
        edit.Strength = strength == Original.Strength ? null : strength;
        Save(edit);
    }

    private TeamEdit EditOfTeam() => Services.TeamEdits.Teams.GetValueOrDefault(_tag) ?? new TeamEdit();

    /// <summary>Keeps a change, or forgets it if there is nothing in it.</summary>
    private void Save(TeamEdit edit)
    {
        if (edit.IsEmpty())
        {
            Services.TeamEdits.Teams.Remove(_tag);
        }
        else
        {
            Services.TeamEdits.Teams[_tag] = edit;
        }

        Services.ApplyTeamEdits();
    }

    /// <summary>Asks before losing the work of an afternoon.</summary>
    private void AskRestoreAll()
    {
        _restoreMenu.Select(0);
        _isRestoringAll = true;
    }

    /// <summary>Every team as it came.</summary>
    private void RestoreAll()
    {
        Services.TeamEdits.Teams.Clear();
        Services.ApplyTeamEdits();
        _isRestoringAll = false;
    }

    /// <summary>Returns to the options.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);

    /// <summary>A text of the team that can be changed.</summary>
    /// <param name="Label">Name of the row.</param>
    /// <param name="MaxLength">Longest text.</param>
    /// <param name="Get">The text as it is now.</param>
    /// <param name="Original">The text as it came.</param>
    /// <param name="Set">Writes the change; null means "as it came".</param>
    private sealed record Field(Func<string> Label, int MaxLength, Func<string> Get, Func<string> Original, Action<TeamEdit, string?> Set);

    /// <summary>A color. The ones that would confuse the team with another are skipped.</summary>
    private sealed class KitItem(Func<string> label, Func<KitColor, string> name, Func<KitColor> get, Func<KitColor, bool> accepts, Action<KitColor> set) : MenuItem(label)
    {
        public override string Value => name(get());

        public override bool IsAdjustable => true;

        public override void Activate() => Adjust(1);

        public override void Adjust(int direction)
        {
            var current = Array.IndexOf(Colors, get());
            for (var step = 1; step < Colors.Length; step++)
            {
                var color = Colors[(current + direction * step + Colors.Length * 2) % Colors.Length];
                if (accepts(color))
                {
                    set(color);
                    return;
                }
            }
        }
    }
}
