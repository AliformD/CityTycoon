# City Tycoon

A virtual board game inspired by Monopoly, written in C#. The full rules and the build plan are in [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Current version: Beta Release 1.0 (v1.0.0-beta).** See [CHANGELOG.md](CHANGELOG.md) for what is in it and [docs/RELEASING.md](docs/RELEASING.md) for how releases are made.

## What you need

- **Visual Studio 2026** (the free Community edition is fine) with the **"ASP.NET and web development"** workload ticked in the Visual Studio Installer. That workload includes the .NET 10 SDK and everything Blazor needs.
- Or, without Visual Studio: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and any editor.

## Running it in Visual Studio

1. Open `CityTycoon.sln` (File > Open > Project/Solution).
2. In **Solution Explorer**, right-click the project you want to run and pick **Set as Startup Project**:
   - `CityTycoon.Web` opens the game in your browser.
   - `CityTycoon.Sim` runs bot-vs-bot games in a console window.
3. Press **F5** (run with the debugger) or **Ctrl+F5** (run without it).

## Playing

Run `CityTycoon.Web` and the game opens in your browser. On the **New game** screen, pick 2 to 6 players and make each one a **Human** or an **Easy bot**, choose how characters are handed out (**Pick**, **Random** or **None**), then press **Start game**.

- Click the big buttons in the middle of the board to roll, bid and end your turn.
- Click any space on the board to see its rent table.
- With two or more humans in **Hidden** mode, a "Pass to ..." screen covers the board whenever the device should go to someone else (and before each secret bid), so nobody sees another player's cards.
- Your Opportunity cards appear under the main buttons on your turn. Click **Play** (or **Play…** to pick a target).
- Reaction cards (Rent Strike, Insurance, Detour) ask you at the right moment. Tick **Auto-pass reactions** in your player panel if you never want to be asked.
- Click an owned property to see **Rent right now**, a line-by-line breakdown including any Government tile next door.
- Tick **Fast bots** to stop the short pause between bot moves.

Right now the game has movement, auctions, rent, taxes, Jail, scoring, buildings, mortgages, loans, trades, Momentum tokens (Nudge and Precision Roll), the Hospital, Casino, Stadium, City Park and Mall, every Opportunity and Event card, all 7 Government tiles, all 8 color perks, the railroad and utility bonuses, all 8 characters, and the City Council: sessions every 4th round, sealed votes with lobbying, and all 17 ordinances. You can also save and continue a game (in the browser or as a file), change the font, text size and animation settings, have rules and cards read aloud, and read a rules page at `/rules`. Bots come in Easy, Normal and Hard. Each move is replayed step by step (dice tumble, tokens walk, money floats, cards flip), with a Skip button and an animation speed setting. Online play and the other later phases are still to come (see Section 29 of the design doc).

## Running the tests in Visual Studio

Open **Test > Test Explorer** and click **Run All Tests** (the double green arrow). Every test should show a green tick.

## Running from a terminal (optional)

```bash
dotnet build                                  # build everything
dotnet test                                   # run every test
dotnet run --project src/CityTycoon.Web       # start the game, then open the address it prints
dotnet run --project src/CityTycoon.Sim       # run bot games (add --bots easy, random or mixed, and --characters none or random)
```

## How the folders fit together

| Folder | What's in it |
| --- | --- |
| `content/` | JSON files with every game number and all the game content (board, properties, cards). Change a number here, not in the code. |
| `src/CityTycoon.Engine/` | The rules engine: the "referee" of the game. No screens, no internet code. |
| `src/CityTycoon.AI/` | Computer (bot) players. |
| `src/CityTycoon.Sim/` | A console app that plays lots of bot games to check balance. |
| `src/CityTycoon.Web/` | The game you play in the browser (Blazor). |
| `tests/` | Automatic tests that check the rules work. |
| `docs/` | The design doc, a log of decisions, and an explanation of the architecture. |

[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains *why* it's split up this way.
