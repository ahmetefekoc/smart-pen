using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SmartPen.UI.Services;

/// <summary>
/// Overlay ve toolbar aynı anda topmost olduğunda WPF/Win32 sırayı sürekli değiştirir.
/// Toolbar her zaman overlay'in üstünde kalacak şekilde sabitler.
/// </summary>
internal static class WindowZOrderHelper
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint uFlags);

    private static readonly IntPtr HWND_TOPMOST = new(-1);

    private const uint SWP_NOMOVE         = 0x0002;
    private const uint SWP_NOSIZE         = 0x0001;
    private const uint SWP_NOACTIVATE     = 0x0010;
    private const uint SWP_NOOWNERZORDER  = 0x0200;

    public static void StabilizeToolbarAboveOverlay(Window toolbar, Window overlay)
    {
        var toolbarHwnd = new WindowInteropHelper(toolbar).Handle;
        var overlayHwnd = new WindowInteropHelper(overlay).Handle;
        if (toolbarHwnd == IntPtr.Zero || overlayHwnd == IntPtr.Zero) return;

        toolbar.Topmost = true;

        // Overlay: topmost grubunda, diğer uygulamaların üstünde
        SetWindowPos(overlayHwnd, HWND_TOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);

        // Toolbar: overlay'in hemen üstü (son çağrı kazanır)
        SetWindowPos(toolbarHwnd, overlayHwnd, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }
}
