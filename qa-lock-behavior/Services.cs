using LockPig.Models;

namespace LockPig.Services;

public sealed class DdcMonitorService : IDisposable
{
    public int Off;
    public bool Supported;
    public System.Threading.ManualResetEventSlim Started=new();
    public bool TryTurnOffHardware(Func<bool> valid)
    {
        if (!Supported) return false;
        Started.Set();
        System.Threading.Thread.Sleep(220);
        if (!valid()) return false;
        Off++;
        return true;
    }
    public bool TurnOnAndRelease() { Off=0; return true; }
    public IReadOnlyList<MonitorCapability> Detect() =>
    [
        new("Primary", null, true, true, 1, null),
        new("Secondary", null, false, false, 0, null)
    ];
    public void Dispose(){}
}

public sealed class KeyboardHookService(Func<HotkeyGesture> gesture) : IDisposable
{
    public bool Available=true;
    public bool IsReady => Available;
    public bool Locked;
    public void SetLocked(bool locked) => Locked=locked;
    public event Action? KeyboardActivityDetected { add {} remove {} }
    public void Dispose() { _=gesture; }
}
