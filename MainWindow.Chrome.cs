using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Effects;

namespace PadControl;

public partial class MainWindow
{
    private readonly BlurEffect optionsBlur = new() { Radius = 12 };

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void ToggleWindowSize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void DragTitleBar(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleWindowSize(sender, e);
            return;
        }

        // DragMove enters a nested native loop; a controller click must stay on the normal dispatcher.
        if (e.ButtonState == MouseButtonState.Pressed &&
            !input.IsLeftHeld && (nuint)GetMessageExtraInfo() != DesktopInput.ExtraInfo)
            DragMove();
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowSizeButton is null)
            return;
        bool maximized = WindowState == WindowState.Maximized;
        WindowSizeButton.Content = maximized ? "❐" : "□";
        WindowSizeButton.SetResourceReference(
            System.Windows.Automation.AutomationProperties.NameProperty, maximized ? "Restore" : "Maximize");
    }

    private void SetOptionsOpen(bool open)
    {
        OptionsOverlay.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        MainContent.Effect = open ? optionsBlur : null;
        MainContent.IsEnabled = !open;
        OptionsButton.Background = open ? ActiveTab : InactiveTab;
        if (open)
            OptionsClose.Focus();
        else
            OptionsButton.Focus();
    }

    private void CloseOptions(object sender, RoutedEventArgs e) => SetOptionsOpen(false);
    private void CloseOptionsOnBackdrop(object sender, MouseButtonEventArgs e) => SetOptionsOpen(false);

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && OptionsOverlay.Visibility == Visibility.Visible &&
            !LanguageChoice.IsDropDownOpen && !WindowShortcutChoice.IsDropDownOpen)
        {
            e.Handled = true;
            SetOptionsOpen(false);
        }
    }

    [DllImport("user32.dll")]
    private static extern nint GetMessageExtraInfo();
}
