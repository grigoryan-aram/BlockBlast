# Block Blast

A Block Blast–style puzzle game for Windows, built with WPF and .NET 10.

## How to play

- Drag one of the three pieces from the tray onto the 8×8 board.
- Fill a whole row or column to clear it.
- When all three pieces are used, you get a new set.
- The game ends when none of the remaining pieces fit.

## Scoring

- 1 point for each block you place.
- Clearing lines gives `10 × lines² × combo` bonus points, so clearing several lines at once pays off.
- Clearing lines on consecutive moves builds a combo. It survives up to two moves without a clear.
- Your best score is saved in `%LocalAppData%\BlockBlast`.

## Run it

```bash
dotnet run --project BlockBlast
```

## Project layout

- `BlockBlast/Game` – the game rules (board, pieces, scoring), with no UI code.
- `BlockBlast/MainWindow.xaml(.cs)` – the board, the piece tray, drag and drop, and effects.
