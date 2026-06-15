using SmartPen.Models;
using SmartPen.UI.Services;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SmartPen.UI;

/// <summary>
/// Epic Pen tarzı tam ekran çizim overlay.
///
/// Mimari:
///   - Pencere: AllowsTransparency=True, Background=Transparent, Topmost=True
///   - ÇIZIM KAPALI: Pencereye WS_EX_TRANSPARENT ekle → tüm tıklamalar altındaki
///     uygulamaya geçer. Araç çubuğu Toolbar ayrı bir Win32 penceresiyle DEĞİL,
///     AYNI pencere içinde ama WS_EX_TRANSPARENT pencere tüm window'a uygulandığı
///     için toolbar da geçirgen olur.
///
///   Doğru çözüm: Toolbar'ı AYRI bir küçük Topmost pencere olarak aç.
///   Overlay penceresi her zaman WS_EX_TRANSPARENT → tıklamalar geçer.
///   Çizim modunda sadece DrawCanvas mouse olaylarını handle eder.
/// </summary>
public partial class DrawingOverlay : Window
{
    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    static extern int GetWindowLong32(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    static extern int SetWindowLong32(IntPtr hwnd, int index, int newStyle);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int index, IntPtr newStyle);

    private static readonly SolidColorBrush HitTestBrush =
        new(WpfColor.FromArgb(1, 0, 0, 0));
    private HwndSource? _hwndSource;

    private const int GWL_EXSTYLE       = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED     = 0x00080000;
    private const int  WM_WINDOWPOSCHANGED = 0x0047;

    // Çizim durumu
    private DrawingTool _tool  = DrawingTool.Pen;
    private WpfColor    _color = WpfColors.Black;
    private bool        _isDrawing;
    private WpfPoint    _last;
    private List<UIElement>               _strokeBuf = new();
    private readonly Stack<List<UIElement>> _undoStack = new();
    private Line?    _arrowLine;
    private Polygon? _arrowHead;
    private Ellipse? _laserDot;

    private ToolbarWindow? _toolbar;

    public bool DrawingEnabled { get; private set; }

    public void AttachToolbar(ToolbarWindow toolbar) => _toolbar = toolbar;

    public void UpdateToolbarExclusion()
        => OverlayRegionHelper.Update(this, _toolbar);

    private bool IsOverToolbar(WpfPoint canvasPoint)
    {
        if (_toolbar is null || !DrawingEnabled) return false;
        var screen = DrawCanvas.PointToScreen(canvasPoint);
        var tl = new WpfPoint(_toolbar.Left, _toolbar.Top);
        var br = new WpfPoint(_toolbar.Left + _toolbar.ActualWidth, _toolbar.Top + _toolbar.ActualHeight);
        const double pad = 14;
        return screen.X >= tl.X - pad && screen.X <= br.X + pad &&
               screen.Y >= tl.Y - pad && screen.Y <= br.Y + pad;
    }

    public DrawingOverlay()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => CoverAllMonitors();
        KeyDown += OnKeyDown;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwndSource = (HwndSource?)PresentationSource.FromVisual(this);
        _hwndSource?.AddHook(WndProc);
        ApplyClickThrough(true);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // WPF bazen extended style'ı sıfırlar — çizim moduna göre geri uygula
        if (msg == WM_WINDOWPOSCHANGED)
            ApplyClickThrough(!DrawingEnabled);
        return IntPtr.Zero;
    }

    private static IntPtr GetWindowLongPtr(IntPtr hwnd, int index)
        => IntPtr.Size == 8
            ? GetWindowLongPtr64(hwnd, index)
            : new IntPtr(GetWindowLong32(hwnd, index));

    private static void SetWindowLongPtr(IntPtr hwnd, int index, int value)
    {
        if (IntPtr.Size == 8)
            SetWindowLongPtr64(hwnd, index, new IntPtr(value));
        else
            SetWindowLong32(hwnd, index, value);
    }

    private void CoverAllMonitors()
    {
        var b = ScreenCaptureService.GetFullScreenBounds();
        WindowState = WindowState.Normal;
        Left   = b.Left;
        Top    = b.Top;
        Width  = b.Width;
        Height = b.Height;
    }

    // ── Win32 Click-Through ───────────────────────────────────────────
    private void ApplyClickThrough(bool enable)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        int style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt32();
        bool isTransparent = (style & WS_EX_TRANSPARENT) != 0;

        if (enable == isTransparent && (style & WS_EX_LAYERED) != 0)
            return;

        style |= WS_EX_LAYERED;
        if (enable)
            style |= WS_EX_TRANSPARENT;
        else
            style &= ~WS_EX_TRANSPARENT;

        SetWindowLongPtr(hwnd, GWL_EXSTYLE, style);
    }

    private void RefreshToolbarLayer()
    {
        if (_toolbar is null) return;
        WindowZOrderHelper.StabilizeToolbarAboveOverlay(_toolbar, this);
        UpdateToolbarExclusion();
    }

    private void ScheduleToolbarLayerRefresh()
    {
        if (_toolbar is null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, RefreshToolbarLayer);
    }

    private void SetHitTesting(bool enabled)
    {
        if (enabled)
        {
            RootGrid.Background    = HitTestBrush;
            DrawCanvas.Background  = HitTestBrush;
            RootGrid.IsHitTestVisible   = true;
            DrawCanvas.IsHitTestVisible = true;
        }
        else
        {
            RootGrid.Background    = null;
            DrawCanvas.Background  = null;
            RootGrid.IsHitTestVisible   = false;
            DrawCanvas.IsHitTestVisible = false;
        }
    }

    // ── Çizim Aç/Kapat ───────────────────────────────────────────────
    public void ToggleDrawing()
    {
        if (DrawingEnabled) DisableDrawing();
        else                EnableDrawing();
        _toolbar?.UpdateToggleState(DrawingEnabled);
    }

    public void EnableDrawing()
    {
        DrawingEnabled = true;
        SetHitTesting(true);
        ApplyClickThrough(false);
        UpdateToolbarExclusion();
        DrawCanvas.Cursor = System.Windows.Input.Cursors.Cross;
        DrawCanvas.Focusable = true;
        DrawCanvas.Focus();
        Keyboard.Focus(DrawCanvas);
        _toolbar?.StartZOrderWatch();
        ScheduleToolbarLayerRefresh();
    }

    public void DisableDrawing()
    {
        DrawingEnabled = false;
        SetHitTesting(false);
        ApplyClickThrough(true);
        UpdateToolbarExclusion();
        DrawCanvas.Focusable = false;
        HideLaser();
        _toolbar?.StopZOrderWatch();
        ScheduleToolbarLayerRefresh();
    }

    // ── Klavye ───────────────────────────────────────────────────────
    private void OnKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (!DrawingEnabled) return;

        switch (e.Key)
        {
            case Key.Z when Keyboard.Modifiers == ModifierKeys.Control:
                UndoLast(); e.Handled = true; break;
            case Key.P: SetTool(DrawingTool.Pen);         e.Handled = true; break;
            case Key.H: SetTool(DrawingTool.Highlighter); e.Handled = true; break;
            case Key.A: SetTool(DrawingTool.Arrow);       e.Handled = true; break;
            case Key.E: SetTool(DrawingTool.Eraser);      e.Handled = true; break;
            case Key.L: SetTool(DrawingTool.Laser);       e.Handled = true; break;
        }
    }

    public void SetTool(DrawingTool tool)
    {
        _tool = tool;
        HideLaser();
        DrawCanvas.Cursor = tool switch
        {
            DrawingTool.Eraser => System.Windows.Input.Cursors.No,
            DrawingTool.Laser  => System.Windows.Input.Cursors.None,
            _                  => System.Windows.Input.Cursors.Cross
        };
        _toolbar?.UpdateToolState(tool);
    }

    public void SetColor(WpfColor color)
    {
        _color = color;
    }

    public void SetThickness(double v) { /* ThickSlider toolbar'da */ }

    public double GetThickness() => _toolbar?.GetThickness() ?? 4;

    // ── Fare Olayları ─────────────────────────────────────────────────
    private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!DrawingEnabled || e.LeftButton != MouseButtonState.Pressed) return;
        if (_tool == DrawingTool.Laser) return;

        var pos = e.GetPosition(DrawCanvas);
        if (IsOverToolbar(pos)) return;

        _isDrawing = true;
        _last      = pos;
        _strokeBuf = new();
        DrawCanvas.CaptureMouse();
    }

    private void Canvas_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!DrawingEnabled) return;
        var pos = e.GetPosition(DrawCanvas);
        if (IsOverToolbar(pos)) return;

        if (_tool == DrawingTool.Laser) { UpdateLaser(pos); return; }
        if (!_isDrawing || e.LeftButton != MouseButtonState.Pressed) return;

        switch (_tool)
        {
            case DrawingTool.Pen:
            case DrawingTool.Highlighter:
                DrawSegment(_last, pos); _last = pos; break;
            case DrawingTool.Eraser:
                EraseAt(pos); _last = pos; break;
            case DrawingTool.Arrow:
                DrawArrowPreview(_last, pos); break;
        }
    }

    private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing) return;
        _isDrawing = false;
        DrawCanvas.ReleaseMouseCapture();

        if (_tool == DrawingTool.Arrow)
        {
            if (_arrowLine != null) _strokeBuf.Add(_arrowLine);
            if (_arrowHead != null) _strokeBuf.Add(_arrowHead);
            _arrowLine = null;
            _arrowHead = null;
        }

        if (_strokeBuf.Count > 0) _undoStack.Push(_strokeBuf);
        _strokeBuf = new();
    }

    // ── Çizim Araçları ────────────────────────────────────────────────
    private void DrawSegment(WpfPoint from, WpfPoint to)
    {
        bool hl = _tool == DrawingTool.Highlighter;
        double t = GetThickness();
        var line = new Line
        {
            X1 = from.X, Y1 = from.Y, X2 = to.X, Y2 = to.Y,
            Stroke          = new SolidColorBrush(_color),
            StrokeThickness = hl ? t * 3.5 : t,
            Opacity         = hl ? 0.4 : 1.0,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round,
            StrokeLineJoin     = PenLineJoin.Round
        };
        DrawCanvas.Children.Add(line);
        _strokeBuf.Add(line);
    }

    private void DrawArrowPreview(WpfPoint start, WpfPoint end)
    {
        if (_arrowLine != null) DrawCanvas.Children.Remove(_arrowLine);
        if (_arrowHead != null) DrawCanvas.Children.Remove(_arrowHead);

        double t = GetThickness();
        var brush = new SolidColorBrush(_color);

        _arrowLine = new Line
        {
            X1 = start.X, Y1 = start.Y, X2 = end.X, Y2 = end.Y,
            Stroke = brush, StrokeThickness = t,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round
        };

        double angle = Math.Atan2(end.Y - start.Y, end.X - start.X);
        double hs = t * 4 + 8;
        _arrowHead = new Polygon
        {
            Fill = brush,
            Points = new PointCollection
            {
                end,
                new WpfPoint(end.X + hs * Math.Cos(angle + Math.PI * 0.75),
                             end.Y + hs * Math.Sin(angle + Math.PI * 0.75)),
                new WpfPoint(end.X + hs * Math.Cos(angle - Math.PI * 0.75),
                             end.Y + hs * Math.Sin(angle - Math.PI * 0.75))
            }
        };
        DrawCanvas.Children.Add(_arrowLine);
        DrawCanvas.Children.Add(_arrowHead);
    }

    private void EraseAt(WpfPoint pos)
    {
        double r = GetThickness() * 4;
        DrawCanvas.Children.OfType<Line>()
            .Where(l => { double mx = (l.X1+l.X2)/2, my = (l.Y1+l.Y2)/2;
                          double dx = mx-pos.X, dy = my-pos.Y;
                          return dx*dx + dy*dy < r*r; })
            .Cast<UIElement>().ToList()
            .ForEach(el => DrawCanvas.Children.Remove(el));
    }

    private void UpdateLaser(WpfPoint pos)
    {
        if (_laserDot == null)
        {
            _laserDot = new Ellipse { Width=20, Height=20,
                Fill = new SolidColorBrush(WpfColors.Red),
                IsHitTestVisible = false };
            _laserDot.Effect = new System.Windows.Media.Effects.DropShadowEffect
                { Color=WpfColors.OrangeRed, BlurRadius=16, ShadowDepth=0, Opacity=1 };
            DrawCanvas.Children.Add(_laserDot);
        }
        System.Windows.Controls.Canvas.SetLeft(_laserDot, pos.X - 10);
        System.Windows.Controls.Canvas.SetTop(_laserDot,  pos.Y - 10);
    }

    private void HideLaser()
    {
        if (_laserDot == null) return;
        DrawCanvas.Children.Remove(_laserDot);
        _laserDot = null;
    }

    // ── Public Eylemler (Toolbar'dan çağrılır) ────────────────────────
    public void UndoLast()
    {
        if (!_undoStack.TryPop(out var els)) return;
        foreach (var el in els) DrawCanvas.Children.Remove(el);
    }

    public void ClearAll()
    {
        DrawCanvas.Children.Clear();
        _undoStack.Clear();
        _laserDot  = null;
        _arrowLine = null;
        _arrowHead = null;
    }

    public async Task SaveAsync()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "PNG (*.png)|*.png", FileName = $"SmartPen_{DateTime.Now:yyyyMMdd_HHmmss}"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var sc = ScreenCaptureService.CaptureFullScreen();
            var b  = ScreenCaptureService.GetFullScreenBounds();
            var rtb = new RenderTargetBitmap(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var ctx = dv.RenderOpen())
            {
                ctx.DrawImage(sc, new WpfRect(0,0,b.Width,b.Height));
                ctx.DrawRectangle(new VisualBrush(DrawCanvas), null, new WpfRect(0,0,b.Width,b.Height));
            }
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            await using var fs = File.OpenWrite(dlg.FileName);
            enc.Save(fs);
            WpfMessageBox.Show("Kaydedildi!", "SmartPen", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Hata: {ex.Message}", "SmartPen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
