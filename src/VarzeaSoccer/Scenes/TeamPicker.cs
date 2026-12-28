using System;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Teams;
using VarzeaSoccer.Localization;
using VarzeaSoccer.Rendering;
using VarzeaSoccer.UI;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// The country of a team. Changing it chooses the first allowed team of the new country, and
/// skips the countries without any.
/// </summary>
public sealed class CountryItem : MenuItem
{
    private readonly Func<string, string> _name;
    private readonly Func<string> _get;
    private readonly Func<Team, bool> _isAllowed;
    private readonly Action<string> _set;

    /// <summary>Creates the row.</summary>
    /// <param name="label">Text on the left.</param>
    /// <param name="name">Name of a country, from its code.</param>
    /// <param name="get">Tag of the current team.</param>
    /// <param name="isAllowed">False for teams that cannot be chosen.</param>
    /// <param name="set">Receives the tag of the new team.</param>
    public CountryItem(Func<string> label, Func<string, string> name, Func<string> get, Func<Team, bool> isAllowed, Action<string> set)
        : base(label)
    {
        _name = name;
        _get = get;
        _isAllowed = isAllowed;
        _set = set;
    }

    /// <inheritdoc />
    public override string Value => _name(Country);

    /// <inheritdoc />
    public override bool IsAdjustable => true;

    private string Country => TeamCatalog.Find(_get())?.Country ?? TeamCatalog.Countries[0];

    /// <inheritdoc />
    public override void Activate() => Adjust(1);

    /// <inheritdoc />
    public override void Adjust(int direction)
    {
        var free = TeamCatalog.Countries.Where(country => TeamCatalog.Of(country).Any(_isAllowed)).ToList();
        var next = free[(free.IndexOf(Country) + direction + free.Count) % free.Count];
        _set(TeamCatalog.Of(next).First(_isAllowed).Tag);
    }
}

/// <summary>A team of the chosen country.</summary>
public sealed class TeamItem : MenuItem
{
    private readonly Func<string> _get;
    private readonly Func<Team, bool> _isAllowed;
    private readonly Action<string> _set;

    /// <summary>Creates the row.</summary>
    /// <param name="label">Text on the left.</param>
    /// <param name="get">Tag of the current team.</param>
    /// <param name="isAllowed">False for teams that cannot be chosen.</param>
    /// <param name="set">Receives the tag of the new team.</param>
    public TeamItem(Func<string> label, Func<string> get, Func<Team, bool> isAllowed, Action<string> set)
        : base(label)
    {
        _get = get;
        _isAllowed = isAllowed;
        _set = set;
    }

    /// <inheritdoc />
    public override string Value => TeamCatalog.Find(_get())?.Name ?? _get();

    /// <inheritdoc />
    public override bool IsAdjustable => true;

    /// <inheritdoc />
    public override void Activate() => Adjust(1);

    /// <inheritdoc />
    public override void Adjust(int direction)
    {
        var country = TeamCatalog.Find(_get())?.Country ?? TeamCatalog.Countries[0];
        var free = TeamCatalog.Of(country).Where(_isAllowed).Select(team => team.Tag).ToList();
        var index = Math.Max(0, free.IndexOf(_get()));
        _set(free[(index + direction + free.Count) % free.Count]);
    }
}

/// <summary>Kits and biography of a team, in the panel at the bottom of the setup screens.</summary>
public static class TeamCard
{
    /// <summary>Draws the card.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="team">The team.</param>
    /// <param name="showStrength">False when every team is as good as any other.</param>
    public static void Draw(Renderer renderer, Localizer text, Team team, bool showStrength)
    {
        DrawShirt(renderer, new Vector2(176f, 566f), team.FirstKit);
        DrawShirt(renderer, new Vector2(246f, 566f), team.SecondKit);
        renderer.DrawText(renderer.UiFont, $"{team.Initials}  ·  {text.Get($"country.{team.Country}")}", new Vector2(718f, 504f), renderer.Theme.Accent, TextAlign.Center, 0.72f);
        if (showStrength)
        {
            // Under the shirts, the number and a bar.
            renderer.FillRect(136f, 630f, 150f, 8f, renderer.Theme.TextDim * 0.35f);
            renderer.FillRect(136f, 630f, 150f * team.Strength / TeamStrength.Max, 10f, renderer.Theme.Accent);
            renderer.DrawText(renderer.UiFont, $"{text.Get("editor.strength")} {team.Strength}", new Vector2(136f, 609f), renderer.Theme.Accent, TextAlign.Left, 0.56f);
        }

        renderer.DrawWrapped(renderer.UiFont, text.Get($"team.{team.Tag}.about"), 718f, 536f, 850f, renderer.Theme.Text, 0.58f);
    }

    /// <summary>A shirt with its shorts.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Middle of the drawing.</param>
    /// <param name="kit">Color.</param>
    public static void DrawShirt(Renderer renderer, Vector2 center, KitColor kit)
    {
        var paint = KitPaint.Of(kit);
        var edge = new Color(120, 126, 140);
        renderer.FillRotatedRect(center + new Vector2(-19f, -12f), 20f, 16f, edge, -0.6f);
        renderer.FillRotatedRect(center + new Vector2(19f, -12f), 20f, 16f, edge, 0.6f);
        renderer.FillRect(center.X - 18f, center.Y - 24f, 36f, 64f, edge);
        renderer.FillRotatedRect(center + new Vector2(-18f, -12f), 17f, 12f, paint, -0.6f);
        renderer.FillRotatedRect(center + new Vector2(18f, -12f), 17f, 12f, paint, 0.6f);
        renderer.FillRect(center.X - 16f, center.Y - 22f, 32f, 38f, paint);
        renderer.FillRect(center.X - 16f, center.Y + 19f, 32f, 19f, paint);
    }
}
