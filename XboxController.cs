using System.Runtime.InteropServices;

namespace PadControl;

[Flags]
internal enum GamepadButtons : uint
{
    None = 0,
    Menu = 1,
    View = 2,
    A = 4,
    B = 8,
    X = 16,
    Y = 32,
    LB = 64,
    RB = 128,
    Up = 256,
    Down = 512,
    Left = 1024,
    Right = 2048,
    LS = 1 << 12,
    RS = 1 << 13,
    Guide = 1 << 14,
    Share = 1 << 15,
    LT = 1 << 16,
    RT = 1 << 17
}

internal struct GamepadReading
{
    public GamepadButtons Buttons;
    public GamepadButtons DisplayButtons;
    public float LeftTrigger, RightTrigger, LeftThumbstickX, LeftThumbstickY, RightThumbstickX, RightThumbstickY;
}

internal sealed class XboxController : IDisposable
{
    private const uint InitGamepad = 0x00002000;
    private const string Sdl = "SDL3";
    private enum Button
    {
        South = 0, East = 1, West = 2, North = 3, Back = 4, Guide, Start,
        LeftStick, RightStick, LeftShoulder, RightShoulder, Up, Down, Left, Right, Misc1
    }
    private enum Axis { LeftX, LeftY, RightX, RightY, LeftTrigger, RightTrigger }
    private nint gamepad;
    private ushort productId;
    private long nextScan;
    private long nextPulseAt;
    private int pulsesRemaining;
    private ushort pulseLow, pulseHigh;
    private uint pulseDuration;

    internal XboxController()
    {
        // Raw Input/HIDAPI can receive controller input without a foreground window.
        SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
        SDL_SetHint("SDL_JOYSTICK_WGI", "0");
        SDL_SetHint("SDL_JOYSTICK_HIDAPI_STEAM", "0");
        if (!SDL_InitSubSystem(InitGamepad))
        {
            throw new InvalidOperationException(Marshal.PtrToStringUTF8(SDL_GetError()));
        }

        // The WPF dispatcher owns the Windows message loop. Read snapshots explicitly.
        SDL_SetGamepadEventsEnabled(false);
        SDL_SetJoystickEventsEnabled(false);
    }

    internal static bool IsSupported(ushort vendor, ushort product) =>
        vendor == 0x045e && product is
            0x02d1 or 0x02dd or 0x02e0 or 0x02e3 or 0x02ea or 0x02fd or 0x02ff or
            0x0b00 or 0x0b05 or 0x0b12 or 0x0b13 or 0x0b20 or 0x0b22;

    internal bool TryRead(out GamepadReading state, out ushort product, out bool changed)
    {
        SDL_UpdateGamepads();
        changed = false;
        if (gamepad != 0 && !SDL_GamepadConnected(gamepad))
        {
            CloseGamepad();
            nextScan = 0;
        }

        long now = Environment.TickCount64;
        if (gamepad == 0 && now >= nextScan)
        {
            nextScan = now + 300;
            changed = OpenXbox();
        }

        product = productId;
        state = default;
        if (gamepad == 0)
            return false;

        if (pulsesRemaining > 0 && now >= nextPulseAt)
            SendRumblePulse(now);

        if (SDL_GetGamepadButton(gamepad, Button.South)) state.Buttons |= GamepadButtons.A;
        if (SDL_GetGamepadButton(gamepad, Button.East)) state.Buttons |= GamepadButtons.B;
        if (SDL_GetGamepadButton(gamepad, Button.West)) state.Buttons |= GamepadButtons.X;
        if (SDL_GetGamepadButton(gamepad, Button.North)) state.Buttons |= GamepadButtons.Y;
        if (SDL_GetGamepadButton(gamepad, Button.Back)) state.Buttons |= GamepadButtons.View;
        if (SDL_GetGamepadButton(gamepad, Button.Start)) state.Buttons |= GamepadButtons.Menu;
        if (SDL_GetGamepadButton(gamepad, Button.LeftShoulder)) state.Buttons |= GamepadButtons.LB;
        if (SDL_GetGamepadButton(gamepad, Button.RightShoulder)) state.Buttons |= GamepadButtons.RB;
        if (SDL_GetGamepadButton(gamepad, Button.Up)) state.Buttons |= GamepadButtons.Up;
        if (SDL_GetGamepadButton(gamepad, Button.Down)) state.Buttons |= GamepadButtons.Down;
        if (SDL_GetGamepadButton(gamepad, Button.Left)) state.Buttons |= GamepadButtons.Left;
        if (SDL_GetGamepadButton(gamepad, Button.Right)) state.Buttons |= GamepadButtons.Right;
        state.LeftThumbstickX = SDL_GetGamepadAxis(gamepad, Axis.LeftX) / 32768f;
        state.LeftThumbstickY = -SDL_GetGamepadAxis(gamepad, Axis.LeftY) / 32768f;
        state.RightThumbstickX = SDL_GetGamepadAxis(gamepad, Axis.RightX) / 32768f;
        state.RightThumbstickY = -SDL_GetGamepadAxis(gamepad, Axis.RightY) / 32768f;
        state.LeftTrigger = SDL_GetGamepadAxis(gamepad, Axis.LeftTrigger) / 32767f;
        state.RightTrigger = SDL_GetGamepadAxis(gamepad, Axis.RightTrigger) / 32767f;
        state.DisplayButtons = state.Buttons;
        if (SDL_GetGamepadButton(gamepad, Button.LeftStick)) state.DisplayButtons |= GamepadButtons.LS;
        if (SDL_GetGamepadButton(gamepad, Button.RightStick)) state.DisplayButtons |= GamepadButtons.RS;
        if (SDL_GetGamepadButton(gamepad, Button.Guide)) state.DisplayButtons |= GamepadButtons.Guide;
        if (SDL_GetGamepadButton(gamepad, Button.Misc1)) state.DisplayButtons |= GamepadButtons.Share;
        if (state.LeftTrigger > 0.25) state.DisplayButtons |= GamepadButtons.LT;
        if (state.RightTrigger > 0.25) state.DisplayButtons |= GamepadButtons.RT;
        return true;
    }

    private bool OpenXbox()
    {
        nint ids = SDL_GetGamepads(out int count);
        try
        {
            for (int index = 0; ids != 0 && index < count; index++)
            {
                uint id = unchecked((uint)Marshal.ReadInt32(ids, index * sizeof(uint)));
                ushort product = SDL_GetGamepadProductForID(id);
                if (!IsSupported(SDL_GetGamepadVendorForID(id), product))
                    continue;

                gamepad = SDL_OpenGamepad(id);
                if (gamepad != 0)
                {
                    productId = product;
                    return true;
                }
            }

            return false;
        }
        finally
        {
            SDL_free(ids);
        }
    }

    internal void PulseModeChange(bool desktop) =>
        StartRumble(desktop ? 3 : 2, ushort.MaxValue, 54000, 115);

    internal void PulseKeyboardOpen() => StartRumble(2, 33000, 28500, 100);

    private void StartRumble(int count, ushort low, ushort high, uint duration)
    {
        if (gamepad == 0)
            return;

        pulsesRemaining = count;
        pulseLow = low;
        pulseHigh = high;
        pulseDuration = duration;
        SendRumblePulse(Environment.TickCount64);
    }

    private void SendRumblePulse(long now)
    {
        pulsesRemaining = SDL_RumbleGamepad(gamepad, pulseLow, pulseHigh, pulseDuration)
            ? pulsesRemaining - 1 : 0;
        nextPulseAt = now + pulseDuration + 65;
    }

    private void CloseGamepad()
    {
        if (gamepad != 0)
        {
            SDL_RumbleGamepad(gamepad, 0, 0, 0);
            SDL_CloseGamepad(gamepad);
        }
        pulsesRemaining = 0;
        gamepad = 0;
        productId = 0;
    }

    public void Dispose()
    {
        CloseGamepad();
        SDL_QuitSubSystem(InitGamepad);
    }

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SDL_InitSubSystem(uint flags);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_QuitSubSystem(uint flags);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint SDL_GetError();

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetGamepadEventsEnabled([MarshalAs(UnmanagedType.I1)] bool enabled);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetJoystickEventsEnabled([MarshalAs(UnmanagedType.I1)] bool enabled);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_UpdateGamepads();

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint SDL_GetGamepads(out int count);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern ushort SDL_GetGamepadProductForID(uint instanceId);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern ushort SDL_GetGamepadVendorForID(uint instanceId);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint SDL_OpenGamepad(uint instanceId);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_CloseGamepad(nint gamepad);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SDL_GamepadConnected(nint gamepad);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SDL_GetGamepadButton(nint gamepad, Button button);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern short SDL_GetGamepadAxis(nint gamepad, Axis axis);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_free(nint memory);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SDL_RumbleGamepad(nint gamepad, ushort low, ushort high, uint durationMs);
}
