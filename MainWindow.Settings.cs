using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace PadControl;

public partial class MainWindow
{
    private readonly Dictionary<GamepadButtons, ComboBox> keyboardOptions = [];
    private bool updatingKeyboardOptions;
    private bool updatingStickLayout;
    private readonly DispatcherTimer windowPriority = new() { Interval = TimeSpan.FromSeconds(5) };
    private static readonly (string Russian, string English)[] KeyboardOptions =
    [
        ("Ввести выбранную клавишу", "Type selected key"),
        ("Закрыть клавиатуру", "Close keyboard"),
        ("Стереть символ", "Backspace"),
        ("Пробел", "Space"),
        ("Сменить раскладку", "Switch layout"),
        ("Вторая кнопка смены раскладки", "Second layout shortcut"),
        ("Shift / Caps Lock", "Shift / Caps Lock")
    ];

    private string T(string russian, string english) => settings.EnglishInterface ? english : russian;
    private static string ButtonName(GamepadButtons button) => button switch
    {
        GamepadButtons.LS => "L3",
        GamepadButtons.RS => "R3",
        _ => button.ToString()
    };

    private void InitializeSettingsPages()
    {
        BuildKeyboardDiagram();
        ModeChordVisual.Content = XboxButtonBadge.Chord(GamepadButtons.View, GamepadButtons.Menu);
        KeyboardChordVisual.Content = XboxButtonBadge.Chord(GamepadButtons.View, GamepadButtons.Y);
        ((ComboBoxItem)WindowShortcutChoice.Items[0]).Content = XboxButtonBadge.Chord(GamepadButtons.View, GamepadButtons.LB);
        ((ComboBoxItem)WindowShortcutChoice.Items[1]).Content = XboxButtonBadge.Chord(GamepadButtons.View, GamepadButtons.RB);
        LanguageChoice.SelectedIndex = settings.EnglishInterface ? 1 : 0;
        SetStickLayout(settings.SwapSticks);
        LeftStickAxis.SelectionChanged += (_, _) =>
        {
            if (LeftStickAxis.SelectedIndex >= 0)
                SetStickLayout(LeftStickAxis.SelectedIndex == 1);
        };
        RightStickAxis.SelectionChanged += (_, _) =>
        {
            if (RightStickAxis.SelectedIndex >= 0)
                SetStickLayout(RightStickAxis.SelectedIndex == 0);
        };
        ApplyInterfaceLanguage();
        LanguageChoice.SelectionChanged += ChangeInterfaceLanguage;
        CursorSpeed.ValueChanged += (_, _) => UpdateSliderCaptions();
        ScrollSpeed.ValueChanged += (_, _) => UpdateSliderCaptions();
        StickDeadZone.ValueChanged += (_, _) => UpdateSliderCaptions();
        windowPriority.Tick += (_, _) =>
        {
            windowPriority.Stop();
            Topmost = false;
        };
        Activated += (_, _) =>
        {
            if (windowPriority.IsEnabled)
            {
                windowPriority.Stop();
                Topmost = false;
            }
        };
        Closed += (_, _) => windowPriority.Stop();
        if (!settings.WelcomeSeen)
            WelcomePanel.Visibility = Visibility.Visible;
    }

    private void ApplyInterfaceLanguage(bool preserveDraft = false)
    {
        InterfaceText.Apply(settings.EnglishInterface);
        if (preserveDraft)
        {
            foreach (var choice in new[] { MapA, MapB, MapX, MapY, MapLB, MapRB, MapLS, MapRS, MapUp, MapDown, MapLeft, MapRight })
            {
                var selected = choice.SelectedValue;
                foreach (ComboBoxItem item in choice.Items)
                {
                    var (action, label) = Actions.First(entry => entry.Action == (ButtonAction)item.Tag);
                    item.Content = T(label, EnglishActionLabel(action, label));
                }
                choice.SelectedIndex = -1;
                choice.SelectedValue = selected;
            }
        }
        else
        {
            LoadDesktopBindings(settings);
        }
        GamepadButtons[] values = KeyboardValues(preserveDraft ? ReadKeyboardBindings() : settings.Keyboard);
        updatingKeyboardOptions = true;
        foreach (var (button, choice) in keyboardOptions)
        {
            choice.Items.Clear();
            choice.Items.Add(new ComboBoxItem { Content = T("Без действия", "No action"), Tag = 0 });
            for (int index = 0; index < KeyboardOptions.Length; index++)
            {
                var (russian, english) = KeyboardOptions[index];
                string label = T(russian, english);
                choice.Items.Add(new ComboBoxItem { Content = label, ToolTip = label, Tag = index + 1 });
            }
            choice.SelectedIndex = Array.IndexOf(values, button) + 1;
        }
        updatingKeyboardOptions = false;
        UpdateKeyboardPreview();
        UpdateWelcomeShortcuts();
        UpdateSliderCaptions();
        UpdatePageButtons();
    }

    private void ChangeInterfaceLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageChoice.SelectedIndex < 0 || settings.EnglishInterface == (LanguageChoice.SelectedIndex == 1))
            return;

        settings = settings with { EnglishInterface = LanguageChoice.SelectedIndex == 1 };
        ApplyInterfaceLanguage(preserveDraft: true);
        RefreshStatus();
        SaveStatus.Text = "";
        try
        {
            settings.Save();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = T("Язык изменён. Не удалось сохранить его для следующего запуска.",
                "Language changed. Could not save it for the next launch.");
        }
    }

    private void UpdateSliderCaptions()
    {
        CursorCaption.Text = T("Скорость курсора", "Cursor speed") + $" · {CursorSpeed.Value:0}%";
        ScrollCaption.Text = T("Скорость прокрутки", "Scroll speed") + $" · {ScrollSpeed.Value:0}%";
        DeadZoneCaption.Text = T("Мёртвая зона", "Dead zone") + $" · {StickDeadZone.Value:0}%";
    }

    private void SetStickLayout(bool swapped)
    {
        if (updatingStickLayout)
            return;
        updatingStickLayout = true;
        LeftStickAxis.SelectedIndex = swapped ? 1 : 0;
        RightStickAxis.SelectedIndex = swapped ? 0 : 1;
        updatingStickLayout = false;
    }

    private void LoadDesktopBindings(ControllerSettings bindings)
    {
        SetActions(MapA, bindings.A);
        SetActions(MapB, bindings.B);
        SetActions(MapX, bindings.X);
        SetActions(MapY, bindings.Y);
        SetActions(MapLB, bindings.LB);
        SetActions(MapRB, bindings.RB);
        SetActions(MapLS, bindings.LS);
        SetActions(MapRS, bindings.RS);
        SetActions(MapUp, bindings.Up);
        SetActions(MapDown, bindings.Down);
        SetActions(MapLeft, bindings.Left);
        SetActions(MapRight, bindings.Right);
    }

    private static GamepadButtons[] KeyboardValues(KeyboardBindings bindings) =>
        [bindings.Select, bindings.Close, bindings.Erase, bindings.Space, bindings.Language, bindings.SecondLanguage, bindings.Shift];

    private KeyboardBindings ReadKeyboardBindings() => new()
    {
        LayoutVersion = 1,
        Select = ReadButton(0), Close = ReadButton(1), Erase = ReadButton(2),
        Space = ReadButton(3), Language = ReadButton(4), SecondLanguage = ReadButton(5), Shift = ReadButton(6)
    };

    private GamepadButtons ReadButton(int index) =>
        keyboardOptions.FirstOrDefault(entry => entry.Value.SelectedIndex == index + 1).Key;

    private void ChangeKeyboardAssignment(ComboBox changed, SelectionChangedEventArgs e)
    {
        if (updatingKeyboardOptions || changed.SelectedIndex < 0)
            return;
        if (changed.SelectedIndex > 0)
        {
            foreach (var choice in keyboardOptions.Values)
            {
                if (choice == changed || choice.SelectedIndex != changed.SelectedIndex)
                    continue;
                updatingKeyboardOptions = true;
                choice.SelectedIndex = e.RemovedItems.Count > 0 &&
                    e.RemovedItems[0] is ComboBoxItem { Tag: int previous } ? previous : 0;
                updatingKeyboardOptions = false;
                break;
            }
        }
        UpdateKeyboardPreview();
    }

    private void RestoreBindings(object sender, RoutedEventArgs e)
    {
        if (KeyboardPage.IsVisible)
        {
            var values = KeyboardValues(new());
            updatingKeyboardOptions = true;
            foreach (var (button, choice) in keyboardOptions)
                choice.SelectedIndex = Array.IndexOf(values, button) + 1;
            updatingKeyboardOptions = false;
            UpdateKeyboardPreview();
        }
        else
        {
            LoadDesktopBindings(new());
            SetStickLayout(false);
        }
        SaveStatus.Text = T("Назначения сброшены. Нажмите «Сохранить настройки».",
            "Default bindings selected. Click Save settings to apply.");
    }

    private void ShowDesktopPage(object sender, RoutedEventArgs e) => SetPage(false);
    private void ShowKeyboardPage(object sender, RoutedEventArgs e) => SetPage(true);

    private void SetPage(bool keyboardPage)
    {
        DesktopPage.Visibility = keyboardPage ? Visibility.Collapsed : Visibility.Visible;
        KeyboardPage.Visibility = keyboardPage ? Visibility.Visible : Visibility.Collapsed;
        UpdatePageButtons();
    }

    private void UpdatePageButtons()
    {
        DesktopPageButton.Background = DesktopPage.Visibility == Visibility.Visible ? ActiveTab : InactiveTab;
        KeyboardPageButton.Background = KeyboardPage.Visibility == Visibility.Visible ? ActiveTab : InactiveTab;
    }

    private static readonly Brush ActiveTab = new SolidColorBrush(Color.FromRgb(46, 65, 98));
    private static readonly Brush InactiveTab = new SolidColorBrush(Color.FromRgb(26, 35, 50));

    private void ToggleOptions(object sender, RoutedEventArgs e) =>
        SetOptionsOpen(OptionsOverlay.Visibility != Visibility.Visible);

    private void ShowGuide(object sender, RoutedEventArgs e)
    {
        SetOptionsOpen(false);
        WelcomePanel.Visibility = Visibility.Visible;
    }

    private void UpdateWelcomeShortcuts()
    {
        WelcomeShortcuts.Children.Clear();
        AddWelcomeShortcut(GamepadButtons.Menu, T("Смена режима · 1 с", "Switch mode · 1 s"));
        AddWelcomeShortcut(GamepadButtons.Y, T("Открыть клавиатуру", "Open keyboard"));
        AddWelcomeShortcut(settings.UseRightBumperToOpenWindow ? GamepadButtons.RB : GamepadButtons.LB,
            T("Показать окно · 1 с", "Show window · 1 s"));
    }

    private void AddWelcomeShortcut(GamepadButtons second, string text)
    {
        var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 14, 2) };
        item.Children.Add(XboxButtonBadge.Chord(GamepadButtons.View, second));
        item.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0) });
        WelcomeShortcuts.Children.Add(item);
    }

    private void OpenSupport(object sender, RoutedEventArgs e)
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo("https://www.donationalerts.com/r/chopor")
                { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            SaveStatus.Text = T("Не удалось открыть ссылку поддержки.", "Could not open the support link.");
        }
    }

    private void EnableStartupFromPrompt(object sender, RoutedEventArgs e) => AnswerStartupPrompt(true);
    private void SkipStartupFromPrompt(object sender, RoutedEventArgs e) => AnswerStartupPrompt(false);

    private void AnswerStartupPrompt(bool enable)
    {
        try
        {
            if (enable)
                WindowsStartup.SetEnabled(true);
            AutoStartup.IsChecked = enable;
            var updated = settings with { StartupPromptAnswered = true };
            updated.Save();
            settings = updated;
            StartupPrompt.Visibility = Visibility.Collapsed;
            SaveStatus.Text = enable ? T("Автозапуск включён.", "Startup enabled.") : "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            System.Security.SecurityException or InvalidOperationException)
        {
            SaveStatus.Text = T("Не удалось сохранить выбор автозапуска.", "Could not save your startup choice.");
        }
    }

    private void RememberKeyboardLayout(bool russian)
    {
        settings = settings with { RussianKeyboardLayout = russian };
        try
        {
            settings.Save();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = T("Не удалось сохранить раскладку для следующего запуска.",
                "Could not save the keyboard layout for the next launch.");
        }
    }

    private void DismissGuide(object sender, RoutedEventArgs e)
    {
        WelcomePanel.Visibility = Visibility.Collapsed;
        if (settings.WelcomeSeen)
            return;
        var updated = settings with { WelcomeSeen = true };
        try
        {
            updated.Save();
            settings = updated;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = T("Не удалось сохранить состояние подсказки.", "Could not save the guide preference.");
        }
    }

    private void ShowControllerWindow()
    {
        if (keyboard is not null)
            CloseKeyboard();

        cleanupPending = !input.Release();
        waitForNeutral = true;
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        if (!IsVisible)
            Show();

        Topmost = true;
        windowPriority.Stop();
        windowPriority.Start();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (Activate())
            {
                windowPriority.Stop();
                Topmost = false;
            }
        }));
    }

    private static string EnglishActionLabel(ButtonAction action, string original) => action switch
    {
        ButtonAction.None => "No action",
        ButtonAction.LeftClick => "Left mouse button",
        ButtonAction.RightClick => "Right mouse button",
        ButtonAction.Windows => "Win · Start",
        ButtonAction.SwitchWindow => "Alt + Tab · Switch window",
        ButtonAction.TaskView => "Win + Tab · Task view",
        ButtonAction.OnScreenKeyboard => "Windows on-screen keyboard",
        ButtonAction.BetterKeyboard => "Better-controller keyboard",
        ButtonAction.Space => "Space",
        _ => original
    };
}
