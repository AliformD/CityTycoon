using System.Text.Json.Nodes;
using CityTycoon.Engine.Actions;
using CityTycoon.Engine.Hosting;
using CityTycoon.Engine.State;
using CityTycoon.Engine.Tests.Helpers;
using CityTycoon.Engine.Views;

namespace CityTycoon.Engine.Tests.AuditFixes;

/// <summary>
/// Fixes from the December 2026 code audit: the engine tells the screen the facts it used to guess,
/// a person's refused answer is asked again instead of stopping the game, and Classic games have a
/// safety limit (decision #168).
/// </summary>
public class AuditFixTests
{
    /// <summary>The real auction rules from rules.json (last piece silent and pay in full), with the old money.</summary>
    private static TestGame RealAuctions(int players = 3, Dictionary<string, JsonNode?>? changes = null)
    {
        var all = new Dictionary<string, JsonNode?> { ["startingCash"] = 1500, ["goSalary"] = 200, ["catchUpBonus"] = 100, ["voteContracts"] = false };
        foreach (var (name, value) in changes ?? [])
            all[name] = value;
        return new TestGame(players: players, content: TestContent.With(all));
    }

    [Fact]
    public void ALandingAuctionForTheLastPiece_SaysWhyItIsPayInFull()
    {
        var game = RealAuctions();
        game.Give(1, "market-street");
        game.Give(2, "fountain-square");
        game.RollOnto(0, "baker-street");

        Assert.All(game.Engine.GetPendingDecisions(), d => Assert.Contains("last unsold piece", d.PayInFullReason));
    }

    [Fact]
    public void ABankruptcyAuctionForTheLastPiece_AllowsDownPayments_AndSaysNothingAboutPayInFull()
    {
        // Player 0 goes broke to the bank with Baker Street, the last piece of a set the others share.
        var game = RealAuctions();
        game.Give(0, "baker-street");
        game.Give(1, "market-street");
        game.Give(2, "fountain-square");
        foreach (PlayerState p in game.State.Players)
            p.GoPasses = 1;
        game.Player(0).Cash = 10;
        game.Player(0).Loans = 2;
        game.RollOnto(0, "income-tax");

        Assert.True(game.Player(0).IsBankrupt);
        var asked = game.Engine.GetPendingDecisions();
        Assert.NotEmpty(asked);
        Assert.All(asked, d => Assert.Equal("baker-street", d.PropertyId));
        Assert.All(asked, d => Assert.Null(d.PayInFullReason));
        Assert.All(asked, d => Assert.True(d.MaxDownPaymentBid > 0));
    }

    [Fact]
    public void AnOpenAuction_SaysItIsPayInFull()
    {
        var game = new TestGame(players: 3);
        game.Give(1, "market-street");
        game.RollOnto(0, "baker-street");

        var decision = game.DecisionFor(0)!;
        Assert.True(decision.OpenAuction);
        Assert.Equal("Open auctions are pay in full: no down payments.", decision.PayInFullReason);
    }

    [Fact]
    public void ACounterOffer_CarriesItsReasonOnTheQuestion()
    {
        var game = new TestGame();
        game.Give(1, "market-street");
        game.Do(0, new ProposeTrade(new TradeOffer(0, 1, 100, 0, [], ["market-street"])));
        Assert.Null(game.DecisionFor(1)!.Why);

        game.Do(1, new CounterTrade(new TradeOffer(1, 0, 0, 250, ["market-street"], []), "I need more for it."));

        Assert.Equal("I need more for it.", game.DecisionFor(0)!.Why);
    }

    [Fact]
    public void AClassicGame_EndsAtItsSafetyLimit_WithTheHighestNetWorthWinning()
    {
        var game = new TestGame(players: 2, mode: GameMode.Classic, content: TestContent.With(new() { ["classicRoundLimit"] = 2 }));
        game.Give(1, "platinum-row");
        game.SkipTurn(0); game.SkipTurn(1);
        Assert.False(game.State.IsOver);
        game.SkipTurn(0); game.SkipTurn(1);

        Assert.True(game.State.IsOver);
        Assert.Equal([1], game.State.Result!.WinnerIds);
        Assert.Contains("safety limit", game.State.Result.Reason);
    }

    [Fact]
    public void AClassicGame_WithNoLimit_KeepsGoing()
    {
        var game = new TestGame(players: 2, mode: GameMode.Classic, content: TestContent.With(new() { ["classicRoundLimit"] = 0 }));
        for (int round = 0; round < 3; round++)
        {
            game.SkipTurn(0);
            game.SkipTurn(1);
        }
        Assert.False(game.State.IsOver);
    }

    [Fact]
    public async Task APersonsRefusedAnswer_IsAskedAgain_InsteadOfStoppingTheGame()
    {
        var game = new TestGame();
        game.Dice.Add(2, 3);
        var person = new FumblingPerson();
        var host = new GameHost(game.Engine, new Dictionary<int, IPlayerController> { [0] = person, [1] = person });

        await host.StepAsync();   // the first answer is refused: no exception
        Assert.Single(person.Refusals);
        Assert.False(game.State.IsOver);

        int logBefore = game.State.Log.Count;
        await host.StepAsync();   // asked again, and this time it answers properly
        Assert.True(game.State.Log.Count > logBefore);
    }

    [Fact]
    public async Task ABotsRefusedAnswer_StillStopsTheGame_BecauseItIsABug()
    {
        var game = new TestGame();
        var bot = new BrokenBot();
        var host = new GameHost(game.Engine, new Dictionary<int, IPlayerController> { [0] = bot, [1] = bot });
        await Assert.ThrowsAsync<InvalidOperationException>(host.StepAsync);
    }

    /// <summary>A person who clicks something the rules don't allow once, then answers properly.</summary>
    private sealed class FumblingPerson : IPlayerController, IAnswerRefusals
    {
        public List<string> Refusals { get; } = [];
        private bool fumbled;

        public Task<GameAction> DecideAsync(PlayerView view, PendingDecision decision, IReadOnlyList<GameAction> legalActions)
        {
            if (!fumbled)
            {
                fumbled = true;
                return Task.FromResult<GameAction>(new PayBail());   // not in Jail: refused
            }
            return Task.FromResult(legalActions[0]);
        }

        public void AnswerRefused(PendingDecision decision, GameAction action, string reason) => Refusals.Add(reason);
    }

    /// <summary>A bot that always answers something illegal.</summary>
    private sealed class BrokenBot : IPlayerController
    {
        public Task<GameAction> DecideAsync(PlayerView view, PendingDecision decision, IReadOnlyList<GameAction> legalActions) =>
            Task.FromResult<GameAction>(new PayBail());
    }
}
