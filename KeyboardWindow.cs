using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Effects;

namespace PadControl;

internal sealed class KeyboardWindow : Window
{
    private static readonly string[] English = ["qwertyuiop", "asdfghjkl", "zxcvbnm,.", "-=/\\;'`[]"];
    private static readonly string[] Russian = ["йцукенгшщзхъ", "фывапролджэ", "ячсмитьбю.", "-=/\\,;ё!?"];
    private static readonly Brush Normal = new SolidColorBrush(Color.FromRgb(43, 55, 75));
    private static readonly Brush Numbers = new SolidColorBrush(Color.FromRgb(41, 76, 104));
    private static readonly Brush Selected = new SolidColorBrush(Color.FromRgb(75, 108, 170));
    private readonly StackPanel keyRows = new();
    private readonly Canvas pointerLayer = new() { IsHitTestVisible = false, ClipToBounds = true };
    private readonly Ellipse pointer = new()
    {
        Width = 17, Height = 17, Stroke = Brushes.White, StrokeThickness = 2,
        Fill = new SolidColorBrush(Color.FromArgb(150, 113, 189, 255)),
        Effect = new DropShadowEffect { Color = Color.FromRgb(113, 189, 255), BlurRadius = 14, ShadowDepth = 0, Opacity = 1 },
        Visibility = Visibility.Collapsed
    };
    private readonly TextBlock heading = new() { FontSize = 20, Margin = new Thickness(0, 0, 0, 12) };
    private readonly List<List<Border>> keys = [];
    private readonly DesktopInput input;
    private readonly nint target;
    private readonly KeyboardBindings bindings;
    private readonly bool english;
    private readonly Action<bool>? onLayoutChanged;
    private GamepadButtons previous;
    private GamepadButtons direction;
    private TimeSpan repeatAt;
    private TimeSpan lastFrame;
    private TimeSpan? lastShift;
    private int row, column;
    private bool russian, shift, caps, waitingForRelease = true, closed;

    internal KeyboardWindow(DesktopInput input, nint target, KeyboardBindings? bindings = null, bool english = false,
        bool russianLayout = false, Action<bool>? onLayoutChanged = null)
    {
        this.input = input;
        this.target = target;
        this.bindings = bindings ?? new();
        this.english = english;
        russian = russianLayout;
        this.onLayoutChanged = onLayoutChanged;
        Title = english ? "Better-controller keyboard" : "Клавиатура Better-controller";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        ShowInTaskbar = false;
        Topmost = true;
        Width = 820;
        SizeToContent = SizeToContent.Height;
        Background = new SolidColorBrush(Color.FromRgb(18, 24, 35));
        Foreground = Brushes.White;
        FontFamily = new FontFamily("Segoe UI");
        var layout = new StackPanel { Margin = new Thickness(20) };
        layout.Children.Add(heading);
        var surface = new Grid();
        surface.Children.Add(keyRows);
        surface.Children.Add(pointerLayer);
        pointerLayer.Children.Add(pointer);
        layout.Children.Add(surface);
        var hints = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        AddHint(hints, english ? "✚ / left stick · select" : "✚ / левый стик · выбор");
        AddHint(hints, english ? "Right stick · pointer" : "Правый стик · курсор");
        AddHint(hints, english ? "type" : "ввод", this.bindings.Select);
        AddHint(hints, english ? "/ Esc · close" : "/ Esc · закрыть", this.bindings.Close);
        layout.Children.Add(hints);
        Content = layout;
        Rebuild();

        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (GetMonitorInfo(MonitorFromWindow(target, 2), ref monitor))
        {
            uint dpi = GetDpiForWindow(target);
            double scale = (dpi == 0 ? 96 : dpi) / 96d;
            int workWidth = monitor.Work.Right - monitor.Work.Left;
            Width = Math.Min(Width, workWidth / scale - 24);
            var handle = new WindowInteropHelper(this).EnsureHandle();
            SetWindowPos(handle, 0, monitor.Work.Left + 12, monitor.Work.Top + 12, 0, 0, 0x0015);
            Loaded += (_, _) =>
            {
                var source = PresentationSource.FromVisual(this);
                double factor = source?.CompositionTarget?.TransformToDevice.M11 ?? scale;
                int width = (int)Math.Ceiling(ActualWidth * factor);
                int height = (int)Math.Ceiling(ActualHeight * factor);
                SetWindowPos(handle, 0, monitor.Work.Left + (workWidth - width) / 2,
                    Math.Max(monitor.Work.Top, monitor.Work.Bottom - height - 24), 0, 0, 0x0015);
            };
        }
    }

    internal static nint ForegroundHandle => GetForegroundWindow();

    internal bool Update(GamepadReading reading, TimeSpan now)
    {
        if (closed || target == 0 || ForegroundHandle != target || GetAsyncKeyState(0x1B) < 0)
            return false;
        double seconds = Math.Clamp((now - lastFrame).TotalSeconds, 0, 0.05);
        lastFrame = now;
        var buttons = reading.Buttons | (reading.DisplayButtons & (GamepadButtons.LS | GamepadButtons.RS));
        if (waitingForRelease)
        {
            waitingForRelease = buttons != GamepadButtons.None ||
                Math.Abs(reading.LeftThumbstickX) > 0.35 || Math.Abs(reading.LeftThumbstickY) > 0.35;
            return true;
        }

        var pressed = buttons & ~previous;
        previous = buttons;
        if ((pressed & bindings.Close) != 0)
            return false;
        if ((pressed & (bindings.Language | bindings.SecondLanguage)) != 0)
            ChangeLanguage();
        if ((pressed & bindings.Shift) != 0)
            ToggleShift(now);

        var move = buttons & (GamepadButtons.Up | GamepadButtons.Down | GamepadButtons.Left | GamepadButtons.Right);
        if (move == GamepadButtons.None)
        {
            if (Math.Abs(reading.LeftThumbstickX) >= Math.Abs(reading.LeftThumbstickY) &&
                Math.Abs(reading.LeftThumbstickX) > 0.55)
                move = reading.LeftThumbstickX < 0 ? GamepadButtons.Left : GamepadButtons.Right;
            else if (Math.Abs(reading.LeftThumbstickY) > 0.55)
                move = reading.LeftThumbstickY > 0 ? GamepadButtons.Up : GamepadButtons.Down;
        }
        if (move != GamepadButtons.None && (move != direction || now >= repeatAt))
        {
            int vertical = move.HasFlag(GamepadButtons.Up) ? -1 : move.HasFlag(GamepadButtons.Down) ? 1 : 0;
            int horizontal = move.HasFlag(GamepadButtons.Left) ? -1 : move.HasFlag(GamepadButtons.Right) ? 1 : 0;
            pointer.Visibility = Visibility.Collapsed;
            SelectKey(row + vertical, column + horizontal);
            repeatAt = now + TimeSpan.FromMilliseconds(move == direction ? 110 : 310);
        }
        direction = move;
        if (move == GamepadButtons.None)
            MovePointer(reading.RightThumbstickX, reading.RightThumbstickY, seconds);

        return ((pressed & bindings.Erase) == 0 || input.SendKey(0x08)) &&
            ((pressed & bindings.Space) == 0 || input.SendKey(0x20)) &&
            ((pressed & bindings.Select) == 0 || ActivateKey(now));
    }

    private void SelectKey(int nextRow, int nextColumn)
    {
        keys[row][column].Background = row == 0 ? Numbers : Normal;
        row = Math.Clamp(nextRow, 0, keys.Count - 1);
        column = Math.Clamp(nextColumn, 0, keys[row].Count - 1);
        keys[row][column].Background = Selected;
    }

    private void MovePointer(double x, double y, double seconds)
    {
        double length = Math.Sqrt(x * x + y * y);
        const double deadZone = 0.22;
        if (length <= deadZone || !keyRows.IsArrangeValid ||
            pointerLayer.ActualWidth < 17 || pointerLayer.ActualHeight < 17)
            return;
        const double radius = 8.5;
        Point point;
        if (pointer.Visibility != Visibility.Visible)
        {
            var focused = keys[row][column];
            point = focused.TranslatePoint(new Point(focused.ActualWidth / 2, focused.ActualHeight / 2), pointerLayer);
            pointer.Visibility = Visibility.Visible;
        }
        else
        {
            point = new Point(Canvas.GetLeft(pointer) + radius, Canvas.GetTop(pointer) + radius);
        }
        double speed = 740 * Math.Clamp((length - deadZone) / (1 - deadZone), 0, 1) * seconds / length;
        point.X = Math.Clamp(point.X + x * speed, radius, pointerLayer.ActualWidth - radius);
        point.Y = Math.Clamp(point.Y - y * speed, radius, pointerLayer.ActualHeight - radius);
        Canvas.SetLeft(pointer, point.X - radius);
        Canvas.SetTop(pointer, point.Y - radius);
        for (int nextRow = 0; nextRow < keyRows.Children.Count; nextRow++)
        {
            var line = (FrameworkElement)keyRows.Children[nextRow];
            Point local = pointerLayer.TranslatePoint(point, line);
            if (local.Y < 0 || local.Y >= line.ActualHeight || line.ActualWidth <= 0)
                continue;
            var rowKeys = keys[nextRow];
            for (int index = 0; index < rowKeys.Count; index++)
            {
                var key = rowKeys[index];
                Point keyPoint = pointerLayer.TranslatePoint(point, key);
                if (keyPoint.X <= key.ActualWidth + key.Margin.Right || index == rowKeys.Count - 1)
                {
                    SelectKey(nextRow, index);
                    break;
                }
            }
            break;
        }
    }

    private void ChangeLanguage()
    {
        russian = !russian;
        Rebuild();
        onLayoutChanged?.Invoke(russian);
    }

    private bool ActivateKey(TimeSpan now)
    {
        if (row < keys.Count - 1)
        {
            bool sent = input.SendCharacter(((string)keys[row][column].Tag)[0]);
            lastShift = null;
            if (shift)
            {
                shift = false;
                Rebuild();
            }
            return sent;
        }

        switch (column)
        {
            case 0: ChangeLanguage(); return true;
            case 1: ToggleShift(now); return true;
            case 2: return input.SendKey(0x20);
            case 3: return input.SendKey(0x08);
            case 4: return input.SendKey(0x0D);
            default: return input.SendKey(0x1B);
        }
    }

    private void ToggleShift(TimeSpan now)
    {
        if (caps)
        {
            caps = false;
            lastShift = null;
        }
        else if (lastShift is { } previousShift && now - previousShift <= TimeSpan.FromMilliseconds(420))
        {
            caps = true;
            shift = false;
            lastShift = null;
        }
        else
        {
            shift = !shift;
            lastShift = shift ? now : null;
        }
        Rebuild();
    }

    private void Rebuild()
    {
        heading.Text = (english ? "Keyboard" : "Клавиатура") + (caps ? " · Caps Lock" : shift ? " · Shift" : "");
        keyRows.Children.Clear();
        keys.Clear();
        AddRow((shift ? "!@#$%^&*()" : "1234567890").Select(value => value.ToString()), Numbers);
        foreach (string letters in russian ? Russian : English)
            AddRow((shift ^ caps ? letters.ToUpperInvariant() : letters).Select(value => value.ToString()));
        AddRow(["🌐", caps ? "⇧ Caps" : "⇧", english ? "Space" : "Пробел", "⌫", "Enter", "Esc"], shortcuts: true);
        column = Math.Min(column, keys[row].Count - 1);
        keys[row][column].Background = Selected;
    }

    private void AddRow(IEnumerable<string> labels, Brush? background = null, bool shortcuts = false)
    {
        Panel line = shortcuts ? new Grid() : new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        if (line is Grid commands)
        {
            foreach (double width in new[] { 0.82, 1, 2.35, 1, 1, 1 })
                commands.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width, GridUnitType.Star) });
        }
        var items = new List<Border>();
        foreach (string label in labels)
        {
            var item = new Border
            {
                Background = background ?? Normal, CornerRadius = new CornerRadius(6), Margin = new Thickness(2),
                Height = shortcuts ? 47 : 40, Tag = label, Child = shortcuts ? ShortcutFace(label, items.Count) : new TextBlock
                {
                    Text = label, FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            if (shortcuts)
                Grid.SetColumn(item, items.Count);
            items.Add(item);
            line.Children.Add(item);
        }
        keys.Add(items);
        keyRows.Children.Add(line);
    }

    private Grid ShortcutFace(string label, int index)
    {
        var face = new Grid();
        face.Children.Add(new TextBlock
        {
            Text = label, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, index == 0 ? 10 : 0)
        });
        if (index == 0)
        {
            AddBadge(face, bindings.Language, HorizontalAlignment.Left);
            AddBadge(face, bindings.SecondLanguage, HorizontalAlignment.Right);
            face.Children.Add(new TextBlock
            {
                Text = russian ? "RU" : "EN", FontSize = 9, Foreground = Brushes.LightSteelBlue,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 3)
            });
        }
        else if (index is 1 or 2 or 3)
        {
            AddBadge(face, index switch { 1 => bindings.Shift, 2 => bindings.Space, _ => bindings.Erase },
                HorizontalAlignment.Right);
        }
        return face;
    }

    private static void AddBadge(Grid face, GamepadButtons button, HorizontalAlignment side)
    {
        if (button == GamepadButtons.None)
            return;
        var badge = XboxButtonBadge.Create(button);
        badge.Margin = new Thickness(3);
        badge.HorizontalAlignment = side;
        badge.VerticalAlignment = VerticalAlignment.Top;
        face.Children.Add(badge);
    }

    private static void AddHint(WrapPanel hints, string text, GamepadButtons button = GamepadButtons.None)
    {
        var hint = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 15, 3) };
        if (button != GamepadButtons.None)
        {
            var badge = XboxButtonBadge.Create(button, 14);
            badge.Margin = new Thickness(0, 0, 4, 0);
            hint.Children.Add(badge);
        }
        hint.Children.Add(new TextBlock { Text = text, Foreground = Brushes.LightSteelBlue, VerticalAlignment = VerticalAlignment.Center });
        hints.Children.Add(hint);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        nint handle = new WindowInteropHelper(this).Handle;
        SetWindowLongPtr(handle, -20, GetWindowLongPtr(handle, -20) | 0x08000080);
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        base.OnClosed(e);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint hwnd, int index, nint style);
}
