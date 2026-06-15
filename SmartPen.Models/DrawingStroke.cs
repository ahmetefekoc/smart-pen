using System.Windows;
using System.Windows.Media;

namespace SmartPen.Models;

/// <summary>
/// Tek bir çizim stroke'unu temsil eder
/// </summary>
public class DrawingStroke
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DrawingTool Tool { get; set; }
    public List<Point> Points { get; set; } = new();
    public Color Color { get; set; }
    public double Thickness { get; set; }
    public double Opacity { get; set; } = 1.0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    // Shape specific properties
    public Point? StartPoint { get; set; }
    public Point? EndPoint { get; set; }
    
    // Text specific properties
    public string? Text { get; set; }
    public string? FontFamily { get; set; }
    public double FontSize { get; set; }
}
