namespace BlockBlast.Game;

public static class PieceCatalog
{
    private static readonly string[] Shapes =
    [
        // Single, lines
        "X",
        "XX", "X/X",
        "XXX", "X/X/X",
        "XXXX", "X/X/X/X",
        "XXXXX", "X/X/X/X/X",

        // Squares and rectangles
        "XX/XX",
        "XXX/XXX/XXX",
        "XXX/XXX", "XX/XX/XX",

        // Small corners
        "XX/X.", "XX/.X", "X./XX", ".X/XX",

        // L shapes
        "X../XXX", "..X/XXX", "XXX/X..", "XXX/..X",
        "X./X./XX", ".X/.X/XX", "XX/X./X.", "XX/.X/.X",

        // Big corners
        "XXX/X../X..", "XXX/..X/..X", "X../X../XXX", "..X/..X/XXX",

        // T shapes
        "XXX/.X.", ".X./XXX", "X./XX/X.", ".X/XX/.X",

        // S and Z shapes
        "XX./.XX", ".XX/XX.", "X./XX/.X", ".X/XX/X.",
    ];

    public static Piece Random(Random random, int colorCount) =>
        Piece.Parse(Shapes[random.Next(Shapes.Length)], random.Next(colorCount));
}
