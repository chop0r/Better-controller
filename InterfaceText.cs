using System.Windows;

namespace PadControl;

internal static class InterfaceText
{
    private static readonly (string Key, string Russian, string English)[] Labels =
    [
        ("DesktopTab", "Контроллер", "Controller"),
        ("KeyboardTab", "Режим клавиатуры", "Keyboard mode"),
        ("Help", "Подсказка", "Quick guide"),
        ("Precision", "Точный курсор", "Precision cursor"),
        ("Move", "Движение курсора", "Move cursor"),
        ("Scroll", "Прокрутка", "Scroll"),
        ("Fast", "Быстрый курсор", "Fast cursor"),
        ("ModeHint", "Смена режима · удерживать 1 с", "Switch mode · hold for 1 s"),
        ("Save", "Сохранить настройки", "Save settings"),
        ("Startup", "Запускать свёрнутым при входе в Windows", "Start minimized at Windows sign-in"),
        ("ShowWindow", "Вызов окна · 1 с", "Show window · 1 s"),
        ("KeyboardHint", "Открыть клавиатуру · View + Y", "Open keyboard · View + Y"),
        ("Reset", "Вернуть раскладку по умолчанию", "Restore default bindings"),
        ("WelcomeTitle", "Быстрый старт", "Quick start"),
        ("Welcome", "View + Menu · сменить режим (1 с)  •  View + Y · открыть клавиатуру  •  View + LB/RB · показать окно (1 с)", "View + Menu · switch mode (1 s)  •  View + Y · open keyboard  •  View + LB/RB · show window (1 s)"),
        ("Dismiss", "Понятно", "Got it"),
        ("KeyboardHelp", "Назначьте кнопки для ввода текста. ✚ и стики перемещают выделение и указатель.", "Assign buttons for typing. ✚ and the sticks move the selection and pointer."),
        ("Interface", "Язык интерфейса", "Interface language"),
        ("Support", "Поддержать автора", "Support the author"),
        ("Options", "Опции", "Options"),
        ("Preview", "Экранная клавиатура", "On-screen keyboard"),
    ];

    internal static void Apply(bool english)
    {
        foreach (var (key, russian, translation) in Labels)
            Application.Current.Resources[key] = english ? translation : russian;
    }
}
