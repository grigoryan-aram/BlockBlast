namespace BlockBlast.Game;

public sealed record PlacementResult(int Points, int LinesCleared, IReadOnlyList<Cell> ClearedCells, int Combo);

/// <summary>
/// The rules of the game, with no UI dependencies: an 8x8 board, a tray of
/// three pieces, line clearing, scoring and game over detection.
/// </summary>
public sealed class GameEngine
{
    public const int Size = 8;
    public const int TraySize = 3;
    public const int ColorCount = 7;

    // A combo survives this many placements in a row that clear nothing.
    private const int ComboGraceMoves = 3;
    private const int TrayAttempts = 20;

    private readonly int[,] _cells = new int[Size, Size]; // 0 = empty, otherwise color index + 1
    private readonly Piece?[] _tray = new Piece?[TraySize];
    private readonly Random _random;
    private int _movesSinceClear;

    public GameEngine(Random? random = null)
    {
        _random = random ?? new Random();
        NewGame();
    }

    public int Score { get; private set; }
    public int Combo { get; private set; }
    public bool IsGameOver { get; private set; }

    public void NewGame()
    {
        Array.Clear(_cells);
        Score = 0;
        Combo = 0;
        _movesSinceClear = 0;
        IsGameOver = false;
        RefillTray();
    }

    public int? ColorAt(int row, int column) =>
        _cells[row, column] == 0 ? null : _cells[row, column] - 1;

    public Piece? GetTrayPiece(int slot) => _tray[slot];

    public bool CanPlace(Piece piece, int row, int column)
    {
        foreach (var cell in piece.Cells)
        {
            int r = row + cell.Row, c = column + cell.Column;
            if (r is < 0 or >= Size || c is < 0 or >= Size || _cells[r, c] != 0)
                return false;
        }
        return true;
    }

    public bool CanPlaceAnywhere(Piece piece)
    {
        for (int row = 0; row <= Size - piece.Rows; row++)
            for (int column = 0; column <= Size - piece.Columns; column++)
                if (CanPlace(piece, row, column))
                    return true;
        return false;
    }

    /// <summary>The cells that would be cleared if the piece were placed here.</summary>
    public IReadOnlyList<Cell> GetCellsClearedBy(Piece piece, int row, int column)
    {
        if (!CanPlace(piece, row, column))
            return [];

        var filled = new bool[Size, Size];
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                filled[r, c] = _cells[r, c] != 0;
        foreach (var cell in piece.Cells)
            filled[row + cell.Row, column + cell.Column] = true;

        return FindClearedCells(filled);
    }

    public PlacementResult? TryPlace(int slot, int row, int column)
    {
        var piece = _tray[slot];
        if (IsGameOver || piece is null || !CanPlace(piece, row, column))
            return null;

        foreach (var cell in piece.Cells)
            _cells[row + cell.Row, column + cell.Column] = piece.ColorIndex + 1;
        _tray[slot] = null;

        var filled = new bool[Size, Size];
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                filled[r, c] = _cells[r, c] != 0;

        var cleared = FindClearedCells(filled, out int lines);
        foreach (var cell in cleared)
            _cells[cell.Row, cell.Column] = 0;

        int points = piece.Cells.Count;
        if (lines > 0)
        {
            Combo++;
            _movesSinceClear = 0;
            points += 10 * lines * lines * Combo;
        }
        else if (++_movesSinceClear >= ComboGraceMoves)
        {
            Combo = 0;
        }
        Score += points;

        if (_tray.All(p => p is null))
            RefillTray();

        IsGameOver = !_tray.Any(p => p is not null && CanPlaceAnywhere(p));
        return new PlacementResult(points, lines, cleared, Combo);
    }

    private void RefillTray()
    {
        // Prefer a tray where at least one piece fits, so a new set is never dead on arrival.
        for (int attempt = 0; attempt < TrayAttempts; attempt++)
        {
            for (int slot = 0; slot < TraySize; slot++)
                _tray[slot] = PieceCatalog.Random(_random, ColorCount);

            if (_tray.Any(p => CanPlaceAnywhere(p!)))
                return;
        }
    }

    private static List<Cell> FindClearedCells(bool[,] filled) => FindClearedCells(filled, out _);

    private static List<Cell> FindClearedCells(bool[,] filled, out int lines)
    {
        var cleared = new HashSet<Cell>();
        lines = 0;

        for (int r = 0; r < Size; r++)
        {
            if (Enumerable.Range(0, Size).All(c => filled[r, c]))
            {
                lines++;
                for (int c = 0; c < Size; c++)
                    cleared.Add(new Cell(r, c));
            }
        }

        for (int c = 0; c < Size; c++)
        {
            if (Enumerable.Range(0, Size).All(r => filled[r, c]))
            {
                lines++;
                for (int r = 0; r < Size; r++)
                    cleared.Add(new Cell(r, c));
            }
        }

        return [.. cleared];
    }
}
