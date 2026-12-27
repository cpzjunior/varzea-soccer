using VarzeaSoccer.Core.Career;

namespace VarzeaSoccer.Settings;

/// <summary>The career and how its matches are played.</summary>
public sealed class CareerSave
{
    /// <summary>Team, reputation, titles and championship in progress.</summary>
    public CareerProgress Progress { get; set; } = new();

    /// <summary>Players and length of the matches. The level comes from the stage, and the chaos from the quick match.</summary>
    public QuickMatchSettings Match { get; set; } = new();

    /// <summary>Brings everything back into a valid state.</summary>
    public void Sanitize()
    {
        Progress ??= new CareerProgress();
        Progress.Sanitize();
        Match ??= new QuickMatchSettings();
        Match.Sanitize();
    }
}
