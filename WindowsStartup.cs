using Microsoft.Win32;

namespace PadControl;

internal static class WindowsStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Entry = "Better-controller";
    internal const string Argument = "--minimized";

    internal static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(Entry) is string;
    }

    internal static void SetEnabled(bool enabled)
    {
        if (!enabled && !IsEnabled())
            return;

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            string executable = Environment.ProcessPath
                ?? throw new InvalidOperationException("Не удалось определить путь приложения.");
            key.SetValue(Entry, $"\"{executable}\" {Argument}", RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(Entry, throwOnMissingValue: false);
        }
    }
}
