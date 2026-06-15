using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SmartPen.UI.Services;

public class GlobalHotkeyService : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_CONTROL  = 0x0002;
    private const uint MOD_SHIFT    = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int  HOTKEY_ID    = 9001;
    private const uint VK_D         = 0x44; // D tuşu

    private HwndSource? _hwndSource;
    private IntPtr _hwnd = IntPtr.Zero;
    private bool _disposed;

    public event Action? ToggleOverlayRequested;

    public void Register(Window window)
    {
        _hwnd = new WindowInteropHelper(window).Handle;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        bool ok = RegisterHotKey(_hwnd, HOTKEY_ID,
            MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_D);

        if (!ok)
            System.Diagnostics.Debug.WriteLine(
                $"RegisterHotKey failed: {Marshal.GetLastWin32Error()}");
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam,
        ref bool handled)
    {
        if (msg == 0x0312 && wParam.ToInt32() == HOTKEY_ID)
        {
            ToggleOverlayRequested?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_hwnd != IntPtr.Zero)
            UnregisterHotKey(_hwnd, HOTKEY_ID);
        _hwndSource?.RemoveHook(WndProc);
    }
}
