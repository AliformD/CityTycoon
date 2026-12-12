using System.Text.Json;
using System.Text.Json.Serialization;
using CityTycoon.AI;
using CityTycoon.Engine.State;

namespace CityTycoon.Web.Services;

/// <summary>
/// A save file (Phase 9): the whole game state as JSON, plus who is a person and who is a bot.
/// The game state alone is enough to carry on exactly where it stopped, because the random
/// generator's position is part of it.
/// <see cref="Notes"/> holds each bot's private notebook (decision #150), so the game log download
/// still has the bots' thinking after a game is loaded. Older saves have none, which is fine.
/// <see cref="BotRandom"/> holds where each bot's own random number generator had got to, so bots carry on
/// exactly as if the game had never been saved. Older saves have none: those bots just start fresh.
/// A save holds the whole game, secrets included (hidden tiles, everyone's cards). That's fine for play on one
/// device; an online version would keep saves on the server and never send them to players.
/// </summary>
public sealed record SavedGame(int Version, string SavedAt, Dictionary<int, SeatKind> Seats, List<int> AutoPassReactions, string State,
    Dictionary<int, List<BotNote>>? Notes = null, Dictionary<int, ulong>? BotRandom = null)
{
    /// <summary>
    /// Goes up by one whenever saves change in a way older games can't read.
    /// 2: bots' random number positions (<see cref="BotRandom"/>) are saved.
    /// </summary>
    public const int CurrentVersion = 2;

    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Reads a save file. Throws <see cref="InvalidDataException"/> with a plain message if it isn't one of ours.</summary>
    public static SavedGame FromJson(string json)
    {
        try
        {
            var save = JsonSerializer.Deserialize<SavedGame>(json, Options);
            if (save == null || string.IsNullOrEmpty(save.State))
                throw new InvalidDataException("That file doesn't look like a City Tycoon save.");
            if (save.Version > CurrentVersion)
                throw new InvalidDataException("That save is from a newer version of the game.");
            try
            {
                GameStateSerializer.FromJson(save.State);   // make sure the game inside can be read
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
            {
                // The wrapper read fine but the game inside didn't: the game's rules changed since it was saved.
                throw new InvalidDataException(save.Version < CurrentVersion
                    ? $"That save is from an older version of the game (save version {save.Version}, this game reads {CurrentVersion}) and can't be loaded any more."
                    : "The game inside that save couldn't be read. It may be from an older version of the game.");
            }
            return save;
        }
        catch (JsonException)
        {
            throw new InvalidDataException("That file doesn't look like a City Tycoon save.");
        }
    }

    /// <summary>A one-line description for the "continue" button, like "Round 12 of 30, 4 players".</summary>
    public string Describe()
    {
        var state = GameStateSerializer.FromJson(State);
        string rounds = state.Settings.Mode == GameMode.Timed ? $"Round {state.Round} of {state.Settings.MaxRounds}" : $"Round {state.Round}";
        return $"{rounds}, {state.Players.Count} players ({string.Join(", ", state.Players.Select(p => p.Name))}), saved {SavedAt}";
    }
}
