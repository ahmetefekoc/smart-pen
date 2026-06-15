using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

namespace SmartPen.UI.Services;

public static class ScreenCaptureService
{
    public static BitmapSource CaptureFullScreen()
    {
        var bounds = GetFullScreenBounds();

        using var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0,
                new System.Drawing.Size(bounds.Width, bounds.Height),
                CopyPixelOperation.SourceCopy);
        }

        return BitmapToWpf(bmp);
    }

    public static Rectangle GetFullScreenBounds()
        => System.Windows.Forms.SystemInformation.VirtualScreen;

    private static BitmapSource BitmapToWpf(Bitmap bmp)
    {
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;

        var decoder = new PngBitmapDecoder(ms,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad);
        return decoder.Frames[0];
    }
}
