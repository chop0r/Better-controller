using System.Windows;
using Forms = System.Windows.Forms;

namespace PadControl;

public partial class MainWindow
{
    private Forms.NotifyIcon? tray;
    private System.Drawing.Icon? trayImage;
    private Forms.ContextMenuStrip? trayMenu;

    private void InitializeTray()
    {
        using var stream = Application.GetResourceStream(
            new Uri("/Better-controller;component/Assets/Better-controller.ico", UriKind.Relative))!.Stream;
        using var image = new System.Drawing.Icon(stream, 24, 24);
        trayImage = (System.Drawing.Icon)image.Clone();
        trayMenu = new Forms.ContextMenuStrip();
        var open = new Forms.ToolStripMenuItem();
        var exit = new Forms.ToolStripMenuItem();
        open.Click += (_, _) => ShowControllerWindow();
        exit.Click += (_, _) => Close();
        trayMenu.Items.Add(open);
        trayMenu.Items.Add(exit);
        trayMenu.Opening += (_, _) =>
        {
            open.Text = T("Открыть Better-controller", "Open Better-controller");
            exit.Text = T("Выход", "Exit");
        };
        tray = new Forms.NotifyIcon
        {
            Text = "Better-controller",
            Icon = trayImage,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        tray.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                ShowControllerWindow();
        };
    }

    private void DisposeTray()
    {
        tray?.Dispose();
        trayMenu?.Dispose();
        trayImage?.Dispose();
    }
}
