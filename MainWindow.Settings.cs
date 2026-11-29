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
    private readonly List<(TextBlock Label, ComboBox Choice)> keyboardOptions = [];
    private bool updatingKeyboardOptions;
    private readonly DispatcherTimer windowPriority = new() { Interval = TimeSpan.FromSeconds(5) };
    private static readonly (string Russian, string English, bool Optional)[] KeyboardOptions =
    [
        ("Ввести выбранную клавишу", "Type selected key", false),
        ("Закрыть клавиатуру", "Close keyboard", false),
        ("Стереть символ", "Backspace", false),
        ("Пробел", "Space", false),
        ("Сменить раскладку", "Switch layout", false),
        ("Вторая кнопка смены раскладки", "Second layout shortcut", true),
        ("Shift / Caps Lock", "Shift / Caps Lock", true)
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
        for (int index = 0; index < KeyboardOptions.Length; index++)
        {
            var label = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var choice = new ComboBox { Width = 106 };
            var line = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
            DockPanel.SetDock(choice, Dock.Right);
            line.Children.Add(choice);
            line.Children.Add(label);
            KeyboardBindingList.Children.Add(line);
            keyboardOptions.Add((label, choice));
            choice.SelectionChanged += (_, _) =>
            {
                if (!updatingKeyboardOptions)
                    UpdateKeyboardPreview();
            };
        }

        LanguageChoice.SelectedIndex = settings.EnglishInterface ? 1 : 0;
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
        for (int index = 0; index < keyboardOptions.Count; index++)
        {
            var (label, choice) = keyboardOptions[index];
            var (russian, english, optional) = KeyboardOptions[index];
            label.Text = T(russian, english);
            System.Windows.Automation.AutomationProperties.SetName(choice, label.Text);
            choice.Items.Clear();
            if (optional)
                choice.Items.Add(new ComboBoxItem { Content = T("Без кнопки", "Unassigned"), Tag = GamepadButtons.None });
            foreach (var button in KeyboardBindings.Choices)
                choice.Items.Add(new ComboBoxItem { Content = ButtonName(button), Tag = button });
            choice.SelectedValue = values[index];
        }
        updatingKeyboardOptions = false;
        UpdateKeyboardPreview();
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
        keyboardOptions[index].Choice.SelectedValue is GamepadButtons button ? button : GamepadButtons.None;

    private void RestoreBindings(object sender, RoutedEventArgs e)
    {
        if (KeyboardPage.IsVisible)
        {
            var values = KeyboardValues(new());
            for (int index = 0; index < keyboardOptions.Count; index++)
                keyboardOptions[index].Choice.SelectedValue = values[index];
        }
        else
        {
            LoadDesktopBindings(new());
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

    private void ToggleOptions(object sender, RoutedEventArgs e)
    {
        bool open = OptionsPanel.Visibility != Visibility.Visible;
        OptionsPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        OptionsButton.Background = open ? ActiveTab : InactiveTab;
    }

    private void ShowGuide(object sender, RoutedEventArgs e)
    {
        OptionsPanel.Visibility = Visibility.Collapsed;
        OptionsButton.Background = InactiveTab;
        WelcomePanel.Visibility = Visibility.Visible;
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
