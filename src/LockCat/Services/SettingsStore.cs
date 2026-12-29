using LockPig.Models;
using System.IO;
using System.Text.Json;

namespace LockPig.Services;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _settingsPath;
    private bool _invalidJson;

    public SettingsStore()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _settingsPath = CreateSettingsPath(appData);
    }

    internal SettingsStore(string path) => _settingsPath = path;

    public AppSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new AppSettings();
        }

        try
        {
            string json = File.ReadAllText(_settingsPath);
            AppSettings settings = JsonSerializer.Deserialize<AppSettings>(json) ?? throw new JsonException();
            _invalidJson = false;
            if (settings.LockHotkey?.IsValid() != true || settings.UnlockHotkey?.IsValid() != true
                || settings.LockHotkey == settings.UnlockHotkey)
            {
                settings.LockHotkey = HotkeyGesture.DefaultLock;
                settings.UnlockHotkey = HotkeyGesture.DefaultUnlock;
            }
            settings.PetOpacity = Math.Clamp(settings.PetOpacity, 0.2, 1);
            settings.PetSize = settings.PetSize is 75 or 125 ? settings.PetSize : 100;
            settings.PetSkin = settings.PetSkin is "black" or "tuxedo" ? settings.PetSkin : "orange";
            settings.PetTripleClickLockPromptCount = Math.Clamp(settings.PetTripleClickLockPromptCount, 0, 2);
            return settings;
        }
        catch (JsonException)
        {
            _invalidJson = true;
            return new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        string temporary = _settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
            if (_invalidJson && File.Exists(_settingsPath))
            {
                File.Replace(temporary, _settingsPath, _settingsPath + ".invalid-" + Guid.NewGuid().ToString("N"));
            }
            else
            {
                File.Move(temporary, _settingsPath, overwrite: true);
            }
            _invalidJson = false;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static string CreateSettingsPath(string appData)
    {
        string? settingsPath = TryCreateSettingsPath(appData, migrateFrom: appData);
        if (settingsPath is not null)
        {
            return settingsPath;
        }

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        settingsPath = TryCreateSettingsPath(localAppData, migrateFrom: appData);
        if (settingsPath is not null)
        {
            return settingsPath;
        }

        string tempDirectory = Path.Combine(Path.GetTempPath(), "LockCat");
        Directory.CreateDirectory(tempDirectory);
        return Path.Combine(tempDirectory, "settings.json");
    }

    private static string? TryCreateSettingsPath(string baseDirectory, string migrateFrom)
    {
        try
        {
            string directory = Path.Combine(baseDirectory, "LockCat");
            Directory.CreateDirectory(directory);
            string settingsPath = Path.Combine(directory, "settings.json");
            MigrateLegacySettings(migrateFrom, settingsPath);
            return settingsPath;
        }
        catch
        {
            return null;
        }
    }

    private static void MigrateLegacySettings(string appData, string settingsPath)
    {
        if (File.Exists(settingsPath))
        {
            return;
        }

        string legacyPath = Path.Combine(appData, "LockPig", "settings.json");
        if (File.Exists(legacyPath))
        {
            File.Copy(legacyPath, settingsPath, overwrite: false);
        }
    }
}
