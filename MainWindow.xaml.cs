using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DevAccel.Models;

namespace DevAccel;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        BuildRows();
        App.Engine.StateChanged += RefreshStatus;
        RefreshStatus();
    }

    private void BuildRows()
    {
        GroupList.Items.Clear();
        var sub = (SolidColorBrush)Resources["SubTextBrush"];
        foreach (var g in App.Store.Groups)
        {
            var card = new Border { Style = (Style)Resources["GroupCard"] };
            var panel = new DockPanel();

            var chk = new CheckBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                IsChecked = g.Enabled,
                Margin = new Thickness(0, 0, 12, 0)
            };
            chk.Checked += (_, _) => Toggle(g, true);
            chk.Unchecked += (_, _) => Toggle(g, false);
            DockPanel.SetDock(chk, Dock.Left);
            panel.Children.Add(chk);

            var right = new StackPanel();
            right.Children.Add(new TextBlock { Text = g.Name, FontSize = 14, FontWeight = FontWeights.SemiBold });
            right.Children.Add(new TextBlock
            {
                Text = g.Description,
                FontSize = 12,
                Foreground = sub,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            right.Children.Add(new TextBlock
            {
                Text = $"{g.Domains.Count} 个域名",
                FontSize = 11,
                Foreground = sub,
                Margin = new Thickness(0, 4, 0, 0)
            });
            panel.Children.Add(right);

            card.Child = panel;
            GroupList.Items.Add(card);
        }
    }

    /// <summary>总加速按钮：一键启动 / 停止全部已选分组的转发守护</summary>
    private void MasterButton_Click(object sender, RoutedEventArgs e)
    {
        if (App.Engine.IsRunning) App.Engine.Stop();
        else App.Engine.Start();
        RefreshStatus();
    }

    private void Toggle(AccelGroup g, bool on)
    {
        g.Enabled = on;
        if (App.Engine.IsRunning) App.Engine.RefreshRoutes();
        App.Store.SaveState();
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var enabled = App.Store.Groups.Count(x => x.Enabled);
        var total = App.Store.Groups.Count;
        StatusText.Text = $"监听 127.0.0.1:{App.Store.ListenPort} · 已启用 {enabled}/{total} 个分组";
        var running = App.Engine.IsRunning;
        StateText.Text = running ? "运行中" : "未运行";
        StateDot.Fill = new SolidColorBrush(running ? Color.FromRgb(0x10,0x89,0x3E) : Color.FromRgb(0xC8,0xC8,0xC8));

        MasterButton.Content = running ? "停止加速" : "启动加速";
        MasterButton.Background = new SolidColorBrush(running
            ? Color.FromRgb(0xE8, 0xE8, 0xE8)
            : Color.FromRgb(0x00, 0x78, 0xD4));
        MasterButton.Foreground = new SolidColorBrush(running
            ? Color.FromRgb(0x33, 0x33, 0x33)
            : Colors.White);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // 关闭窗口 = 最小化到托盘，后台常驻，不退出进程
        e.Cancel = true;
        ((App)Application.Current)?.HideToTray();
        base.OnClosing(e);
    }
}
