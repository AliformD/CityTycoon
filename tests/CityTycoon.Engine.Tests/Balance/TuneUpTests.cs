using CityTycoon.Engine.Actions;
using CityTycoon.Engine.Content;
using CityTycoon.Engine.Events;
using CityTycoon.Engine.Rules;
using CityTycoon.Engine.Tests.Helpers;

namespace CityTycoon.Engine.Tests.Balance;

/// <summary>
/// Decision #167: City Council every 6 rounds, a deck with more Rezone Up than Downzone,
/// bare lots charge twice their printed rent, and the Hustler's reroll costs a Momentum token.
/// </summary>
public class TuneUpTests
{
    [Fact]
    public void RulesJson_HasTheTuneUpNumbers()
    {
        RulesConfig rules = GameContent.Default.Rules;
        Assert.Equal(6, rules.CouncilEveryNRounds);
        Assert.Equal(2, rules.BareLotRentMultiplier);
        Assert.Equal(1, rules.HustlerRerollCost);
        Assert.Equal(4, GameContent.Default.Ordinance("rezone-up").Copies);
        Assert.Equal(1, GameContent.Default.Ordinance("downzone").Copies);
    }

    // ----- Bare-lot rent -----

    private static readonly GameContent Lots = TestContent.With(new() { ["bareLotRentMultiplier"] = 2 });

    [Fact]
    public void BareLot_ChargesTwiceItsPrintedRent()
    {
        var game = new TestGame(content: Lots);
        game.Give(0, "baker-street"); // printed rent $14, the owner doesn't hold all of Orange

        Assert.Equal(28, RentCalculator.Calculate(game.State, Lots, "baker-street", 7));
        Assert.Contains(RentCalculator.Explain(game.State, Lots, "baker-street", 7).Lines, l => l.Label.StartsWith("Bare lot rent"));
    }

    [Fact]
    public void WholeGroup_StillDoublesTheBareLotRent()
    {
        var game = new TestGame(content: Lots);
        game.Give(0, "market-street", "baker-street", "fountain-square");

        Assert.Equal(56, RentCalculator.Calculate(game.State, Lots, "baker-street", 7)); // $14 x 2 x 2
    }

    [Fact]
    public void Buildings_KeepTheirPrintedRent()
    {
        var game = new TestGame(content: Lots);
        game.Give(0, "market-street", "baker-street", "fountain-square");
        game.State.Properties["baker-street"].Level = 1;

        Assert.Equal(70, RentCalculator.Calculate(game.State, Lots, "baker-street", 7));
    }

    // ----- The Hustler's reroll costs a token -----

    private static readonly GameContent PaidReroll = TestContent.With(new()
    {
        ["hustlerRerollCost"] = 1,
        ["firstLapNoMomentum"] = false,
        ["firstLapFixedPrice"] = false,
    });

    private static TestGame Hustler(int momentum)
    {
        var game = new TestGame(2, characters: ["hustler", "lawyer"], content: PaidReroll);
        game.Player(0).Momentum = momentum;
        return game;
    }

    [Fact]
    public void Hustler_RerollSpendsAToken()
    {
        var game = Hustler(momentum: 2);
        game.PlaceBefore(0, "jail", 5);
        game.Dice.Add(3, 4);
        game.Do(0, new RollDice());
        Assert.Equal(DecisionKind.RerollMove, game.DecisionFor(0)!.Kind);

        game.Dice.Add(2);
        game.Do(0, new RerollDice(1));

        Assert.Equal(1, game.Player(0).Momentum);
        Assert.Contains(game.State.Log, e => e is MoveRerolled { PlayerId: 0, Cost: 1 });
    }

    [Fact]
    public void Hustler_WithoutATokenIsNotOffered_TheReroll()
    {
        var game = Hustler(momentum: 0);
        game.PlaceBefore(0, "jail", 7);
        game.Dice.Add(3, 4);
        game.Do(0, new RollDice());

        Assert.NotEqual(DecisionKind.RerollMove, game.DecisionFor(0)?.Kind);
        Assert.True(game.Engine.GetView(0).Me.MoveRerollReady); // still there once they have a token
    }

    [Fact]
    public void Hustler_KeepingTheRoll_CostsNothing()
    {
        var game = Hustler(momentum: 1);
        game.PlaceBefore(0, "jail", 7);
        game.Dice.Add(3, 4);
        game.Do(0, new RollDice());
        game.Do(0, new NoThanks());

        Assert.Equal(1, game.Player(0).Momentum);
    }
}
