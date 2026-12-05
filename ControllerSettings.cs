using System.IO;
using System.Text.Json;

namespace PadControl;

internal enum ButtonAction
{
    None, LeftClick, RightClick, Windows, SwitchWindow, TaskView, OnScreenKeyboard,
    Enter, Escape, Space, Backspace, Tab, ArrowUp, ArrowDown, ArrowLeft, ArrowRight, BetterKeyboard
}

internal sealed record ControllerSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Better-controller", "settings.json");

    public double CursorSpeed { get; init; } = 100;
    public double ScrollSpeed { get; init; } = 100;
    public double DeadZone { get; init; } = 20;
    public bool SwapSticks { get; init; }
    public bool UseRightBumperToOpenWindow { get; init; }
    public bool EnglishInterface { get; init; } =
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ru";
    public bool WelcomeSeen { get; init; }
    public bool StartupPromptAnswered { get; init; }
    public bool RussianKeyboardLayout { get; init; }
    public KeyboardBindings Keyboard { get; init; } = new();
    public ButtonAction A { get; init; } = ButtonAction.LeftClick;
    public ButtonAction B { get; init; } = ButtonAction.RightClick;
    public ButtonAction X { get; init; }
    public ButtonAction Y { get; init; }
    public ButtonAction LB { get; init; } = ButtonAction.SwitchWindow;
    public ButtonAction RB { get; init; } = ButtonAction.Windows;
    public ButtonAction LS { get; init; }
    public ButtonAction RS { get; init; }
    public ButtonAction Up { get; init; } = ButtonAction.ArrowUp;
    public ButtonAction Down { get; init; } = ButtonAction.ArrowDown;
    public ButtonAction Left { get; init; } = ButtonAction.ArrowLeft;
    public ButtonAction Right { get; init; } = ButtonAction.ArrowRight;

    internal bool IsDown(GamepadButtons buttons, ButtonAction action) =>
        (A == action && buttons.HasFlag(GamepadButtons.A)) ||
        (B == action && buttons.HasFlag(GamepadButtons.B)) ||
        (X == action && buttons.HasFlag(GamepadButtons.X)) ||
        (Y == action && buttons.HasFlag(GamepadButtons.Y)) ||
        (LB == action && buttons.HasFlag(GamepadButtons.LB)) ||
        (RB == action && buttons.HasFlag(GamepadButtons.RB)) ||
        (LS == action && buttons.HasFlag(GamepadButtons.LS)) ||
        (RS == action && buttons.HasFlag(GamepadButtons.RS)) ||
        (Up == action && buttons.HasFlag(GamepadButtons.Up)) ||
        (Down == action && buttons.HasFlag(GamepadButtons.Down)) ||
        (Left == action && buttons.HasFlag(GamepadButtons.Left)) ||
        (Right == action && buttons.HasFlag(GamepadButtons.Right));

    internal static ControllerSettings Load(out string? warning)
    {
        warning = null;
        try
        {
            var saved = JsonSerializer.Deserialize<ControllerSettings>(File.ReadAllText(SettingsPath));
            if (saved is not null &&
                saved.CursorSpeed is >= 25 and <= 250 && saved.ScrollSpeed is >= 25 and <= 250 &&
                saved.DeadZone is >= 5 and <= 50 &&
                Enum.IsDefined(saved.A) && Enum.IsDefined(saved.B) &&
                Enum.IsDefined(saved.X) && Enum.IsDefined(saved.Y) &&
                Enum.IsDefined(saved.LB) && Enum.IsDefined(saved.RB) &&
                Enum.IsDefined(saved.LS) && Enum.IsDefined(saved.RS) &&
                Enum.IsDefined(saved.Up) && Enum.IsDefined(saved.Down) &&
                Enum.IsDefined(saved.Left) && Enum.IsDefined(saved.Right))
                return saved.Keyboard is not null && saved.Keyboard.IsValid()
                    ? saved with { Keyboard = saved.Keyboard.WithCurrentDefaults() }
                    : saved with { Keyboard = new() };
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            warning = "Не удалось прочитать сохранённые настройки. Загружены значения по умолчанию.";
            return new();
        }

        warning = "В файле настроек недопустимые значения. Загружены значения по умолчанию.";
        return new();
    }

    internal void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        string temporary = SettingsPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, SettingsPath, overwrite: true);
    }
}
