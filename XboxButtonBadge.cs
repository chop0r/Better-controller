using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PadControl;

internal static class XboxButtonBadge
{
    internal static Border Create(GamepadButtons button, double size = 16, bool emphasized = false)
    {
        var (label, color) = button switch
        {
            GamepadButtons.A => ("A", Color.FromRgb(133, 230, 139)),
            GamepadButtons.B => ("B", Color.FromRgb(255, 130, 136)),
            GamepadButtons.X => ("X", Color.FromRgb(121, 191, 255)),
            GamepadButtons.Y => ("Y", Color.FromRgb(255, 218, 117)),
            GamepadButtons.LS => ("L3", Color.FromRgb(210, 224, 250)),
            GamepadButtons.RS => ("R3", Color.FromRgb(210, 224, 250)),
            GamepadButtons.View => ("▣", Colors.White),
            GamepadButtons.Menu => ("☰", Colors.White),
            _ => (button.ToString(), Color.FromRgb(210, 224, 250))
        };
        bool round = button is GamepadButtons.A or GamepadButtons.B or GamepadButtons.X or GamepadButtons.Y;
        FrameworkElement face = button is GamepadButtons.View or GamepadButtons.Menu
            ? new Viewbox
            {
                Width = size * 0.68, Height = size * 0.68,
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(button == GamepadButtons.View
                        ? "M 1,1 H 8 V 4 H 4 V 8 H 1 Z M 4,4 H 11 V 11 H 4 Z"
                        : "M 1,2 H 11 M 1,6 H 11 M 1,10 H 11"),
                    Stroke = new SolidColorBrush(color), StrokeThickness = 1.25
                }
            }
            : new TextBlock
            {
                Text = label, FontSize = size * 0.62, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(color),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
        var badge = new Border
        {
            Width = round ? size : size * 1.55, Height = size,
            CornerRadius = new CornerRadius(round ? size / 2 : 4),
            Background = new SolidColorBrush(Color.FromRgb(17, 23, 35)),
            BorderBrush = new SolidColorBrush(emphasized || round ? color : Color.FromRgb(111, 138, 177)),
            BorderThickness = new Thickness(1),
            Child = face
        };
        System.Windows.Automation.AutomationProperties.SetName(badge, button.ToString());
        return badge;
    }

    internal static StackPanel Chord(GamepadButtons first, GamepadButtons second)
    {
        var visual = new StackPanel { Orientation = Orientation.Horizontal };
        visual.Children.Add(Create(first, 17));
        visual.Children.Add(new TextBlock
        {
            Text = "+", Foreground = Brushes.LightSteelBlue, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(5, 0, 5, 0)
        });
        visual.Children.Add(Create(second, 17));
        System.Windows.Automation.AutomationProperties.SetName(visual, $"{first} + {second}");
        return visual;
    }
}
