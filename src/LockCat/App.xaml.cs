using LockPig.Localization;
using LockPig.Models;
using LockPig.Services;
using LockPig.Windows;
using Microsoft.Win32;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows;

namespace LockPig;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Global\LockCat.SingleInstance";
    private const string SingleInstancePipeName = "LockCat.SingleInstance.Pipe";
    private Mutex? _singleInstanceMutex;
    private CancellationTokenSource? _singleInstanceCts;
    private bool _ownsSingleInstance;
    private AppSettings _settings = new();
    private SettingsStore? _settingsStore;
    private StartupService? _startupService;
    private HotkeyService? _hotkeyService;
    private KeyboardHookService? _keyboardHookService;
    private MonitorService? _monitorService;
    private DdcMonitorService? _ddcMonitorService;
    private TrayService? _trayService;
    private AppState? _appState;
    private PetWindow? _petWindow;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
            if (!createdNew)
            {
                NotifyExistingInstance(e.Args);
                Shutdown(0);
                return;
            }
            _ownsSingleInstance = true;

            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;

            base.OnStartup(e);
            StartSingleInstanceServer();

            _settingsStore = new SettingsStore();
            _settings = _settingsStore.Load();
            ApplySystemTheme();
            _startupService = new StartupService();
            _ddcMonitorService = new DdcMonitorService();
            _monitorService = new MonitorService(_ddcMonitorService);
            _monitorService.CommandCompleted += () =>
                Dispatcher.BeginInvoke(() => _settingsWindow?.UpdateStatus());
            _keyboardHookService = new KeyboardHookService(() => _settings.UnlockHotkey);
            _hotkeyService = new HotkeyService();
            _hotkeyService.HotkeyPressed += OnHotkeyPressed;
            HotkeyGesture? conflict = _hotkeyService.Apply(_settings);
            _appState = new AppState(_settings, _keyboardHookService, _monitorService, _hotkeyService)
            {
                DisableMonitorOff = e.Args.Contains("--no-monitor-off", StringComparer.OrdinalIgnoreCase)
            };
            _appState.LockUnavailable += () => Warn(Strings.For(_settings.Language).NotReady);

            _petWindow = new PetWindow(_appState, _settings, ShowSettings, HidePet, ExitApplication, ConfirmPetTripleClickLock);
            _petWindow.TopmostRequested += SetPetTopmost;
            _petWindow.DressRequested += () =>
            {
                ShowSettings();
                _settingsWindow?.ShowOptions(true);
            };
            _petWindow.PositionChanged += SavePetPosition;
            if (_settings.PetVisible)
            {
                _petWindow.Show();
            }
            _keyboardHookService.KeyboardActivityDetected += OnKeyboardActivityDetected;

            _trayService = new TrayService(
                state: _appState,
                settings: _settings,
                settingsRequested: ShowSettings,
                showPetRequested: ShowPet,
                hidePetRequested: HidePet,
                exitRequested: ExitApplication);
            _trayService.UpdateState(_appState.CurrentState);
            _trayService.FindPetRequested += FindPet;

            _appState.StateChanged += state =>
            {
                _trayService.UpdateState(state);
                _settingsWindow?.UpdateStatus();
                _petWindow.SetMood(state == LockState.Locked ? PetMood.Locked : PetMood.Recovered);
            };

            if (!_appState.Ready)
            {
                LocalizedStrings strings = Strings.For(_settings.Language);
                ShowSettings();
                Warn(conflict is null ? strings.NotReady : string.Format(strings.HotkeyBusy, conflict));
            }
            else if (e.Args.Any(arg => string.Equals(arg, "--open-settings", StringComparison.OrdinalIgnoreCase)))
            {
                ShowSettings();
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "LockCatStartup.log"), ex.ToString());
            Shutdown(1);
        }
    }

    private static void NotifyExistingInstance(string[] args)
    {
        try
        {
            using NamedPipeClientStream pipe = new(".", SingleInstancePipeName, PipeDirection.Out);
            pipe.Connect(600);
            string message = args.Length == 0 ? "--open-settings" : string.Join('\n', args);
            byte[] payload = Encoding.UTF8.GetBytes(message);
            pipe.Write(payload, 0, payload.Length);
        }
        catch
        {
            // The existing instance is starting or shutting down. In either case, do not launch a duplicate.
        }
    }

    private void StartSingleInstanceServer()
    {
        _singleInstanceCts = new CancellationTokenSource();
        CancellationToken cancellation = _singleInstanceCts.Token;
        _ = Task.Run(async () =>
        {
            while (!cancellation.IsCancellationRequested)
            {
                try
                {
                    using NamedPipeServerStream pipe = new(
                        SingleInstancePipeName,
                        PipeDirection.In,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);
                    await pipe.WaitForConnectionAsync(cancellation);
                    using MemoryStream buffer = new();
                    await pipe.CopyToAsync(buffer, cancellation);
                    string message = Encoding.UTF8.GetString(buffer.ToArray());
                    _ = Dispatcher.BeginInvoke(() => HandleSecondInstanceActivation(message));
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    await Task.Delay(250);
                }
            }
        });
    }

    private void HandleSecondInstanceActivation(string message)
    {
        ShowSettings();
    }

    private void OnHotkeyPressed(HotkeyAction action)
    {
        if (_appState is null)
        {
            return;
        }

        if (_appState.CurrentState == LockState.Normal &&
            _settingsWindow?.HandleShortcut(action, _settings) == true)
        {
            return;
        }

        if (action == HotkeyAction.Lock)
        {
            _appState.Lock();
        }
        else
        {
            _petWindow?.CancelPendingLock();
            _appState.Unlock();
        }
    }

    private void OnKeyboardActivityDetected()
    {
        Dispatcher.BeginInvoke(() => _petWindow?.NotifyKeyboardActivity());
    }

    private static void Warn(string message)
    {
        System.Windows.MessageBox.Show(message, Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void ShowSettings()
    {
        if (_settingsWindow is { IsVisible: true })
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }
            _settingsWindow.Activate();
            _petWindow?.NotifySettingsOpened();
            return;
        }

        _settingsWindow = new SettingsWindow(
            _settings,
            _startupService!,
            _monitorService!,
            _appState!,
            SaveSettings,
            appearance =>
            {
                bool wasVisible = _petWindow!.IsVisible;
                _petWindow.PreviewAppearance(appearance);
                if (wasVisible != _petWindow.IsVisible)
                {
                    _trayService!.UpdatePetVisibility(_petWindow.IsVisible);
                }
            });
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
        _petWindow?.NotifySettingsOpened();
    }

    private bool ConfirmPetTripleClickLock()
    {
        if (_settings.PetTripleClickLockPromptCount >= 2)
        {
            return true;
        }

        LocalizedStrings strings = Strings.For(_settings.Language);
        PetLockPromptWindow prompt = new(strings, 2 - _settings.PetTripleClickLockPromptCount, _settings, !_appState!.DisableMonitorOff)
        {
            Owner = _petWindow
        };

        bool shouldLock = prompt.ShowDialog() == true;
        _settings.PetTripleClickLockPromptCount = Math.Min(2, _settings.PetTripleClickLockPromptCount + 1);
        SavePreferences();
        return shouldLock;
    }

    private void SavePreferences()
    {
        try
        {
            _settingsStore!.Save(_settings);
        }
        catch (Exception ex)
        {
            Warn(Strings.For(_settings.Language).SaveFailed + Environment.NewLine + ex.Message);
        }
    }

    private void SavePetPosition(double left, double top)
    {
        _settings.PetLeft = left;
        _settings.PetTop = top;
        SavePreferences();
    }

    private void SetPetTopmost(bool value)
    {
        _settings.PetAlwaysOnTop = value;
        _settingsWindow?.ApplyExternalTopmost(value);
        SavePreferences();
    }

    private void FindPet()
    {
        ShowPet();
        _petWindow!.ResetPosition();
    }

    private void ShowPet() => SetPetVisible(true);
    private void HidePet() => SetPetVisible(false);

    private void SetPetVisible(bool visible)
    {
        _settings.PetVisible = visible;
        if (visible)
        {
            _petWindow!.Show();
            _petWindow.Activate();
        }
        else
        {
            _petWindow!.Hide();
        }
        _trayService!.UpdatePetVisibility(visible);
        _settingsWindow?.ApplyExternalPetVisible(visible);
        SavePreferences();
    }

    private bool SaveSettings(AppSettings updated)
    {
        LocalizedStrings strings = Strings.For(updated.Language);
        if (_appState!.CurrentState == LockState.Locked)
        {
            Warn(strings.LockedEdit);
            return false;
        }
        updated.PetTripleClickLockPromptCount = _settings.PetTripleClickLockPromptCount;
        bool resized = updated.PetSize != _settings.PetSize && _petWindow!.IsLoaded;
        updated.PetLeft = resized ? _petWindow!.Left : _settings.PetLeft;
        updated.PetTop = resized ? _petWindow!.Top : _settings.PetTop;
        try
        {
            HotkeyGesture? conflict = _hotkeyService!.Apply(updated, () =>
            {
                _startupService!.SaveWithStartup(updated.StartWithWindows, () => _settingsStore!.Save(updated));
            });
            if (conflict is not null)
            {
                Warn(string.Format(strings.HotkeyBusy, conflict));
                return false;
            }
        }
        catch (Exception ex)
        {
            Warn(strings.SaveFailed + Environment.NewLine + ex.Message);
            return false;
        }

        _settings = updated;
        ApplySystemTheme();
        _appState.ApplySettings(updated);
        _petWindow!.ApplySettings(updated);
        if (updated.PetVisible)
        {
            _petWindow.Show();
        }
        else
        {
            _petWindow.Hide();
        }
        _trayService!.ApplySettings(updated);
        _petWindow.NotifySettingsSaved();
        return true;
    }

    private void ExitApplication() => Shutdown();

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstanceCts?.Cancel();
        _singleInstanceCts?.Dispose();
        SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        _appState?.Unlock();
        _hotkeyService?.Dispose();
        _keyboardHookService?.Dispose();
        _monitorService?.DrainAsync().GetAwaiter().GetResult();
        _ddcMonitorService?.Dispose();
        _trayService?.Dispose();
        if (_ownsSingleInstance)
        {
            _singleInstanceMutex?.ReleaseMutex();
        }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)
        {
            Dispatcher.BeginInvoke(ApplySystemTheme);
        }
    }

    private void ApplySystemTheme() => ApplyTheme(_settingsWindow?.SelectedTheme ?? _settings.Theme);

    internal static void ApplyTheme(string theme)
    {
        bool useLightTheme = true;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme");
            useLightTheme = value is not int intValue || intValue != 0;
        }
        catch
        {
            useLightTheme = true;
        }

        useLightTheme = theme switch
        {
            "light" => true,
            "dark" => false,
            _ => useLightTheme
        };
        string themeSource = useLightTheme
            ? "Themes/LockCat.Light.xaml"
            : "Themes/LockCat.Dark.xaml";

        ResourceDictionary dictionaries = Current.Resources;
        ResourceDictionary? existingTheme = dictionaries.MergedDictionaries
            .FirstOrDefault(dictionary => dictionary.Source is not null && dictionary.Source.OriginalString.Contains("LockCat."));

        if (existingTheme?.Source.OriginalString.EndsWith(themeSource, StringComparison.Ordinal) == true) return;
        ResourceDictionary newTheme = new()
        {
            Source = new Uri(themeSource, UriKind.Relative)
        };

        if (existingTheme is null)
        {
            dictionaries.MergedDictionaries.Insert(0, newTheme);
        }
        else
        {
            int index = dictionaries.MergedDictionaries.IndexOf(existingTheme);
            dictionaries.MergedDictionaries[index] = newTheme;
        }
    }
}
