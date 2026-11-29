using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PadControl;

public partial class MainWindow
{
    private static readonly (GamepadButtons Button, double LabelX, double LabelY, string Line)[] DiagramButtons =
    [
        (GamepadButtons.LB, 40, 36, "40,80 300,80 345,73 375,73"),
        (GamepadButtons.View, 40, 101, "40,145 294,145 314,125 423,125 464,165"),
        (GamepadButtons.LS, 40, 172, "40,216 300,216 351,165 375,165"),
        (GamepadButtons.RS, 40, 289, "40,333 420,333 511,242 565,242"),
        (GamepadButtons.RB, 755, 14, "755,58 686,58 671,73 626,73"),
        (GamepadButtons.Menu, 755, 67, "755,111 703,111 657,109 592,109 536,165"),
        (GamepadButtons.Y, 755, 120, "755,164 718,164 686,132 627,132"),
        (GamepadButtons.B, 755, 174, "755,218 714,218 661,164"),
        (GamepadButtons.A, 755, 228, "755,272 702,272 627,197"),
        (GamepadButtons.X, 755, 282, "755,326 690,326 595,231 595,164")
    ];
    private static readonly Brush PreviewKey = new SolidColorBrush(Color.FromRgb(43, 55, 75));
    private static readonly Brush PreviewDigits = new SolidColorBrush(Color.FromRgb(41, 76, 104));

    private void BuildKeyboardDiagram()
    {
        foreach (var (button, x, y, line) in DiagramButtons)
        {
            var points = PointCollection.Parse(line);
            var trace = new System.Windows.Shapes.Polyline { Points = points, Style = (Style)FindResource("Leader") };
            KeyboardDiagram.Children.Add(trace);
            Point endpoint = points[^1];
            var pin = new System.Windows.Shapes.Ellipse { Style = (Style)FindResource("Pin") };
            Canvas.SetLeft(pin, endpoint.X - 4);
            Canvas.SetTop(pin, endpoint.Y - 4);
            KeyboardDiagram.Children.Add(pin);

            var chooser = new ComboBox();
            System.Windows.Automation.AutomationProperties.SetName(chooser, ButtonName(button));
            chooser.SelectionChanged += (_, e) => ChangeKeyboardAssignment(chooser, e);
            keyboardOptions.Add(button, chooser);

            var badge = XboxButtonBadge.Create(button, 16, emphasized: true);
            badge.HorizontalAlignment = HorizontalAlignment.Left;
            badge.Margin = new Thickness(0, 0, 0, 3);
            var label = new StackPanel { Width = 205 };
            label.Children.Add(badge);
            label.Children.Add(chooser);
            Canvas.SetLeft(label, x);
            Canvas.SetTop(label, y);
            KeyboardDiagram.Children.Add(label);
        }
    }

    private void UpdateKeyboardPreview()
    {
        var draft = ReadKeyboardBindings();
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
