using BlockBlast.Game;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace BlockBlast;

public partial class MainWindow : Window
{
    private const double CellSize = 50;
    private const double Gap = 4;
    private const double Pitch = CellSize + Gap;
    private const double TrayCellSize = 24;
    private const double TrayPitch = TrayCellSize + 3;

    // The dragged piece floats this far above the cursor so the pointer doesn't hide it.
    private const double LiftOffset = 36;

    private static readonly TimeSpan SplashDuration = TimeSpan.FromSeconds(2.2);
    private static readonly TimeSpan SplashFadeOut = TimeSpan.FromMilliseconds(400);

    private static readonly Color[] PieceColors =
    [
        Color.FromRgb(0xE7, 0x4C, 0x3C), // red
        Color.FromRgb(0xF3, 0x9C, 0x12), // orange
        Color.FromRgb(0xF1, 0xC4, 0x0F), // yellow
        Color.FromRgb(0x2E, 0xCC, 0x71), // green
        Color.FromRgb(0x1A, 0xBC, 0x9C), // teal
        Color.FromRgb(0x34, 0x98, 0xDB), // blue
        Color.FromRgb(0x9B, 0x59, 0xB6), // purple
    ];

    private static readonly Brush[] FillBrushes = PieceColors.Select(c => Frozen(new SolidColorBrush(c))).ToArray();
    private static readonly Brush[] EdgeBrushes = PieceColors.Select(c => Frozen(new SolidColorBrush(Darken(c)))).ToArray();
    private static readonly Brush[] PreviewBrushes = PieceColors.Select(c => Frozen(new SolidColorBrush(c) { Opacity = 0.45 })).ToArray();
    private static readonly Brush EmptyBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x22, 0x31, 0x55)));

    private readonly GameEngine _engine = new();
    private readonly Rectangle[,] _boardCells = new Rectangle[GameEngine.Size, GameEngine.Size];
    private readonly Canvas[] _trayCanvases;
    private int _bestScore;
    private int _bestScoreAtStart;

    private int? _dragSlot;
    private Canvas? _ghost;
    private Cell? _dropTarget;

    // Kept as fields so the players aren't garbage collected while a sound is playing.
    private readonly MediaPlayer _introSound = new();
    private readonly MediaPlayer _clickSound = new();
    private readonly MediaPlayer _tuffaura67 = new();
    private readonly MediaPlayer _tuffAkashi = new();
    private readonly MediaPlayer _Hussphonk = new();
    private readonly MediaPlayer _NetanyahuTuff = new();
    private bool _splashClosing;

    public MainWindow()
    {
        InitializeComponent();
        _trayCanvases = [Tray0, Tray1, Tray2];
        _bestScore = _bestScoreAtStart = BestScoreStore.Load();
        BuildBoard();
        Refresh();

        // Open the click up front so the first pick-up doesn't wait for the file to load.
        OpenSound(_clickSound, "click.mp3");
        Loaded += (_, _) => PlayIntro();
    }

    private static bool OpenSound(MediaPlayer player, string fileName)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds", fileName);
        if (!System.IO.File.Exists(path))
            return false;

        player.Open(new Uri(path));
        return true;
    }

    private static void PlayFromStart(MediaPlayer player)
    {
        // Rewind first so quick repeated clicks each play the whole sound.
        player.Stop();
        player.Play();
    }

    private void PlayIntro()
    {
        if (OpenSound(_Hussphonk, "huss-huss-huss-phonk.mp3"))
            _Hussphonk.Play();

        // A row of blocks pops in one after another, one per piece color.
        for (int i = 0; i < FillBrushes.Length; i++)
        {
            var block = CreateBlock(30);
            Paint(block, FillBrushes[i], EdgeBrushes[i]);
            block.Margin = new Thickness(3);
            block.RenderTransformOrigin = new Point(0.5, 0.5);
            var scale = new ScaleTransform(0, 0);
            block.RenderTransform = scale;
            LogoBlocks.Children.Add(block);

            var pop = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300))
            {
                BeginTime = TimeSpan.FromMilliseconds(60 * i),
                EasingFunction = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut },
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
        }

        // The title zooms in with the whoosh.
        var zoom = new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(550))
        {
            BeginTime = TimeSpan.FromMilliseconds(150),
            EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut },
        };
        var textScale = (ScaleTransform)LogoText.RenderTransform;
        textScale.BeginAnimation(ScaleTransform.ScaleXProperty, zoom);
        textScale.BeginAnimation(ScaleTransform.ScaleYProperty, zoom);
        LogoText.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)) { BeginTime = TimeSpan.FromMilliseconds(150) });

        CloseSplash(SplashDuration);
    }

    private void SplashOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => CloseSplash(TimeSpan.Zero);

    private void CloseSplash(TimeSpan delay)
    {
        // A click while the fade is already running shouldn't restart it.
        if (_splashClosing && delay == TimeSpan.Zero && SplashOverlay.Opacity < 1)
            return;
        _splashClosing = true;

        var fade = new DoubleAnimation(1, 0, SplashFadeOut) { BeginTime = delay };
        fade.Completed += (_, _) =>
        {
            SplashOverlay.Visibility = Visibility.Collapsed;
            SplashOverlay.BeginAnimation(OpacityProperty, null);
        };
        SplashOverlay.BeginAnimation(OpacityProperty, fade);
    }

    private void BuildBoard()
    {
        BoardCanvas.Width = BoardCanvas.Height = GameEngine.Size * Pitch - Gap;

        for (int row = 0; row < GameEngine.Size; row++)
        {
            for (int column = 0; column < GameEngine.Size; column++)
            {
                var block = CreateBlock(CellSize);
                Canvas.SetLeft(block, column * Pitch);
                Canvas.SetTop(block, row * Pitch);
                BoardCanvas.Children.Add(block);
                _boardCells[row, column] = block;
            }
        }
    }

    private void Refresh()
    {
        RenderBoard();
        RenderTray();
        UpdateScore();
    }

    private void RenderBoard(Piece? preview = null, Cell? at = null)
    {
        var previewCells = new HashSet<Cell>();
        var clearCells = new HashSet<Cell>();

        if (preview is not null && at is { } origin)
        {
            previewCells.UnionWith(preview.Cells.Select(c => new Cell(origin.Row + c.Row, origin.Column + c.Column)));
            clearCells.UnionWith(_engine.GetCellsClearedBy(preview, origin.Row, origin.Column));
        }

        for (int row = 0; row < GameEngine.Size; row++)
        {
            for (int column = 0; column < GameEngine.Size; column++)
            {
                var block = _boardCells[row, column];
                var cell = new Cell(row, column);

                if (clearCells.Contains(cell))
                {
                    // Lines about to clear take on the dragged piece's color, like the original game.
                    Paint(block, FillBrushes[preview!.ColorIndex], EdgeBrushes[preview.ColorIndex]);
                }
                else if (previewCells.Contains(cell))
                {
                    Paint(block, PreviewBrushes[preview!.ColorIndex], null);
                }
                else if (_engine.ColorAt(row, column) is int color)
                {
                    Paint(block, FillBrushes[color], EdgeBrushes[color]);
                }
                else
                {
                    Paint(block, EmptyBrush, null);
                }
            }
        }
    }

    private void RenderTray()
    {
        for (int slot = 0; slot < GameEngine.TraySize; slot++)
        {
            var canvas = _trayCanvases[slot];
            canvas.Children.Clear();
            canvas.Opacity = 1;

            if (_engine.GetTrayPiece(slot) is not { } piece)
            {
                canvas.Width = canvas.Height = 0;
                continue;
            }

            DrawPiece(canvas, piece, TrayCellSize, TrayPitch);
            if (!_engine.CanPlaceAnywhere(piece))
                canvas.Opacity = 0.35;
        }
    }

    private void UpdateScore()
    {



        if (_engine.Score > 67)
        {
            if (OpenSound(_NetanyahuTuff, "hava-nagila-bass-boost-ebreo-only.mp3"))
                _NetanyahuTuff.Play();
            _tuffAkashi.Play();
            _Hussphonk.Play();
            _tuffaura67.Play();
            _NetanyahuTuff.Play();
        }

        if (_engine.Score > _bestScore)
        {
            _bestScore = _engine.Score;
            BestScoreStore.Save(_bestScore);
        }

        ScoreText.Text = _engine.Score.ToString("N0");
        BestText.Text = $"Best {_bestScore:N0}";
        ComboText.Text = _engine.Combo >= 2 ? $"Combo x{_engine.Combo}" : " ";
    }

    private void TraySlot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        int slot = int.Parse((string)((FrameworkElement)sender).Tag);
        if (_engine.IsGameOver || _dragSlot is not null || _engine.GetTrayPiece(slot) is not { } piece)
            return;

        PlayFromStart(_clickSound);

        _dragSlot = slot;
        _ghost = new Canvas();
        DrawPiece(_ghost, piece, CellSize, Pitch);
        DragLayer.Children.Add(_ghost);
        _trayCanvases[slot].Opacity = 0;

        Root.CaptureMouse();
        UpdateDrag(e);
    }

    private void Root_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragSlot is not null)
            UpdateDrag(e);
    }

    private void Root_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragSlot is not { } slot)
            return;

        var target = _dropTarget;
        StopDrag();

        if (target is { } cell && _engine.TryPlace(slot, cell.Row, cell.Column) is { } result)
        {
            PlayClearEffect(result);
            if (_engine.IsGameOver)
                ShowGameOver();
        }

        Refresh();
    }

    private void Root_LostMouseCapture(object sender, MouseEventArgs e)
    {
        // Capture can be lost without a mouse-up, e.g. when the window loses focus.
        if (_dragSlot is not null)
        {
            StopDrag();
            Refresh();
        }
    }

    private void UpdateDrag(MouseEventArgs e)
    {
        var piece = _engine.GetTrayPiece(_dragSlot!.Value)!;
        double width = piece.Columns * Pitch - Gap;
        double height = piece.Rows * Pitch - Gap;

        var mouse = e.GetPosition(DragLayer);
        var topLeft = new Point(mouse.X - width / 2, mouse.Y - height - LiftOffset);
        Canvas.SetLeft(_ghost!, topLeft.X);
        Canvas.SetTop(_ghost!, topLeft.Y);

        var onBoard = DragLayer.TranslatePoint(topLeft, BoardCanvas);
        int row = (int)Math.Round(onBoard.Y / Pitch);
        int column = (int)Math.Round(onBoard.X / Pitch);

        _dropTarget = _engine.CanPlace(piece, row, column) ? new Cell(row, column) : null;
        _ghost!.Opacity = _dropTarget is null ? 0.85 : 1;
        RenderBoard(piece, _dropTarget);
    }

    private void StopDrag()
    {
        // Clear the drag state before releasing capture, because releasing raises LostMouseCapture.
        _dragSlot = null;
        _dropTarget = null;
        DragLayer.Children.Clear();
        _ghost = null;
        Root.ReleaseMouseCapture();
    }

    private void PlayClearEffect(PlacementResult result)
    {
        foreach (var cell in result.ClearedCells)
        {
            var flash = new Rectangle
            {
                Width = CellSize,
                Height = CellSize,
                RadiusX = 6,
                RadiusY = 6,
                Fill = Brushes.White,
            };
            Canvas.SetLeft(flash, cell.Column * Pitch);
            Canvas.SetTop(flash, cell.Row * Pitch);
            EffectsLayer.Children.Add(flash);

            var fade = new DoubleAnimation(0.9, 0, TimeSpan.FromMilliseconds(350));
            fade.Completed += (_, _) => EffectsLayer.Children.Remove(flash);
            flash.BeginAnimation(OpacityProperty, fade);
        }

        if (result.LinesCleared > 0)
        {
            string text = result.Combo >= 2 ? $"Combo x{result.Combo}  +{result.Points}" : $"+{result.Points}";
            ShowFloatingText(text);
        }
    }

    private void ShowFloatingText(string text)
    {
        var label = new TextBlock
        {
            Text = text,
            Width = BoardCanvas.Width,
            TextAlignment = TextAlignment.Center,
            Foreground = Brushes.White,
            FontSize = 34,
            FontWeight = FontWeights.Bold,
            RenderTransform = new TranslateTransform(),
        };
        Canvas.SetTop(label, BoardCanvas.Height / 2 - 24);
        EffectsLayer.Children.Add(label);

        var duration = TimeSpan.FromMilliseconds(900);
        var fade = new DoubleAnimation(1, 0, duration) { BeginTime = TimeSpan.FromMilliseconds(300) };
        fade.Completed += (_, _) => EffectsLayer.Children.Remove(label);
        label.BeginAnimation(OpacityProperty, fade);
        label.RenderTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -50, duration));
    }
    //YOKOSO OTOKO NO SEKAI AURA TUFF OUTRO IF LOSE TUFF 67 BOMBOCLAT
    private void ShowGameOver()
    {
        if (OpenSound(_tuffAkashi, "seijuro-akashi-made-with-Voicemod.mp3"))
            _tuffAkashi.Play();


        FinalScoreText.Text = _engine.Score.ToString("N0");
        NewBestText.Visibility = _engine.Score > _bestScoreAtStart ? Visibility.Visible : Visibility.Collapsed;
        GameOverOverlay.Visibility = Visibility.Visible;
    }

    private void PlayAgain_Click(object sender, RoutedEventArgs e)
    {
        GameOverOverlay.Visibility = Visibility.Collapsed;
        _bestScoreAtStart = _bestScore;
        _engine.NewGame();
        Refresh();
    }

    private static void DrawPiece(Canvas canvas, Piece piece, double cellSize, double pitch)
    {
        canvas.Width = piece.Columns * pitch - (pitch - cellSize);
        canvas.Height = piece.Rows * pitch - (pitch - cellSize);

        foreach (var cell in piece.Cells)
        {
            var block = CreateBlock(cellSize);
            Paint(block, FillBrushes[piece.ColorIndex], EdgeBrushes[piece.ColorIndex]);
            Canvas.SetLeft(block, cell.Column * pitch);
            Canvas.SetTop(block, cell.Row * pitch);
            canvas.Children.Add(block);
        }
    }

    private static Rectangle CreateBlock(double size) => new()
    {
        Width = size,
        Height = size,
        RadiusX = size / 8,
        RadiusY = size / 8,
        StrokeThickness = size / 16,
    };

    private static void Paint(Rectangle block, Brush fill, Brush? edge)
    {
        block.Fill = fill;
        block.Stroke = edge;
    }

    private static Color Darken(Color color) =>
        Color.FromRgb((byte)(color.R * 0.7), (byte)(color.G * 0.7), (byte)(color.B * 0.7));

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
