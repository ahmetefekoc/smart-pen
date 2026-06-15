using Microsoft.Extensions.DependencyInjection;
using SmartPen.Services;
using SmartPen.UI.Services;
using SmartPen.ViewModels;
using System;
using System.Drawing;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Forms; // NotifyIcon için

namespace SmartPen.UI;

public partial class App : WpfApplication
{
    private ServiceProvider?     _serviceProvider;
    private GlobalHotkeyService? _hotkeyService;
    private DrawingOverlay?      _overlay;
    private ToolbarWindow?       _toolbar;
    private NotifyIcon?          _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown; // Tray ikonunu kapatana kadar çalış

        DispatcherUnhandledException += (s, ex) =>
        {
            WpfMessageBox.Show($"Hata: {ex.Exception.Message}\n\n{ex.Exception.StackTrace}",
                "SmartPen", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };

        try
        {
            var services = new ServiceCollection();
            services.AddSingleton<IDrawingService, DrawingService>();
            services.AddSingleton<MainViewModel>();
            _serviceProvider = services.BuildServiceProvider();

            // 1. Overlay penceresi (tam ekran, şeffaf, topmost)
            _overlay = new DrawingOverlay();
            _overlay.Loaded += (_, _) => InitializeToolbarAndHotkey();
            _overlay.Show();

            // Loaded Show() sırasında tetiklenmiş olabilir — kaçırmamak için kontrol et
            if (_overlay.IsLoaded)
                InitializeToolbarAndHotkey();

            // 3. System tray ikonu
            SetupTrayIcon();
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Başlatma hatası: {ex.Message}\n\n{ex.StackTrace}",
                "SmartPen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool _initialized;

    private void InitializeToolbarAndHotkey()
    {
        if (_initialized || _overlay is null) return;
        _initialized = true;

        _toolbar = new ToolbarWindow(_overlay);
        _overlay.AttachToolbar(_toolbar);
        _toolbar.Show();
        _toolbar.Activate();

        // Layout tamamlandıktan sonra toolbar deliğini uygula
        _overlay.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            _toolbar.EnsureAboveOverlay();
            _overlay.UpdateToolbarExclusion();
        });

        _hotkeyService = new GlobalHotkeyService();
        _hotkeyService.ToggleOverlayRequested += () =>
            Dispatcher.Invoke(() => _overlay.ToggleDrawing());
        _hotkeyService.Register(_overlay);
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new NotifyIcon
        {
            Text    = "SmartPen Classroom",
            Visible = true,
            Icon    = SystemIcons.Application   // Varsayılan ikon (kendi ikon eklenebilir)
        };

        var menu = new ContextMenuStrip();

        var itemToggle = new ToolStripMenuItem("✏ Çizimi Aç/Kapat  (Ctrl+Shift+D)");
        itemToggle.Click += (_, _) => Dispatcher.Invoke(() => _overlay?.ToggleDrawing());
        menu.Items.Add(itemToggle);

        menu.Items.Add(new ToolStripSeparator());

        var itemClear = new ToolStripMenuItem("🗑 Çizimleri Temizle");
        itemClear.Click += (_, _) => Dispatcher.Invoke(() => _overlay?.ClearAll());
        menu.Items.Add(itemClear);

        menu.Items.Add(new ToolStripSeparator());

        var itemExit = new ToolStripMenuItem("✕ Çıkış");
        itemExit.Click += (_, _) => Dispatcher.Invoke(Shutdown);
        menu.Items.Add(itemExit);

        _trayIcon.ContextMenuStrip = menu;

        // Sol tıkla aç/kapat
        _trayIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                Dispatcher.Invoke(() => _overlay?.ToggleDrawing());
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _hotkeyService?.Dispose();
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
