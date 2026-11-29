using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace PadControl;

internal sealed class DesktopInput
{
    private const uint LeftDown = 0x0002, LeftUp = 0x0004, RightDown = 0x0008, RightUp = 0x0010;
    internal static readonly nuint ExtraInfo = 0x4243544C;
    internal bool IsLeftHeld => leftHeld;
    private bool leftHeld;
    private bool rightHeld;
    private readonly HashSet<ushort> heldKeys = [];
    private double x, y, wheel, horizontalWheel;

    internal bool Update(double leftX, double leftY, double rightX, double rightY,
        double speedFactor, double scrollFactor, double deadZone, bool left, bool right, double seconds)
    {
        var (cursorX, cursorY) = ApplyDeadZone(leftX, leftY, deadZone);
        var (scrollX, scrollY) = ApplyDeadZone(rightX, rightY, deadZone);
        x += cursorX * 1250 * speedFactor * seconds;
        y -= cursorY * 1250 * speedFactor * seconds;
        wheel += scrollY * 900 * scrollFactor * seconds;
        horizontalWheel += scrollX * 900 * scrollFactor * seconds;

        int dx = TakeSteps(ref x, 1);
        int dy = TakeSteps(ref y, 1);
        int vertical = TakeSteps(ref wheel, 120);
        int horizontal = TakeSteps(ref horizontalWheel, 120);
        return UpdateButton(ref leftHeld, left, LeftDown, LeftUp)
            && UpdateButton(ref rightHeld, right, RightDown, RightUp)
            && ((dx == 0 && dy == 0) || SendMouse(0x0001, dx, dy))
            && (vertical == 0 || SendMouse(0x0800, data: vertical))
            && (horizontal == 0 || SendMouse(0x1000, data: horizontal));
    }

    internal bool Release()
    {
        x = y = wheel = horizontalWheel = 0;
        bool leftReleased = UpdateButton(ref leftHeld, false, LeftDown, LeftUp);
        bool rightReleased = UpdateButton(ref rightHeld, false, RightDown, RightUp);
        foreach (ushort key in heldKeys.ToArray())
        {
            if (SendInputs(1, [Key(key, true)], Marshal.SizeOf<Input>()) == 1)
                heldKeys.Remove(key);
        }
        return leftReleased && rightReleased && heldKeys.Count == 0;
    }

    internal bool SendAction(ButtonAction action)
    {
        if (action == ButtonAction.OnScreenKeyboard)
        {
            try
            {
                using var keyboard = Process.Start(new ProcessStartInfo(
                    Path.Combine(Environment.SystemDirectory, "osk.exe")) { UseShellExecute = true });
                return true;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }

        var (key, modifier) = action switch
        {
            ButtonAction.Windows => (0x5B, 0),
            ButtonAction.SwitchWindow => (0x09, 0x12),
            ButtonAction.TaskView => (0x09, 0x5B),
            ButtonAction.Enter => (0x0D, 0),
            ButtonAction.Escape => (0x1B, 0),
            ButtonAction.Space => (0x20, 0),
            ButtonAction.Backspace => (0x08, 0),
            ButtonAction.Tab => (0x09, 0),
            ButtonAction.ArrowUp => (0x26, 0),
            ButtonAction.ArrowDown => (0x28, 0),
            ButtonAction.ArrowLeft => (0x25, 0),
            ButtonAction.ArrowRight => (0x27, 0),
            _ => (0, 0)
        };
        return key == 0 || SendKey((ushort)key, (ushort)modifier);
    }

    internal bool SendKey(ushort key, ushort modifier = 0)
    {
        Input[] events = modifier == 0
            ? [Key(key), Key(key, true)]
            : [Key(modifier), Key(key), Key(key, true), Key(modifier, true)];
        return SendKeyEvents(events);
    }

    internal bool SendCharacter(char value) =>
        SendKeyEvents([UnicodeKey(value, false), UnicodeKey(value, true)]);

    private static Input UnicodeKey(char value, bool up) => new()
    {
        Type = 1,
        Data = new InputData
        {
            Keyboard = new KeyboardInput
            {
                ScanCode = value, Flags = up ? 6u : 4u, ExtraInfo = ExtraInfo
            }
        }
    };

    private bool SendKeyEvents(Input[] events)
    {
        uint sent = SendInputs((uint)events.Length, events, Marshal.SizeOf<Input>());
        if (sent == events.Length)
            return true;

        for (int index = 0; index < sent; index++)
        {
            var item = events[index].Data.Keyboard;
            if ((item.Flags & 4) != 0)
            {
                if ((item.Flags & 2) == 0)
                    SendInputs(1, [UnicodeKey((char)item.ScanCode, true)], Marshal.SizeOf<Input>());
            }
            else if ((item.Flags & 2) == 0)
                heldKeys.Add(item.Key);
            else
                heldKeys.Remove(item.Key);
        }
        return false;
    }

    private static Input Key(ushort key, bool up = false) => new()
    {
        Type = 1,
        Data = new InputData
        {
            Keyboard = new KeyboardInput
            {
                Key = key, Flags = (up ? 2u : 0u) | (key is >= 0x25 and <= 0x28 or 0x5B ? 1u : 0u),
                ExtraInfo = ExtraInfo
            }
        }
    };

    private static bool UpdateButton(ref bool held, bool desired, uint down, uint up)
    {
        if (held == desired)
            return true;
        if (!SendMouse(desired ? down : up))
            return false;

        held = desired;
        return true;
    }

    private static (double X, double Y) ApplyDeadZone(double x, double y, double deadZone)
    {
        double length = Math.Sqrt(x * x + y * y);
        if (length <= deadZone)
            return (0, 0);

        double scale = (Math.Min(length, 1) - deadZone) / ((1 - deadZone) * length);
        return (x * scale, y * scale);
    }

    internal static bool IsStickNeutral(double x, double y, double deadZone) =>
        x * x + y * y <= deadZone * deadZone;

    private static int TakeSteps(ref double remainder, int step)
    {
        int whole = (int)(remainder / step) * step;
        remainder -= whole;
        return whole;
    }

    private static bool SendMouse(uint flags, int x = 0, int y = 0, int data = 0)
    {
        var input = new Input
        {
            Data = new InputData { Mouse = new MouseInput { X = x, Y = y, Data = data, Flags = flags, ExtraInfo = ExtraInfo } }
        };
        return SendInput(1, in input, Marshal.SizeOf<Input>()) == 1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort Key, ScanCode;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y, Data;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, in Input input, int size);

    [DllImport("user32.dll", EntryPoint = "SendInput", SetLastError = true)]
    private static extern uint SendInputs(uint count, [In] Input[] inputs, int size);
}
