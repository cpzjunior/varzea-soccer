using Microsoft.Xna.Framework;

namespace VarzeaSoccer.Input;

/// <summary>One finger on the screen.</summary>
/// <param name="Id">Identifies the finger while it stays down.</param>
/// <param name="Started">True only in the frame in which the finger landed.</param>
/// <param name="Position">Position on the virtual screen.</param>
public readonly record struct TouchPoint(int Id, bool Started, Vector2 Position);
