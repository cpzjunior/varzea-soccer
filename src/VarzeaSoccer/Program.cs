// Entry point. "using var" disposes the game (and its GPU/audio resources) when the window closes.
using var game = new VarzeaSoccer.VarzeaGame(new VarzeaSoccer.Platform.DesktopPlatform());
game.Run();
