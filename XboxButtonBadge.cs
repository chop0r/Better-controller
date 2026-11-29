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
        return new Border
        {
            Width = round ? size : size * 1.55, Height = size,
            CornerRadius = new CornerRadius(round ? size / 2 : 4),
            Background = new SolidColorBrush(Color.FromRgb(17, 23, 35)),
            BorderBrush = new SolidColorBrush(emphasized || round ? color : Color.FromRgb(111, 138, 177)),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = label, FontSize = size * 0.62, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(color),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            }
        };
    }
}
