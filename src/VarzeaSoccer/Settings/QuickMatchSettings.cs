using System;
using System.Linq;
using VarzeaSoccer.Core;
using VarzeaSoccer.Core.Ai;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Core.Teams;

namespace VarzeaSoccer.Settings;

/// <summary>Skill of the rival team.</summary>
public enum Difficulty
{
    /// <summary>See <see cref="CpuProfile.Rookie"/>.</summary>
    Rookie,

    /// <summary>See <see cref="CpuProfile.Regular"/>.</summary>
    Regular,

    /// <summary>See <see cref="CpuProfile.Legend"/>.</summary>
    Legend,
}

/// <summary>Choices of the quick match screen, remembered between sessions.</summary>
public sealed class QuickMatchSettings
{
    /// <summary>Lengths of a half offered in the menu, in seconds.</summary>
    public static readonly int[] HalfOptions = { 60, 90, 120, 180 };

    /// <summary>Tag of the player's team.</summary>
    public string MyTeam { get; set; } = "TAP";

    /// <summary>Tag of the rival team.</summary>
    public string RivalTeam { get; set; } = "LEC";

    /// <summary>True if the player's team is the home team, which never changes its shirt.</summary>
    public bool AtHome { get; set; } = true;

    /// <summary>Players per team, goalkeeper included.</summary>
    public int PlayersPerSide { get; set; } = MatchRules.Default.PlayersPerSide;

    /// <summary>Length of each half, in seconds.</summary>
    public int HalfSeconds { get; set; } = (int)MatchRules.Default.HalfSeconds;

    /// <summary>Ground of the match.</summary>
    public PitchId Ground { get; set; } = PitchId.Dirt;

    /// <summary>How often something absurd happens.</summary>
    public ChaosLevel Chaos { get; set; } = ChaosLevel.Raiz;

    /// <summary>Skill of the rival.</summary>
    public Difficulty Difficulty { get; set; } = Difficulty.Rookie;

    /// <summary>Turns the menu choices into match rules.</summary>
    public MatchRules ToRules() => MatchRules.Default with
    {
        PlayersPerSide = PlayersPerSide,
        HalfSeconds = HalfSeconds,
        Chaos = Chaos,
        Pitch = Pitch.Of(Ground),
    };

    /// <summary>How the rival plays.</summary>
    public CpuProfile RivalProfile() => Difficulty switch
    {
        Difficulty.Rookie => CpuProfile.Rookie,
        Difficulty.Legend => CpuProfile.Legend,
        _ => CpuProfile.Regular,
    };

    /// <summary>How the player's teammates play: never worse than a Sunday regular.</summary>
    public CpuProfile MateProfile() => Difficulty == Difficulty.Legend ? CpuProfile.Legend : CpuProfile.Regular;

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        MyTeam = (TeamCatalog.Find(MyTeam) ?? TeamCatalog.All[0]).Tag;
        if (TeamCatalog.Find(RivalTeam) is null || RivalTeam == MyTeam)
        {
            RivalTeam = TeamCatalog.All.First(team => team.Tag != MyTeam).Tag;
        }

        PlayersPerSide = Math.Clamp(PlayersPerSide, MatchRules.MinPlayers, MatchRules.MaxPlayers);
        HalfSeconds = HalfOptions.Contains(HalfSeconds) ? HalfSeconds : (int)MatchRules.Default.HalfSeconds;
        Ground = Enum.IsDefined(Ground) ? Ground : PitchId.Dirt;
        Chaos = Enum.IsDefined(Chaos) ? Chaos : ChaosLevel.Raiz;
        Difficulty = Enum.IsDefined(Difficulty) ? Difficulty : Difficulty.Rookie;
    }
}
