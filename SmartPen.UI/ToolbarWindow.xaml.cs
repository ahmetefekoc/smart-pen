using SmartPen.Models;
using SmartPen.UI.Services;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SmartPen.UI;

public partial class ToolbarWindow : Window
{
    private readonly DrawingOverlay _overlay;
    private DispatcherTimer? _zOrderTimer;
    private bool _dragging;
    private WpfPoint _dragStart;

    public ToolbarWindow(DrawingOverlay overlay)
    {
        InitializeComponent();
        _overlay = overlay;
        SourceInitialized += OnSourceInitialized;
        ContentRendered += OnContentRendered;
        Closed += (_, _) => _zOrderTimer?.Stop();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
        => RefreshLayer();

    private void OnContentRendered(object? sender, EventArgs e)
        => RefreshLayer();

    public void StartZOrderWatch()
    {
        _zOrderTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _zOrderTimer.Tick -= OnZOrderTick;
        _zOrderTimer.Tick += OnZOrderTick;
        if (!_zOrderTimer.IsEnabled)
            _zOrderTimer.Start();
    }

    public void StopZOrderWatch()
    {
        _zOrderTimer?.Stop();
        RefreshLayer();
    }

    private void OnZOrderTick(object? sender, EventArgs e)
    {
        if (!_overlay.DrawingEnabled) return;
        RefreshLayer();
    }

    private void RefreshLayer()
    {
        WindowZOrderHelper.StabilizeToolbarAboveOverlay(this, _overlay);
        _overlay.UpdateToolbarExclusion();
    }

    public double GetThickness() => ThickSlider.Value;

    public void UpdateToggleState(bool enabled)
    {
        DrawToggle.IsChecked = enabled;
    }

    public void EnsureAboveOverlay() => RefreshLayer();

    public void UpdateToolState(DrawingTool tool)
    {
        BtnPen.IsChecked    = tool == DrawingTool.Pen;
        BtnHL.IsChecked     = tool == DrawingTool.Highlighter;
        BtnArrow.IsChecked  = tool == DrawingTool.Arrow;
        BtnEraser.IsChecked = tool == DrawingTool.Eraser;
        BtnLaser.IsChecked  = tool == DrawingTool.Laser;
    }

    // Toggle — tekrar basınca kapat
    private void DrawToggle_Checked(object sender, RoutedEventArgs e)
        => _overlay.EnableDrawing();

    private void DrawToggle_Unchecked(object sender, RoutedEventArgs e)
        => _overlay.DisableDrawing();

    // Araç seçimi
    private void Tool_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Primitives.ToggleButton tb) return;
        if (tb.Tag is not string tag) return;
        if (Enum.TryParse<DrawingTool>(tag, out var tool))
            _overlay.SetTool(tool);
    }

    // Renk seçimi
    private void Color_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn) return;
        if (btn.Tag is not string s) return;
        var color = (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(s);
        _overlay.SetColor(color);
        ActiveColorBrush.Color = color;
    }

    // Eylemler
    private void Undo_Click(object sender, RoutedEventArgs e)  => _overlay.UndoLast();
    private void Clear_Click(object sender, RoutedEventArgs e) => _overlay.ClearAll();
    private async void Save_Click(object sender, RoutedEventArgs e) => await _overlay.SaveAsync();

    // Sürükleme
    private void Border_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (e.OriginalSource is DependencyObject src && IsInteractiveControl(src)) return;

        _dragging  = true;
        _dragStart = e.GetPosition(this);
        ((UIElement)sender).CaptureMouse();
    }

    private static bool IsInteractiveControl(DependencyObject src)
    {
        while (src != null)
        {
            if (src is System.Windows.Controls.Primitives.ButtonBase ||
                src is System.Windows.Controls.Slider)
                return true;
            src = VisualTreeHelper.GetParent(src);
        }
        return false;
    }

    private void Border_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_dragging) return;
        var cur = e.GetPosition(this);
        Left += cur.X - _dragStart.X;
        Top  += cur.Y - _dragStart.Y;
        _overlay.UpdateToolbarExclusion();
    }

    private void Border_MouseUp(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        ((UIElement)sender).ReleaseMouseCapture();
        RefreshLayer();
    }
}
