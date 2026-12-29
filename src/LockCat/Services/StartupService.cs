using Microsoft.Win32;
using System.Diagnostics;

namespace LockPig.Services;

public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LockCat";
    private const string LegacyValueName = "LockPig";

    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is string;
    }

    public void SaveWithStartup(bool enabled, Action save)
    {
        if (enabled == IsEnabled())
        {
            save();
            return;
        }

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        var previous = new[] { ValueName, LegacyValueName }.Select(name =>
        {
            object? value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            return (name, value, kind: value is null ? RegistryValueKind.None : key.GetValueKind(name));
        }).ToArray();
        try
        {
            SetEnabled(key, enabled);
            save();
        }
        catch
        {
            foreach (var (name, value, kind) in previous)
            {
                if (value is null)
                {
                    key.DeleteValue(name, throwOnMissingValue: false);
                }
                else
                {
                    key.SetValue(name, value, kind);
                }
            }
            throw;
        }
    }

    private static void SetEnabled(RegistryKey key, bool enabled)
    {
        if (!enabled)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
            return;
        }

        string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? Environment.ProcessPath ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(exePath))
        {
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
            key.SetValue(ValueName, $"\"{exePath}\"");
        }
    }
}
