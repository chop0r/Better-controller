using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace PadControl;

internal sealed class KeyboardWindow : Window
{
    private static readonly string[] English = ["qwertyuiop", "asdfghjkl", "zxcvbnm,.", "-=/\\;'`[]"];
    private static readonly string[] Russian = ["йцукенгшщзхъ", "фывапролджэ", "ячсмитьбю.", "-=/\\,;ё!?"];
    private static readonly string[] Commands = ["RU/EN", "Shift", "Пробел", "⌫", "Enter", "Esc"];
    private static readonly Brush Normal = new SolidColorBrush(Color.FromRgb(43, 55, 75));
    private static readonly Brush Selected = new SolidColorBrush(Color.FromRgb(75, 108, 170));
    private readonly StackPanel keyRows = new();
    private readonly TextBlock heading = new() { FontSize = 20, Margin = new Thickness(0, 0, 0, 12) };
    private readonly List<List<Border>> keys = [];
    private readonly DesktopInput input;
    private readonly nint target;
    private GamepadButtons previous;
    private GamepadButtons direction;
    private TimeSpan repeatAt;
    private int row, column;
    private bool russian, shift, waitingForRelease = true, closed;

    internal KeyboardWindow(DesktopInput input, nint target)
    {
        this.input = input;
        this.target = target;
        Title = "Клавиатура Better-controller";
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
        layout.Children.Add(keyRows);
        layout.Children.Add(new TextBlock
        {
            Text = "Крестовина / левый стик · выбор     A · ввод     B · закрыть     X · стереть     Y · пробел     LB / RB · язык",
            Foreground = Brushes.LightSteelBlue, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0)
        });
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
        if (closed || target == 0 || ForegroundHandle != target)
            return false;
        var buttons = reading.Buttons;
        if (waitingForRelease)
        {
            waitingForRelease = buttons != GamepadButtons.None ||
                Math.Abs(reading.LeftThumbstickX) > 0.35 || Math.Abs(reading.LeftThumbstickY) > 0.35;
            return true;
        }

        var pressed = buttons & ~previous;
        previous = buttons;
        if (pressed.HasFlag(GamepadButtons.B))
            return false;
        if (pressed.HasFlag(GamepadButtons.LB) || pressed.HasFlag(GamepadButtons.RB))
            ChangeLanguage();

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
            keys[row][column].Background = Normal;
            row = Math.Clamp(row + vertical, 0, keys.Count - 1);
            column = Math.Clamp(column + horizontal, 0, keys[row].Count - 1);
            keys[row][column].Background = Selected;
            repeatAt = now + TimeSpan.FromMilliseconds(move == direction ? 110 : 310);
        }
        direction = move;

        return (!pressed.HasFlag(GamepadButtons.X) || input.SendKey(0x08)) &&
            (!pressed.HasFlag(GamepadButtons.Y) || input.SendKey(0x20)) &&
            (!pressed.HasFlag(GamepadButtons.A) || ActivateKey());
    }

    private void ChangeLanguage()
    {
        russian = !russian;
        Rebuild();
    }

    private bool ActivateKey()
    {
        if (row < keys.Count - 1)
        {
            var label = (string)((TextBlock)keys[row][column].Child).Text;
            bool sent = input.SendCharacter(label[0]);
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
            case 1: shift = !shift; Rebuild(); return true;
            case 2: return input.SendKey(0x20);
            case 3: return input.SendKey(0x08);
            case 4: return input.SendKey(0x0D);
            default: return input.SendKey(0x1B);
        }
    }

    private void Rebuild()
    {
        heading.Text = $"Клавиатура · {(russian ? "RU" : "EN")}{(shift ? " · Shift" : "")}";
        keyRows.Children.Clear();
        keys.Clear();
        AddRow((shift ? "!@#$%^&*()" : "1234567890").Select(value => value.ToString()));
        foreach (string letters in russian ? Russian : English)
            AddRow((shift ? letters.ToUpperInvariant() : letters).Select(value => value.ToString()));
        AddRow(Commands);
        column = Math.Min(column, keys[row].Count - 1);
        keys[row][column].Background = Selected;
    }

    private void AddRow(IEnumerable<string> labels)
    {
        var line = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        var items = new List<Border>();
        foreach (string label in labels)
        {
            var item = new Border
            {
                Background = Normal, CornerRadius = new CornerRadius(6), Margin = new Thickness(2),
                Height = 40, Child = new TextBlock
                {
                    Text = label, FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            items.Add(item);
            line.Children.Add(item);
        }
        keys.Add(items);
        keyRows.Children.Add(line);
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
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint hwnd, int index, nint style);
}
