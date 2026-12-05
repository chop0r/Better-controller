using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace PadControl;

public partial class MainWindow : Window
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly DispatcherTimer timer = new(DispatcherPriority.Input)
    {
        Interval = TimeSpan.FromMilliseconds(16)
    };
    private readonly DesktopInput input = new();
    private readonly ModeSwitch modeSwitch = new(GamepadButtons.View | GamepadButtons.Menu, TimeSpan.FromSeconds(1));
    private readonly ModeSwitch keyboardShortcut = new(GamepadButtons.View | GamepadButtons.Y, TimeSpan.Zero);
    private ModeSwitch windowShortcut = CreateWindowShortcut(false);
    private KeyboardWindow? keyboard;
    private bool shortcutInProgress;
    private readonly XboxController? controller;
    private ControllerSettings settings;
    private GamepadButtons previousButtons;
    private GamepadButtons litButtons;
    private readonly (GamepadButtons Button, UIElement Indicator)[] buttonIndicators;
    private static readonly (ButtonAction Action, string Label)[] Actions =
    [
        (ButtonAction.None, "Без действия"),
        (ButtonAction.LeftClick, "Левая кнопка мыши"),
        (ButtonAction.RightClick, "Правая кнопка мыши"),
        (ButtonAction.Windows, "Win · Пуск"),
        (ButtonAction.SwitchWindow, "Alt + Tab · Смена окна"),
        (ButtonAction.TaskView, "Win + Tab · Все окна"),
        (ButtonAction.OnScreenKeyboard, "Экранная клавиатура Windows"),
        (ButtonAction.BetterKeyboard, "Клавиатура Better-controller"),
        (ButtonAction.Enter, "Enter"),
        (ButtonAction.Escape, "Esc"),
        (ButtonAction.Space, "Пробел"),
        (ButtonAction.Backspace, "Backspace"),
        (ButtonAction.Tab, "Tab"),
        (ButtonAction.ArrowUp, "↑"),
        (ButtonAction.ArrowDown, "↓"),
        (ButtonAction.ArrowLeft, "←"),
        (ButtonAction.ArrowRight, "→")
    ];
    private ushort productId;
    private TimeSpan lastTick;
    private bool desktop, waitForNeutral = true, cleanupPending;

    public MainWindow()
    {
        InitializeComponent();
        buttonIndicators =
        [
            (GamepadButtons.LT, GlowLT),
            (GamepadButtons.RT, GlowRT),
            (GamepadButtons.LB, GlowLB),
            (GamepadButtons.RB, GlowRB),
            (GamepadButtons.LS, GlowLS),
            (GamepadButtons.RS, GlowRS),
            (GamepadButtons.Guide, GlowGuide),
            (GamepadButtons.View, GlowView),
            (GamepadButtons.Menu, GlowMenu),
            (GamepadButtons.Share, GlowShare),
            (GamepadButtons.Y, GlowY),
            (GamepadButtons.B, GlowB),
            (GamepadButtons.A, GlowA),
            (GamepadButtons.X, GlowX),
            (GamepadButtons.Up, GlowUp),
            (GamepadButtons.Down, GlowDown),
            (GamepadButtons.Left, GlowLeft),
            (GamepadButtons.Right, GlowRight),
        ];
        settings = ControllerSettings.Load(out var warning);
        InitializeSettings();
        InitializeSettingsPages();
        InitializeTray();
        SaveStatus.Text = warning is null ? null : T(warning, "Could not read the saved settings. Defaults were loaded.");
        try
        {
            AutoStartup.IsChecked = WindowsStartup.IsEnabled();
            if (!settings.StartupPromptAnswered && AutoStartup.IsChecked != true)
                StartupPrompt.Visibility = Visibility.Visible;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            AutoStartup.IsEnabled = false;
            SaveStatus.Text = T("Не удалось прочитать настройку автозапуска Windows.", "Could not read Windows startup settings.");
        }
        RefreshStatus();
        try
        {
            controller = new XboxController();
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            DeviceStatus.Text = T("Не удалось запустить чтение Xbox через SDL.", "Could not initialize Xbox input through SDL.") + $" {error.Message}";
            return;
        }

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
            if (!controller!.TryRead(out var reading, out ushort product, out bool changed))
            {
                if (productId != 0)
                    Disconnect();
                return;
            }

            UpdateButtonIndicators(reading.DisplayButtons);
            double deadZone = settings.DeadZone / 100;
            UpdateStickDirection(LeftStickDirection, LeftStickRotation,
                reading.LeftThumbstickX, reading.LeftThumbstickY, deadZone);
            UpdateStickDirection(RightStickDirection, RightStickRotation,
                reading.RightThumbstickX, reading.RightThumbstickY, deadZone);
            if (changed || productId != product)
            {
                productId = product;
                ResetToGame();
                return;
            }

            bool modeChordHeld = (reading.Buttons & (GamepadButtons.View | GamepadButtons.Menu)) ==
                (GamepadButtons.View | GamepadButtons.Menu);
            if (!modeChordHeld && windowShortcut.Update(reading.Buttons, now))
            {
                ShowControllerWindow();
                return;
            }

            if (keyboard is not null)
            {
                if (!keyboard.Update(reading, now))
                    CloseKeyboard();
                return;
            }

            if (waitForNeutral)
            {
                waitForNeutral = !IsNeutral(reading);
                if (!waitForNeutral)
                {
                    previousButtons = GamepadButtons.None;
                    modeSwitch.Update(GamepadButtons.None, now);
                    keyboardShortcut.Update(GamepadButtons.None, now);
                    windowShortcut.Update(GamepadButtons.None, now);
                    shortcutInProgress = false;
                }
                return;
            }

            // Track the mode chord before the View guard suppresses desktop actions.
            if (modeSwitch.Update(reading.Buttons, now))
            {
                cleanupPending = !input.Release();
                bool wasDesktop = desktop;
                desktop = !desktop && !cleanupPending;
                if (desktop != wasDesktop)
                    controller.PulseModeChange(desktop);
                waitForNeutral = true;
                RefreshStatus();
                return;
            }

            if (!modeChordHeld && keyboardShortcut.Update(reading.Buttons, now))
            {
                OpenKeyboard();
                return;
            }

            // The other button in a View chord is reserved until both are released.
            if (reading.Buttons.HasFlag(GamepadButtons.View))
            {
                if (!shortcutInProgress)
                    cleanupPending = !input.Release();
                shortcutInProgress = true;
                return;
            }
            if (shortcutInProgress)
            {
                waitForNeutral = true;
                return;
            }

            if (!desktop)
                return;

            double speed = reading.LeftTrigger > 0.25 ? 0.28
                : reading.RightTrigger > 0.25 ? 1.75 : 1;
            GamepadButtons activeButtons = reading.Buttons |
                (reading.DisplayButtons & (GamepadButtons.LS | GamepadButtons.RS));
            var (cursorX, cursorY, scrollX, scrollY) = settings.SwapSticks
                ? (reading.RightThumbstickX, reading.RightThumbstickY, reading.LeftThumbstickX, reading.LeftThumbstickY)
                : (reading.LeftThumbstickX, reading.LeftThumbstickY, reading.RightThumbstickX, reading.RightThumbstickY);
            if (!input.Update(cursorX, cursorY, scrollX, scrollY, speed * settings.CursorSpeed / 100,
                settings.ScrollSpeed / 100, settings.DeadZone / 100,
                settings.IsDown(activeButtons, ButtonAction.LeftClick),
                settings.IsDown(activeButtons, ButtonAction.RightClick), seconds) ||
                !SendNewActions(activeButtons))
            {
                ResetToGame();
                DeviceStatus.Text = T("Windows отклонила эмуляцию ввода. Включите Desktop повторно.",
                    "Windows rejected simulated input. Enable Desktop Mode again.");
            }
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            Disconnect();
            DeviceStatus.Text = T("Контроллер временно недоступен. Выполняется повторный поиск.",
                "Controller temporarily unavailable. Searching again.");
        }
    }

    private void Disconnect()
    {
        UpdateButtonIndicators(GamepadButtons.None);
        LeftStickDirection.Visibility = Visibility.Collapsed;
        RightStickDirection.Visibility = Visibility.Collapsed;
        productId = 0;
        ResetToGame();
    }

    private static void UpdateStickDirection(UIElement indicator, RotateTransform rotation,
        double x, double y, double deadZone)
    {
        if (DesktopInput.IsStickNeutral(x, y, deadZone))
        {
            indicator.Visibility = Visibility.Collapsed;
            return;
        }

        double sector = Math.Floor(Math.Atan2(x, y) * 4 / Math.PI + 0.5);
        rotation.Angle = sector * 45;
        indicator.Visibility = Visibility.Visible;
    }

    private void UpdateButtonIndicators(GamepadButtons pressed)
    {
        GamepadButtons changed = litButtons ^ pressed;
        if (changed == GamepadButtons.None)
            return;

        foreach (var (button, indicator) in buttonIndicators)
        {
            if ((changed & button) != 0)
                indicator.Visibility = (pressed & button) != 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        litButtons = pressed;
    }

    private static ModeSwitch CreateWindowShortcut(bool right) =>
        new(GamepadButtons.View | (right ? GamepadButtons.RB : GamepadButtons.LB), TimeSpan.FromSeconds(1));

    private void OpenKeyboard()
    {
        waitForNeutral = true;
        cleanupPending = !input.Release();
        nint foreground = KeyboardWindow.ForegroundHandle;
        if (cleanupPending || foreground == 0)
            return;

        keyboard = new KeyboardWindow(input, foreground, settings.Keyboard, settings.EnglishInterface,
            settings.RussianKeyboardLayout, RememberKeyboardLayout);
        keyboard.Show();
        controller?.PulseKeyboardOpen();
        RefreshStatus();
    }

    private void CloseKeyboard()
    {
        keyboard?.Close();
        keyboard = null;
        cleanupPending = !input.Release();
        waitForNeutral = true;
        RefreshStatus();
    }

    private bool SendNewActions(GamepadButtons current)
    {
        var previous = previousButtons;
        previousButtons = current;
        if (current == previous)
            return true;

        foreach (var (action, _) in Actions)
        {
            if (action <= ButtonAction.RightClick ||
                !settings.IsDown(current, action) || settings.IsDown(previous, action))
                continue;
            if (action == ButtonAction.BetterKeyboard)
            {
                OpenKeyboard();
                return true;
            }
            if (!input.SendAction(action))
                return false;
        }
        return true;
    }

    private void ResetToGame()
    {
        if (keyboard is not null)
            CloseKeyboard();
        desktop = false;
        waitForNeutral = true;
        modeSwitch.Reset();
        windowShortcut.Reset();
        cleanupPending = !input.Release();
        RefreshStatus();
    }

    private bool IsNeutral(GamepadReading reading) =>
        (reading.Buttons | (reading.DisplayButtons & (GamepadButtons.LS | GamepadButtons.RS))) == GamepadButtons.None &&
        reading.LeftTrigger < 0.20 && reading.RightTrigger < 0.20 &&
        DesktopInput.IsStickNeutral(reading.LeftThumbstickX, reading.LeftThumbstickY, settings.DeadZone / 100) &&
        DesktopInput.IsStickNeutral(reading.RightThumbstickX, reading.RightThumbstickY, settings.DeadZone / 100);

    private void InitializeSettings()
    {
        CursorSpeed.Value = settings.CursorSpeed;
        ScrollSpeed.Value = settings.ScrollSpeed;
        StickDeadZone.Value = settings.DeadZone;
        WindowShortcutChoice.SelectedIndex = settings.UseRightBumperToOpenWindow ? 1 : 0;
        windowShortcut = CreateWindowShortcut(settings.UseRightBumperToOpenWindow);
        LoadDesktopBindings(settings);
    }

    private void SetActions(ComboBox control, ButtonAction selected)
    {
        control.Items.Clear();
        foreach (var (action, label) in Actions)
            control.Items.Add(new ComboBoxItem { Content = T(label, EnglishActionLabel(action, label)), Tag = action });
        control.SelectedValue = selected;
    }

    private void SaveSettings(object sender, RoutedEventArgs e)
    {
        var bindings = ReadKeyboardBindings();
        if (!bindings.IsValid())
        {
            SaveStatus.Text = T("Назначьте разные кнопки для действий клавиатуры.", "Assign a different button to each keyboard action.");
            return;
        }

        var updated = new ControllerSettings
        {
            CursorSpeed = CursorSpeed.Value,
            ScrollSpeed = ScrollSpeed.Value,
            DeadZone = StickDeadZone.Value,
            SwapSticks = LeftStickAxis.SelectedIndex == 1,
            UseRightBumperToOpenWindow = WindowShortcutChoice.SelectedIndex == 1,
            EnglishInterface = LanguageChoice.SelectedIndex == 1,
            WelcomeSeen = settings.WelcomeSeen,
            StartupPromptAnswered = settings.StartupPromptAnswered,
            RussianKeyboardLayout = settings.RussianKeyboardLayout,
            Keyboard = bindings,
            A = (ButtonAction)MapA.SelectedValue,
            B = (ButtonAction)MapB.SelectedValue,
            X = (ButtonAction)MapX.SelectedValue,
            Y = (ButtonAction)MapY.SelectedValue,
            LB = (ButtonAction)MapLB.SelectedValue,
            RB = (ButtonAction)MapRB.SelectedValue,
            LS = (ButtonAction)MapLS.SelectedValue,
            RS = (ButtonAction)MapRS.SelectedValue,
            Up = (ButtonAction)MapUp.SelectedValue,
            Down = (ButtonAction)MapDown.SelectedValue,
            Left = (ButtonAction)MapLeft.SelectedValue,
            Right = (ButtonAction)MapRight.SelectedValue
        };

        try
        {
            updated.Save();
            settings = updated;
            windowShortcut = CreateWindowShortcut(updated.UseRightBumperToOpenWindow);
            windowShortcut.Reset();
            cleanupPending = !input.Release();
            waitForNeutral = true;
            modeSwitch.Reset();
            ApplyInterfaceLanguage();
            RefreshStatus();
            SaveStatus.Text = T("Настройки сохранены.", "Settings saved.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = T("Не удалось сохранить настройки.", "Could not save settings.") + $" {error.Message}";
            return;
        }

        try
        {
            if (AutoStartup.IsEnabled)
                WindowsStartup.SetEnabled(AutoStartup.IsChecked == true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException)
        {
            SaveStatus.Text = T("Управление сохранено. Windows не удалось изменить автозапуск.",
                "Bindings saved. Windows could not update startup settings.");
        }
    }

    private void RefreshStatus()
    {
        ModeStatus.Text = keyboard is not null ? T("Клавиатура", "Keyboard") : desktop ? "Desktop Mode" : "Game Mode";
        DeviceStatus.Text = cleanupPending ? T("Ожидание отпускания кнопок мыши.", "Waiting for mouse buttons to release.")
            : productId == 0 ? T("Ожидание Microsoft Xbox One или Xbox Series.", "Waiting for a Microsoft Xbox One or Xbox Series controller.")
            : $"Microsoft Xbox (045E:{productId:X4})";
    }

    protected override void OnClosed(EventArgs e)
    {
        DisposeTray();
        timer.Stop();
        keyboard?.Close();
        input.Release();
        controller?.Dispose();
        base.OnClosed(e);
    }
}
