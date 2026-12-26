using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using NsunsTrainer.Services;
using NsunsTrainer.ViewModels;

namespace NsunsTrainer;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private HotkeyService? _hotkeys;
    private System.Windows.Forms.NotifyIcon? _tray;
    private bool _exiting;

    public MainWindow()
    {
        SystemTheme.Apply();
        DataContext = _viewModel;
        InitializeComponent();
        int rows = _viewModel.ValueFeatures.Count() + _viewModel.Toggles.Count;
        Height = Math.Min(132 + rows * 44 + 52, SystemParameters.WorkArea.Height);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private IntPtr WindowMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int SettingChanged = 0x001A;
        if (message == SettingChanged) SystemTheme.Apply();
        return IntPtr.Zero;
    }

    private void OnIndonesian(object sender, RoutedEventArgs e) => _viewModel.Ui.SetLanguage(false);
    private void OnEnglish(object sender, RoutedEventArgs e) => _viewModel.Ui.SetLanguage(true);
    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnRootMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (Keyboard.FocusedElement is not TextBox) return;
        var node = e.OriginalSource as DependencyObject;
        while (node is not null and not TextBox)
            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        if (node is null) Root.Focus();
    }

    private void OnBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;

        if (box.Tag as string == "value" && box.DataContext is FeatureItem feature)
            feature.ApplyCommand.Execute(null);
        else
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        Root.Focus();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr handle = new WindowInteropHelper(this).Handle;
        int round = 2;
        DwmSetWindowAttribute(handle, 33, ref round, sizeof(int));
        HwndSource.FromHwnd(handle)?.AddHook(WindowMessage);
        _hotkeys = new HotkeyService(this);
        _viewModel.AttachHotkeys(_hotkeys);
        CreateTray();
    }

    private void OnToggleClick(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton toggle && toggle.DataContext is IToggleRow row)
            Sfx.PlayWhenSettled(row, toggle.IsChecked == true);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Game connected and something is on: hide to the tray instead of closing. Otherwise close for real.
        if (!_exiting && _tray is not null && _viewModel.ShouldStayInTray)
        {
            e.Cancel = true;
            Hide();
            _tray.Visible = true;
            _tray.ShowBalloonTip(2000, "NSUNS Trainer", "Still running. Open or exit from this icon.", System.Windows.Forms.ToolTipIcon.Info);
            return;
        }

        base.OnClosing(e);
    }

    private void CreateTray()
    {
        try
        {
            System.Windows.Application.Current.SessionEnding += (_, _) => _exiting = true;

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Open", null, (_, _) => ShowFromTray());
            menu.Items.Add("Exit", null, (_, _) => ExitFromTray());

            var tray = new System.Windows.Forms.NotifyIcon { Text = "NSUNS Trainer", ContextMenuStrip = menu, Visible = false };
            string? path = Environment.ProcessPath;
            if (path is not null) tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            tray.DoubleClick += (_, _) => ShowFromTray();
            _tray = tray;
        }
        catch
        {
            _tray = null;
        }
    }

    public void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        if (_tray is not null) _tray.Visible = false;
    }

    private void ExitFromTray()
    {
        _exiting = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Shutdown();
        _hotkeys?.Dispose();
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        base.OnClosed(e);
    }
}