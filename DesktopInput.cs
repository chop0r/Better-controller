using System.Runtime.InteropServices;

namespace PadControl;

internal sealed class DesktopInput
{
    private const uint LeftDown = 0x0002, LeftUp = 0x0004, RightDown = 0x0008, RightUp = 0x0010;
    private static readonly nuint ExtraInfo = 0x4243544C;
    private bool leftHeld;
    private bool rightHeld;
    private double x, y, wheel, horizontalWheel;

    internal bool Update(double leftX, double leftY, double rightX, double rightY,
        double speedFactor, bool left, bool right, double seconds)
    {
        var (cursorX, cursorY) = ApplyDeadZone(leftX, leftY);
        var (scrollX, scrollY) = ApplyDeadZone(rightX, rightY);
        x += cursorX * 1250 * speedFactor * seconds;
        y -= cursorY * 1250 * speedFactor * seconds;
        wheel += scrollY * 900 * seconds;
        horizontalWheel += scrollX * 900 * seconds;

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
        return leftReleased && rightReleased;
    }

    private static bool UpdateButton(ref bool held, bool desired, uint down, uint up)
    {
        if (held == desired)
            return true;
        if (!SendMouse(desired ? down : up))
            return false;

        held = desired;
        return true;
    }

    private static (double X, double Y) ApplyDeadZone(double x, double y)
    {
        const double deadZone = 0.20;
        double length = Math.Sqrt(x * x + y * y);
        if (length <= deadZone)
            return (0, 0);

        double scale = (Math.Min(length, 1) - deadZone) / ((1 - deadZone) * length);
        return (x * scale, y * scale);
    }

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
            Mouse = new MouseInput { X = x, Y = y, Data = data, Flags = flags, ExtraInfo = ExtraInfo }
        };
        return SendInput(1, in input, Marshal.SizeOf<Input>()) == 1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public MouseInput Mouse;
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
}
