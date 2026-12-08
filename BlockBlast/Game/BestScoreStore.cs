using System.IO;

namespace BlockBlast.Game;

/// <summary>Keeps the best score in a small file under %LocalAppData%\BlockBlast.</summary>
public static class BestScoreStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BlockBlast",
        "best-score.txt");

    public static int Load()
    {
        try
        {
            return File.Exists(FilePath) && int.TryParse(File.ReadAllText(FilePath), out int best) ? best : 0;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
    }

    public static void Save(int best)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, best.ToString());
        }
        catch (IOException)
        {
            // Losing the best score is not worth crashing the game over.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
