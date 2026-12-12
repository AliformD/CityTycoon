using CityTycoon.Engine.Events;
using CityTycoon.Engine.Ordinances;
using CityTycoon.Engine.Rules;
using CityTycoon.Engine.State;

namespace CityTycoon.Engine.Steps;

/// <summary>
/// The bottom of the stack for the whole game. Each time it runs, it starts
/// the next player's turn, runs the end-of-round checks when a round finishes,
/// and ends the game when the time comes (Sections 7.1 and 16).
/// </summary>
public sealed class GameStep : Step
{
    /// <summary>False until the very first turn has been started.</summary>
    public bool Started { get; set; }

    /// <summary>True once this round's end-of-round work (timers, City Council) has been started, so coming back after a Council session doesn't repeat it.</summary>
    public bool RoundEndHandled { get; set; }

    public override StepResult Run(EngineContext ctx)
    {
        GameState state = ctx.State;
        if (state.IsOver)
            return StepResult.Done;

        if (!Started)
        {
            Started = true;
            return StartTurn(ctx);
        }

        // If we get here, a turn has just finished.
        if (state.ActivePlayers.Count() <= 1)
        {
            EndGame(ctx, "Only one player is left.");
            return StepResult.Done;
        }

        int current = state.ActivePlayerIndex;
        int next = NextActiveIndex(state, current);

        // Going back to an earlier seat means everyone has had a turn: the round is over.
        if (next <= current)
        {
            if (!RoundEndHandled)
            {
                RoundEndHandled = true;
                ctx.Emit(new RoundEnded(state.Round));
                OrdinanceRules.EndOfRound(ctx);

                // A Regular City Council session at the end of every Nth round (Section 11.1), unless
                // this is the last round of a Timed game, where nothing would be left for it to change.
                bool lastRound = IsLastRound(ctx);
                if (!lastRound && state.Round % ctx.Rules.CouncilEveryNRounds == 0)
                {
                    ctx.Push(new CouncilStep());
                    return StepResult.Continue;
                }
            }
            RoundEndHandled = false;
            if (state.Settings.Mode == GameMode.Timed && state.Round >= state.Settings.MaxRounds)
            {
                EndGame(ctx, $"The {state.Settings.MaxRounds}-round limit was reached.");
                return StepResult.Done;
            }
            if (IsClassicLimit(ctx))
            {
                // A safety net (decision #168): two players can hold pieces of each other's color groups,
                // never trade and never go broke, so a Classic game could otherwise go on forever.
                EndGame(ctx, $"The Classic game reached its {ctx.Rules.ClassicRoundLimit}-round safety limit, so the highest net worth wins.");
                return StepResult.Done;
            }
            state.Round++;
        }

        state.ActivePlayerIndex = next;
        return StartTurn(ctx);
    }

    /// <summary>True in the round a game will end after: the last round of a Timed game, or a Classic game's safety limit.</summary>
    private static bool IsLastRound(EngineContext ctx) =>
        (ctx.State.Settings.Mode == GameMode.Timed && ctx.State.Round >= ctx.State.Settings.MaxRounds) || IsClassicLimit(ctx);

    /// <summary>True when a Classic game has reached its round limit (0 in rules.json means no limit).</summary>
    private static bool IsClassicLimit(EngineContext ctx) =>
        ctx.State.Settings.Mode == GameMode.Classic && ctx.Rules.ClassicRoundLimit > 0 && ctx.State.Round >= ctx.Rules.ClassicRoundLimit;

    private static StepResult StartTurn(EngineContext ctx)
    {
        ctx.Push(new TurnStep { PlayerId = ctx.State.ActivePlayer.Id });
        return StepResult.Continue;
    }

    /// <summary>The next seat (wrapping around) whose player isn't bankrupt.</summary>
    private static int NextActiveIndex(GameState state, int current)
    {
        for (int offset = 1; offset <= state.Players.Count; offset++)
        {
            int index = (current + offset) % state.Players.Count;
            if (!state.Players[index].IsBankrupt)
                return index;
        }
        return current;
    }

    public static void EndGame(EngineContext ctx, string reason)
    {
        var standings = NetWorth.Standings(ctx.State, ctx.Content);
        var winners = standings.Where(s => s.Rank == 1 && !s.IsBankrupt).Select(s => s.PlayerId).ToList();
        ctx.State.Result = new GameResult { WinnerIds = winners, Reason = reason, Standings = standings };
        ctx.Emit(new GameEnded(winners, reason));
    }
}
