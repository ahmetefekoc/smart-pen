using System.Collections.ObjectModel;

namespace SmartPen.Models;

/// <summary>
/// SmartPen projesi
/// </summary>
public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Yeni Proje";
    public ObservableCollection<DrawingPage> Pages { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    public string? FilePath { get; set; }
    public int Version { get; set; } = 1;
}
