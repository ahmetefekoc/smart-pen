using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SmartPen.UI.Services;

/// <summary>
/// Overlay tam ekran olduğu için toolbar alanında da fare yakalar.
/// SetWindowRgn ile toolbar dikdörtgenini overlay'den çıkarırız.
/// </summary>
internal static class OverlayRegionHelper
{
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    private static extern int CombineRgn(IntPtr hrgnDest, IntPtr hrgnSrc1, IntPtr hrgnSrc2, int fnCombineMode);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo,
        [In, Out] POINT[] lpPoints, uint cPoints);

    private const int RGN_DIFF = 4;
    private const int ToolbarPadding = 14;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X, Y;
    }

    public static void Update(Window overlay, Window? toolbar)
    {
        var overlayHwnd = new WindowInteropHelper(overlay).Handle;
        if (overlayHwnd == IntPtr.Zero) return;

        if (toolbar is null || !toolbar.IsVisible)
        {
            SetWindowRgn(overlayHwnd, IntPtr.Zero, true);
            return;
        }

        var toolbarHwnd = new WindowInteropHelper(toolbar).Handle;
        if (toolbarHwnd == IntPtr.Zero ||
            !GetClientRect(overlayHwnd, out RECT client) ||
            !GetWindowRect(toolbarHwnd, out RECT toolbarRect))
        {
            return; // henüz layout bitmedi — mevcut bölgeyi bozma
        }

        int tw = toolbarRect.Right - toolbarRect.Left;
        int th = toolbarRect.Bottom - toolbarRect.Top;
        if (tw < 20 || th < 20) return;

        IntPtr fullRgn = CreateRectRgn(0, 0, client.Right, client.Bottom);

        var points = new[]
        {
            new POINT { X = toolbarRect.Left,  Y = toolbarRect.Top },
            new POINT { X = toolbarRect.Right, Y = toolbarRect.Bottom }
        };
        MapWindowPoints(IntPtr.Zero, overlayHwnd, points, 2);

        int holeL = points[0].X - ToolbarPadding;
        int holeT = points[0].Y - ToolbarPadding;
        int holeR = points[1].X + ToolbarPadding;
        int holeB = points[1].Y + ToolbarPadding;

        IntPtr holeRgn  = CreateRectRgn(holeL, holeT, holeR, holeB);
        IntPtr finalRgn = CreateRectRgn(0, 0, 0, 0);
        CombineRgn(finalRgn, fullRgn, holeRgn, RGN_DIFF);

        SetWindowRgn(overlayHwnd, finalRgn, true);

        DeleteObject(fullRgn);
        DeleteObject(holeRgn);
    }
}
