using System.Collections.Generic;
using System.Text.Json.Serialization;
using VarzeaSoccer.Rendering;

namespace VarzeaSoccer.Settings;

/// <summary>
/// JSON code generated at build time for the types the game reads and writes. The web and
/// Android builds remove unused code, and System.Text.Json's usual reflection does not
/// survive that. A new saved type needs a line here.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GameSettings))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(SpriteFile))]
[JsonSerializable(typeof(ChampionshipSave))]
[JsonSerializable(typeof(CareerSave))]
[JsonSerializable(typeof(TeamEdits))]
internal sealed partial class GameJson : JsonSerializerContext
{
}
