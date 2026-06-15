using System.Collections.ObjectModel;

namespace SmartPen.Models;

/// <summary>
/// Bir çizim sayfasını temsil eder
/// </summary>
public class DrawingPage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Yeni Sayfa";
    public ObservableCollection<DrawingStroke> Strokes { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    public byte[]? BackgroundImage { get; set; }
}
