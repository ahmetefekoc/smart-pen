using SmartPen.Models;
using SmartPen.UI.Services;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SmartPen.UI;

public partial class OverlayWindow : Window
{
    private DrawingTool _currentTool = DrawingTool.Pen;
    private WpfColor _currentColor = WpfColors.Black;
    private bool _isDrawing;
    private WpfPoint _lastPoint;
    private List<UIElement> _strokeBuffer = new();

    private Ellipse? _laserDot;
    private readonly Stack<List<UIElement>> _undoStack = new();

    public OverlayWindow()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
    }

    public void OpenWithScreenshot(BitmapSource screenshot,
        System.Drawing.Rectangle screenBounds)
    {
        Left   = screenBounds.Left;
        Top    = screenBounds.Top;
        Width  = screenBounds.Width;
        Height = screenBounds.Height;

        ScreenshotImage.Source = screenshot;
        DrawCanvas.Children.Clear();
        _undoStack.Clear();

        Show();
        Activate();
        DrawCanvas.Focus();
    }

    private void OnKeyDown(object sender, WpfKeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                CloseOverlay(); e.Handled = true; break;
            case Key.Z when Keyboard.Modifiers == ModifierKeys.Control:
                UndoLastStroke(); e.Handled = true; break;
            case Key.P: SetTool(DrawingTool.Pen);         e.Handled = true; break;
            case Key.H: SetTool(DrawingTool.Highlighter); e.Handled = true; break;
            case Key.E: SetTool(DrawingTool.Eraser);      e.Handled = true; break;
            case Key.L: SetTool(DrawingTool.Laser);       e.Handled = true; break;
        }
    }

    private void DrawCanvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (_currentTool == DrawingTool.Laser) return;

        _isDrawing    = true;
        _lastPoint    = e.GetPosition(DrawCanvas);
        _strokeBuffer = new List<UIElement>();
        DrawCanvas.CaptureMouse();
    }

    private void DrawCanvas_MouseMove(object sender, WpfMouseEventArgs e)
    {
        var pos = e.GetPosition(DrawCanvas);

        if (_currentTool == DrawingTool.Laser)
        {
            UpdateLaserPointer(pos);
            return;
        }

        if (!_isDrawing || e.LeftButton != MouseButtonState.Pressed) return;

        if (_currentTool == DrawingTool.Eraser)
            EraseAt(pos);
        else
            DrawSegment(_lastPoint, pos);

        _lastPoint = pos;
    }

    private void DrawCanvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing) return;
        _isDrawing = false;
        DrawCanvas.ReleaseMouseCapture();

        if (_strokeBuffer.Count > 0)
            _undoStack.Push(_strokeBuffer);
        _strokeBuffer = new List<UIElement>();
    }

    private void DrawSegment(WpfPoint from, WpfPoint to)
    {
        double thickness = ThicknessSlider.Value;
        bool isHL = _currentTool == DrawingTool.Highlighter;

        var line = new Line
        {
            X1 = from.X, Y1 = from.Y, X2 = to.X, Y2 = to.Y,
            Stroke = new SolidColorBrush(_currentColor),
            StrokeThickness = isHL ? thickness * 3.5 : thickness,
            Opacity = isHL ? 0.38 : 1.0,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round,
            StrokeLineJoin     = PenLineJoin.Round
        };

        DrawCanvas.Children.Add(line);
        _strokeBuffer.Add(line);
    }

    private void EraseAt(WpfPoint pos)
    {
        double r = ThicknessSlider.Value * 3;
        var toRemove = DrawCanvas.Children
            .OfType<Line>()
            .Where(l =>
            {
                double mx = (l.X1 + l.X2) / 2, my = (l.Y1 + l.Y2) / 2;
                double dx = mx - pos.X,         dy = my - pos.Y;
                return dx * dx + dy * dy < r * r;
            }).ToList();

        foreach (var el in toRemove)
            DrawCanvas.Children.Remove(el);
    }

    private void UpdateLaserPointer(WpfPoint pos)
    {
        if (_laserDot == null)
        {
            _laserDot = new Ellipse
            {
                Width = 18, Height = 18,
                Fill = new SolidColorBrush(WpfColors.Red),
                IsHitTestVisible = false
            };
            _laserDot.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = WpfColors.Red, BlurRadius = 14, ShadowDepth = 0, Opacity = 0.9
            };
            DrawCanvas.Children.Add(_laserDot);
        }
        System.Windows.Controls.Canvas.SetLeft(_laserDot, pos.X - 9);
        System.Windows.Controls.Canvas.SetTop(_laserDot,  pos.Y - 9);
    }

    private void HideLaserDot()
    {
        if (_laserDot != null)
        {
            DrawCanvas.Children.Remove(_laserDot);
            _laserDot = null;
        }
    }

    private void UndoLastStroke()
    {
        if (!_undoStack.TryPop(out var elements)) return;
        foreach (var el in elements)
            DrawCanvas.Children.Remove(el);
    }

    private void Tool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn) return;
        if (btn.Tag is not string tag) return;
        if (Enum.TryParse<DrawingTool>(tag, out var tool))
            SetTool(tool);
    }

    private void SetTool(DrawingTool tool)
    {
        _currentTool = tool;
        if (tool != DrawingTool.Laser)
        {
            HideLaserDot();
            DrawCanvas.Cursor = tool == DrawingTool.Eraser
                ? WpfCursors.No : WpfCursors.Cross;
        }
        else
        {
            DrawCanvas.Cursor = WpfCursors.None;
        }
    }

    private void Color_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn) return;
        if (btn.Tag is not string colorName) return;
        var color = (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(colorName);
        _currentColor = color;
        ActiveColorBrush.Color = color;
    }

    private void Undo_Click(object sender, RoutedEventArgs e) => UndoLastStroke();

    private void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        DrawCanvas.Children.Clear();
        _undoStack.Clear();
        _laserDot = null;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PNG Resmi (*.png)|*.png|JPEG (*.jpg)|*.jpg",
                FileName = $"SmartPen_{DateTime.Now:yyyyMMdd_HHmmss}"
            };
            if (dlg.ShowDialog() != true) return;

            var rtb = new RenderTargetBitmap(
                (int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32);
            var visual = new DrawingVisual();
            using (var ctx = visual.RenderOpen())
            {
                ctx.DrawImage(ScreenshotImage.Source, new WpfRect(0, 0, Width, Height));
                ctx.DrawRectangle(new VisualBrush(DrawCanvas), null,
                    new WpfRect(0, 0, Width, Height));
            }
            rtb.Render(visual);

            BitmapEncoder enc = dlg.FileName.EndsWith(".jpg")
                ? new JpegBitmapEncoder { QualityLevel = 95 }
                : new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            await using var fs = File.OpenWrite(dlg.FileName);
            enc.Save(fs);

            WpfMessageBox.Show("Kaydedildi!", "SmartPen",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Kaydetme hatası: {ex.Message}", "Hata",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => CloseOverlay();

    private void CloseOverlay()
    {
        HideLaserDot();
        DrawCanvas.Children.Clear();
        _undoStack.Clear();
        Hide();
    }
}
