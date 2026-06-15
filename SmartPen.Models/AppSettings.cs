using System.Windows.Media;

namespace SmartPen.Models;

/// <summary>
/// Uygulama ayarları
/// </summary>
public class AppSettings
{
    public bool IsDarkTheme { get; set; } = false;
    public DrawingTool DefaultTool { get; set; } = DrawingTool.Pen;
    public Color DefaultColor { get; set; } = Colors.Black;
    public double DefaultThickness { get; set; } = 3.0;
    public double DefaultOpacity { get; set; } = 1.0;
    public bool AlwaysOnTop { get; set; } = true;
    public bool ShowMiniToolbar { get; set; } = true;
    public ToolbarPosition ToolbarPosition { get; set; } = ToolbarPosition.Top;
    public List<Color> RecentColors { get; set; } = new()
    {
        Colors.Black, Colors.Red, Colors.Blue, Colors.Green,
        Colors.Yellow, Colors.Orange, Colors.Purple, Colors.White
    };
}

public enum ToolbarPosition
{
    Top,
    Bottom,
    Left,
    Right,
    Floating
}
