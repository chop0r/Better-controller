using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Windows.Gaming.Input;

namespace PadControl;

public partial class MainWindow : Window
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly DispatcherTimer timer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(16)
    };
    private readonly DesktopInput input = new();
    private readonly ModeSwitch modeSwitch = new();
    private XboxController? controller;
    private TimeSpan nextScan, lastTick;
    private bool desktop, waitForNeutral = true, cleanupPending, closed;

    public MainWindow()
    {
        InitializeComponent();
        RefreshStatus();
        Gamepad.GamepadRemoved += OnGamepadRemoved;
        timer.Tick += Poll;
        timer.Start();
    }

    private void Poll(object? sender, EventArgs e)
    {
        TimeSpan now = clock.Elapsed;
        double seconds = Math.Min((now - lastTick).TotalSeconds, 0.05);
        lastTick = now;

        if (cleanupPending)
        {
            cleanupPending = !input.Release();
            if (cleanupPending)
                return;

            RefreshStatus();
        }

        try
        {
            if (now >= nextScan)
            {
                nextScan = now + TimeSpan.FromMilliseconds(300);
                if (controller is not null && XboxController.Find(controller.Id) is null)
                    Disconnect();

                if (controller is null && !cleanupPending)
                {
                    controller = XboxController.Find(null);
                    if (controller is not null)
                        RefreshStatus();
                }
            }

            if (controller is null)
                return;

            var reading = controller.Gamepad.GetCurrentReading();
            if (waitForNeutral)
            {
                waitForNeutral = !IsNeutral(reading);
                if (!waitForNeutral)
                    modeSwitch.Update(GamepadButtons.None, now);
                return;
            }

            if (modeSwitch.Update(reading.Buttons, now))
            {
                cleanupPending = !input.Release();
                desktop = !desktop && !cleanupPending;
                waitForNeutral = true;
                RefreshStatus();
                return;
            }

            if (!desktop)
                return;

            double speed = reading.LeftTrigger > 0.25 ? 0.28
                : reading.RightTrigger > 0.25 ? 1.75 : 1;
            if (!input.Update(reading.LeftThumbstickX, reading.LeftThumbstickY,
                reading.RightThumbstickX, reading.RightThumbstickY, speed,
                reading.Buttons.HasFlag(GamepadButtons.A), reading.Buttons.HasFlag(GamepadButtons.B), seconds))
            {
                ResetToGame();
                DeviceStatus.Text = "Windows отклонила эмуляцию ввода. Включите Desktop повторно.";
            }
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            Disconnect();
            DeviceStatus.Text = "Контроллер временно недоступен. Выполняется повторный поиск.";
        }
    }

    private void OnGamepadRemoved(object? sender, Gamepad removed)
    {
        _ = Dispatcher.InvokeAsync(() =>
        {
            if (!closed && Equals(controller?.Gamepad, removed))
                Disconnect();
        }, DispatcherPriority.Input);
    }

    private void Disconnect()
    {
        controller = null;
        ResetToGame();
    }

    private void ResetToGame()
    {
        desktop = false;
        waitForNeutral = true;
        modeSwitch.Reset();
        cleanupPending = !input.Release();
        RefreshStatus();
    }

    private static bool IsNeutral(GamepadReading reading) =>
        reading.Buttons == GamepadButtons.None &&
        reading.LeftTrigger < 0.20 && reading.RightTrigger < 0.20 &&
        reading.LeftThumbstickX * reading.LeftThumbstickX + reading.LeftThumbstickY * reading.LeftThumbstickY <= 0.04 &&
        reading.RightThumbstickX * reading.RightThumbstickX + reading.RightThumbstickY * reading.RightThumbstickY <= 0.04;

    private void RefreshStatus()
    {
        ModeStatus.Text = desktop ? "Desktop Mode" : "Game Mode";
        DeviceStatus.Text = cleanupPending ? "Ожидание отпускания кнопок мыши."
            : controller is null ? "Ожидание Microsoft Xbox One или Xbox Series."
            : $"{controller.Name} (045E:{controller.ProductId:X4})";
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        timer.Stop();
        Gamepad.GamepadRemoved -= OnGamepadRemoved;
        input.Release();
        base.OnClosed(e);
    }
}
