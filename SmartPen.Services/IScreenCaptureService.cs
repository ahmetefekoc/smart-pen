using System.Windows.Media.Imaging;

namespace SmartPen.Services;

public interface IScreenCaptureService
{
    BitmapSource CaptureFullScreen();
    BitmapSource CaptureRegion(int x, int y, int width, int height);
    Task<BitmapSource> CaptureWithDelayAsync(int delayMs);
}
