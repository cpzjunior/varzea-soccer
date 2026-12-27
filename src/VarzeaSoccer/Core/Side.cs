namespace VarzeaSoccer.Core;

/// <summary>Half of the pitch a team defends. The human always defends the left one.</summary>
public enum Side
{
    /// <summary>Defends the goal at X = 0 and attacks to the right.</summary>
    Left,

    /// <summary>Defends the goal at the far end and attacks to the left.</summary>
    Right,
}

/// <summary>Helpers for <see cref="Side"/>.</summary>
public static class SideExtensions
{
    /// <summary>The other team.</summary>
    /// <param name="side">One team.</param>
    public static Side Opponent(this Side side) => side == Side.Left ? Side.Right : Side.Left;

    /// <summary>Horizontal direction of the attack: 1 to the right, -1 to the left.</summary>
    /// <param name="side">The team.</param>
    public static float Attack(this Side side) => side == Side.Left ? 1f : -1f;
}
