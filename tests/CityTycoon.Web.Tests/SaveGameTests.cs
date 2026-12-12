using CityTycoon.AI;
using CityTycoon.Engine;
using CityTycoon.Engine.State;
using CityTycoon.Web.Services;

namespace CityTycoon.Web.Tests;

/// <summary>Save files (Phase 9), with the audit fixes: bots' random numbers are kept, and old saves explain themselves.</summary>
public class SaveGameTests
{
    private static string GameJson() => GameStateSerializer.ToJson(GameEngine.NewGame(new GameSetup
    {
        Players = [new("A"), new("B")],
        Seed = 7,
    }).State);

    [Fact]
    public void ASave_KeepsEachBotsRandomPosition()
    {
        var save = new SavedGame(SavedGame.CurrentVersion, "now", new() { [0] = SeatKind.Human, [1] = SeatKind.HardBot }, [], GameJson(),
            BotRandom: new() { [1] = 123456789UL });

        var loaded = SavedGame.FromJson(save.ToJson());

        Assert.Equal(123456789UL, loaded.BotRandom![1]);
    }

    [Fact]
    public void ABotGivenItsSavedPosition_MakesTheSameChoicesAsBefore()
    {
        var first = new HardBot(5);
        var second = new HardBot(5);
        second.RestoreRandomPosition(first.RandomPosition);
        Assert.Equal(first.RandomPosition, second.RandomPosition);
        Assert.Equal(first.Personality, second.Personality);
    }

    [Fact]
    public void AnOlderSave_WhoseGameCantBeRead_SaysItIsFromAnOlderVersion()
    {
        var save = new SavedGame(1, "then", new() { [0] = SeatKind.Human }, [], "{\"stack\":[{\"$type\":\"NoSuchStep\"}]}");

        var error = Assert.Throws<InvalidDataException>(() => SavedGame.FromJson(save.ToJson()));

        Assert.Contains("older version", error.Message);
    }

    [Fact]
    public void ASaveFromANewerGame_IsRefused()
    {
        var save = new SavedGame(SavedGame.CurrentVersion + 1, "later", new() { [0] = SeatKind.Human }, [], GameJson());
        var error = Assert.Throws<InvalidDataException>(() => SavedGame.FromJson(save.ToJson()));
        Assert.Contains("newer version", error.Message);
    }

    [Fact]
    public void AnOlderSave_ThatStillReads_Loads()
    {
        var save = new SavedGame(1, "then", new() { [0] = SeatKind.Human }, [], GameJson());
        Assert.Null(SavedGame.FromJson(save.ToJson()).BotRandom);
    }
}
