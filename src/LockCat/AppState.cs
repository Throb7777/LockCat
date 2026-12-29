using LockPig.Models;
using LockPig.Services;

namespace LockPig;

public sealed class AppState
{
    private AppSettings _settings;
    private readonly KeyboardHookService _keyboard;
    private readonly MonitorService _monitor;
    private readonly HotkeyService _hotkeys;
    private bool _screenOff;

    public AppState(AppSettings settings, KeyboardHookService keyboard, MonitorService monitor, HotkeyService hotkeys)
    {
        _settings = settings;
        _keyboard = keyboard;
        _monitor = monitor;
        _hotkeys = hotkeys;
    }

    public LockState CurrentState { get; private set; } = LockState.Normal;
    public bool DisableMonitorOff { get; init; }
    public bool Ready => _keyboard.IsReady && _hotkeys.Ready;
    public event Action<LockState>? StateChanged;
    public event Action? LockUnavailable;

    public void ApplySettings(AppSettings settings) => _settings = settings;

    public void Lock(bool? turnOff = null)
    {
        if (CurrentState == LockState.Locked)
        {
            return;
        }
        if (!Ready)
        {
            LockUnavailable?.Invoke();
            return;
        }

        _screenOff = !DisableMonitorOff && (turnOff ?? _settings.TurnOffMonitorOnLock);

        _keyboard.SetLocked(true);
        CurrentState = LockState.Locked;
        StateChanged?.Invoke(CurrentState);
        if (_screenOff)
        {
            _monitor.TurnOff(_settings.MonitorPowerMode);
        }
    }

    public void DisplayOnly()
    {
        if (!DisableMonitorOff && CurrentState == LockState.Normal)
        {
            _monitor.DisplayOnly();
        }
    }

    public void Unlock()
    {
        if (CurrentState == LockState.Normal)
        {
            return;
        }

        _keyboard.SetLocked(false);
        CurrentState = LockState.Normal;
        if (_screenOff)
        {
            _monitor.TurnOn();
            _screenOff = false;
        }
        StateChanged?.Invoke(CurrentState);
    }
}
