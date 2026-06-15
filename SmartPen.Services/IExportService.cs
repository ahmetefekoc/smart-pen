using SmartPen.Models;
using System.Windows.Media.Imaging;

namespace SmartPen.Services;

public interface IExportService
{
    Task ExportToPngAsync(DrawingPage page, string filePath, int width, int height);
    Task ExportToJpgAsync(DrawingPage page, string filePath, int width, int height, int quality = 95);
    Task ExportToPdfAsync(Project project, string filePath);
    BitmapSource RenderPage(DrawingPage page, int width, int height);
}
