using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PadControl;

public partial class MainWindow
{
    private static readonly (GamepadButtons Button, double X, double Y)[] DiagramButtons =
    [
        (GamepadButtons.LB, 130, 52), (GamepadButtons.RB, 381, 52),
        (GamepadButtons.View, 219, 144), (GamepadButtons.Menu, 291, 144),
        (GamepadButtons.LS, 130, 144), (GamepadButtons.RS, 320, 221),
        (GamepadButtons.Y, 382, 111), (GamepadButtons.B, 416, 143),
        (GamepadButtons.X, 350, 143), (GamepadButtons.A, 382, 176)
    ];
    private static readonly Brush PreviewKey = new SolidColorBrush(Color.FromRgb(43, 55, 75));
    private static readonly Brush PreviewDigits = new SolidColorBrush(Color.FromRgb(41, 76, 104));

    private void UpdateKeyboardPreview()
    {
        var draft = ReadKeyboardBindings();
        var assignments = KeyboardValues(draft);
        KeyboardDiagram.Children.Clear();
        foreach (var (button, x, y) in DiagramButtons)
        {
            int action = Array.IndexOf(assignments, button);
            var badge = XboxButtonBadge.Create(button, 24, action >= 0);
            badge.Opacity = action >= 0 ? 1 : 0.78;
            badge.ToolTip = action >= 0 ? keyboardOptions[action].Label.Text : ButtonName(button);
            Canvas.SetLeft(badge, x - badge.Width / 2);
            Canvas.SetTop(badge, y - badge.Height / 2);
            KeyboardDiagram.Children.Add(badge);
        }

        KeyboardPreview.Children.Clear();
        foreach (string row in new[] { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" })
        {
            var keys = new UniformGrid { Rows = 1 };
            foreach (char key in row)
                keys.Children.Add(PreviewTile(key.ToString(), char.IsDigit(key) ? PreviewDigits : PreviewKey));
            KeyboardPreview.Children.Add(keys);
        }
        var shortcuts = new Grid();
        foreach (double width in new[] { 0.82, 1, 2.35, 1, 1, 1 })
            shortcuts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width, GridUnitType.Star) });
        AddPreviewShortcut(shortcuts, "🌐", draft.Language, draft.SecondLanguage);
        AddPreviewShortcut(shortcuts, "⇧", draft.Shift);
        AddPreviewShortcut(shortcuts, T("Пробел", "Space"), draft.Space);
        AddPreviewShortcut(shortcuts, "⌫", draft.Erase);
        AddPreviewShortcut(shortcuts, "Enter");
        AddPreviewShortcut(shortcuts, "Esc");
        KeyboardPreview.Children.Add(shortcuts);
    }

    private static void AddPreviewShortcut(Grid row, string text, GamepadButtons button = GamepadButtons.None,
        GamepadButtons secondButton = GamepadButtons.None)
    {
        var tile = PreviewTile(text);
        if (button != GamepadButtons.None)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            var caption = tile.Child;
            tile.Child = null;
            panel.Children.Add(caption);
            var badge = XboxButtonBadge.Create(button, 11);
            badge.Margin = new Thickness(2, 0, 0, 0);
            panel.Children.Add(badge);
            if (secondButton != GamepadButtons.None)
            {
                var secondBadge = XboxButtonBadge.Create(secondButton, 11);
                secondBadge.Margin = new Thickness(2, 0, 0, 0);
                panel.Children.Add(secondBadge);
            }
            tile.Child = panel;
        }
        Grid.SetColumn(tile, row.Children.Count);
        row.Children.Add(tile);
    }

    private static Border PreviewTile(string text, Brush? background = null) => new()
    {
        Margin = new Thickness(1), Padding = new Thickness(1, 2, 1, 2), CornerRadius = new CornerRadius(3),
        Background = background ?? PreviewKey,
        Child = new TextBlock
        {
            Text = text, FontSize = 10, Foreground = Brushes.White, TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        }
    };
}
