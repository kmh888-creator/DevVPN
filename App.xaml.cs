using System;
using System.Windows;
using DevAccel.Services;

namespace DevAccel;

public partial class App : Application
{
    public static GroupStore Store { get; } = new();
    public static ProxyEngine Engine { get; private set; } = null!;

    private System.Windows.Forms.NotifyIcon _tray = null!;
    private MainWindow? _window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 单实例：避免重复监听本地端口
        var mutex = new System.Threading.Mutex(true, "DevAccel_SingleInstance_26501", out var created);
        if (!created)
        {
            MessageBox.Show("开发者加速器已在运行。", "开发者加速器", MessageBoxButton.OK, MessageBoxImage.Information);
            Current.Shutdown();
            return;
        }

        Store.Load();
        Engine = new ProxyEngine(Store);

        SetupTray();

        _window = new MainWindow();
        _window.Show();
    }

    private void SetupTray()
    {
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Visible = true,
            Text = "开发者加速器",
            Icon = LoadAppIcon()
        };

        var menu = new System.Windows.Forms.ContextMenuStrip();
        var showItem = menu.Items.Add("显示主窗口(&S)");
        showItem.Click += (_, _) => ShowWindow();
        var quitItem = menu.Items.Add("退出(&Q)");
        quitItem.Click += (_, _) => Quit();
        _tray.ContextMenuStrip = menu;

        _tray.MouseDoubleClick += (_, _) => ShowWindow();
    }

    private static System.Drawing.Icon LoadAppIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (ico != null) return ico;
            }
        }
        catch { }
        return System.Drawing.SystemIcons.Application;
    }

    public void ShowWindow()
    {
        if (_window == null || !_window.IsLoaded)
        {
            _window = new MainWindow();
            _window.Show();
        }
        _window.Activate();
        _window.WindowState = WindowState.Normal;
        _window.Visibility = Visibility.Visible;
    }

    public void HideToTray()
    {
        _window?.Hide();
    }

    public void Quit()
    {
        Engine?.Dispose();
        Store.SaveState();
        _tray.Visible = false;
        _tray.Dispose();
        Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Engine?.Dispose();
        Store.SaveState();
        base.OnExit(e);
    }
}
