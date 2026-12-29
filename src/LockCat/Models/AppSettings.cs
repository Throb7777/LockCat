namespace LockPig.Models;

public sealed record AppSettings
{
    public HotkeyGesture LockHotkey { get; set; } = HotkeyGesture.DefaultLock;
    public HotkeyGesture UnlockHotkey { get; set; } = HotkeyGesture.DefaultUnlock;
    public bool TurnOffMonitorOnLock { get; set; } = true;
    public MonitorPowerMode MonitorPowerMode { get; set; } = MonitorPowerMode.HardwareDdc;
    public bool PetVisible { get; set; } = true;
    public bool PetAlwaysOnTop { get; set; } = true;
    public double PetOpacity { get; set; } = 1.0;
    public string Theme { get; set; } = "system";
    public int PetSize { get; set; } = 100;
    public double? PetLeft { get; set; }
    public double? PetTop { get; set; }
    public bool QuietMode { get; set; }
    public string PetSkin { get; set; } = "orange";
    public bool StartWithWindows { get; set; }
    public string Language { get; set; } = "zh-CN";
    public int PetTripleClickLockPromptCount { get; set; }
}
