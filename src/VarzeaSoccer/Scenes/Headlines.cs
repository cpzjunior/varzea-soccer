using System;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Scenes;

/// <summary>What the newspaper may write about. Each value has its lines in every language: <c>headline.X.0</c> and so on.</summary>
public enum HeadlineKind
{
    /// <summary>The player won.</summary>
    Won,

    /// <summary>The player lost.</summary>
    Lost,

    /// <summary>Nobody won.</summary>
    Draw,

    /// <summary>Won by three goals or more.</summary>
    BigWin,

    /// <summary>Lost by three goals or more.</summary>
    BigLoss,

    /// <summary>Nobody scored.</summary>
    Goalless,

    /// <summary>Won with a golden goal.</summary>
    GoldenWon,

    /// <summary>Lost to a golden goal.</summary>
    GoldenLost,

    /// <summary>Won on penalties.</summary>
    PenaltiesWon,

    /// <summary>Lost on penalties.</summary>
    PenaltiesLost,

    /// <summary>Beat a much better team.</summary>
    UpsetWon,

    /// <summary>Lost to a much worse team.</summary>
    UpsetLost,

    /// <summary>Won a championship.</summary>
    Title,

    /// <summary>A match in the pasture, whatever the result.</summary>
    Pasture,

    /// <summary>A match in the cage.</summary>
    Cage,

    /// <summary>A match on the flooded field.</summary>
    Flood,

    /// <summary>A match on concrete.</summary>
    Concrete,

    /// <summary>A match in the abandoned stadium.</summary>
    Ruin,
}

/// <summary>What the newspaper knows about a match.</summary>
/// <param name="Difference">Goals of the player minus the ones of the rival; penalties decide a draw.</param>
/// <param name="IsGoalless">True for 0-0.</param>
/// <param name="IsGolden">True if a golden goal decided it.</param>
/// <param name="HadPenalties">True if a shootout decided it.</param>
/// <param name="StrengthGap">Strength of the player's team minus the rival's.</param>
/// <param name="IsTitle">True if it was worth a championship.</param>
/// <param name="Ground">Where it was.</param>
public readonly record struct MatchNews(int Difference, bool IsGoalless, bool IsGolden, bool HadPenalties, int StrengthGap, bool IsTitle, PitchId Ground);

/// <summary>The editor of the newspaper: decides what the story is.</summary>
public static class Headlines
{
    private const int BigDifference = 3;

    /// <summary>Lines of a kind.</summary>
    /// <param name="kind">The kind.</param>
    public static int LinesOf(HeadlineKind kind) => kind switch
    {
        HeadlineKind.Won or HeadlineKind.Lost or HeadlineKind.Draw => 12,
        HeadlineKind.BigWin or HeadlineKind.BigLoss or HeadlineKind.Goalless or HeadlineKind.Title => 4,
        >= HeadlineKind.Pasture => 2,
        _ => 3,
    };

    /// <summary>
    /// Chooses the story. A title is always the story. Anything else out of the ordinary is, more
    /// often than not; if it always were, a team that wins big would read the same four lines.
    /// </summary>
    /// <param name="news">What happened.</param>
    /// <param name="random">The mood of the editor.</param>
    public static HeadlineKind Choose(MatchNews news, Random random)
    {
        if (news.IsTitle)
        {
            return HeadlineKind.Title;
        }

        if (Special(news) is { } special && random.NextDouble() < 0.6)
        {
            return special;
        }

        if (OfGround(news.Ground) is { } ground && random.NextDouble() < 0.25)
        {
            return ground;
        }

        return news.Difference > 0 ? HeadlineKind.Won : news.Difference < 0 ? HeadlineKind.Lost : HeadlineKind.Draw;
    }

    /// <summary>The most unusual thing about a match, or null.</summary>
    private static HeadlineKind? Special(MatchNews news)
    {
        var won = news.Difference > 0;
        return news switch
        {
            { HadPenalties: true } => won ? HeadlineKind.PenaltiesWon : HeadlineKind.PenaltiesLost,
            { IsGolden: true } => won ? HeadlineKind.GoldenWon : HeadlineKind.GoldenLost,
            { Difference: 0 } => news.IsGoalless ? HeadlineKind.Goalless : null,
            _ when won && news.StrengthGap <= -TeamStrength.FavoriteGap => HeadlineKind.UpsetWon,
            _ when !won && news.StrengthGap >= TeamStrength.FavoriteGap => HeadlineKind.UpsetLost,
            { Difference: >= BigDifference } => HeadlineKind.BigWin,
            { Difference: <= -BigDifference } => HeadlineKind.BigLoss,
            _ => null,
        };
    }

    private static HeadlineKind? OfGround(PitchId ground) => ground switch
    {
        PitchId.Pasture => HeadlineKind.Pasture,
        PitchId.Cage => HeadlineKind.Cage,
        PitchId.Flood => HeadlineKind.Flood,
        PitchId.Concrete => HeadlineKind.Concrete,
        PitchId.Ruin => HeadlineKind.Ruin,
        _ => null,
    };
}
