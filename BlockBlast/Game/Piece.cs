namespace BlockBlast.Game;

public readonly record struct Cell(int Row, int Column);

public sealed class Piece
{
    private Piece(IReadOnlyList<Cell> cells, int rows, int columns, int colorIndex)
    {
        Cells = cells;
        Rows = rows;
        Columns = columns;
        ColorIndex = colorIndex;
    }

    public IReadOnlyList<Cell> Cells { get; }
    public int Rows { get; }
    public int Columns { get; }
    public int ColorIndex { get; }

    /// <summary>
    /// Builds a piece from a pattern such as "XX/X." where rows are separated
    /// by '/' and 'X' marks a filled cell.
    /// </summary>
    public static Piece Parse(string pattern, int colorIndex)
    {
        var lines = pattern.Split('/');
        var cells = new List<Cell>();

        for (int row = 0; row < lines.Length; row++)
            for (int column = 0; column < lines[row].Length; column++)
                if (lines[row][column] == 'X')
                    cells.Add(new Cell(row, column));

        return new Piece(cells, lines.Length, lines.Max(l => l.Length), colorIndex);
    }
}
