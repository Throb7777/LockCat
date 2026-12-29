using LockPig.Models;
using System.Runtime.InteropServices;

namespace LockPig.Services;

public sealed class MonitorService
{
    private const int HWND_BROADCAST = 0xFFFF;
    private const int WM_SYSCOMMAND = 0x0112;
    private const int SC_MONITORPOWER = 0xF170;
    private const int MONITOR_OFF = 2;
    private const int MONITOR_ON = -1;

    private readonly DdcMonitorService _hardware;
    private readonly Func<int, bool> _sendPower;

    public MonitorService(DdcMonitorService hardware) : this(hardware, SendPower) { }

    internal MonitorService(DdcMonitorService hardware, Func<int, bool> sendPower)
    {
        _hardware = hardware;
        _sendPower = sendPower;
    }

    private Task _pending = Task.CompletedTask;
    private int _generation;
    private bool _offRequested;
    public event Action? CommandCompleted;
    private string _lastResult = "—";
    public string LastResult
    {
        get => _lastResult;
        private set
        {
            _lastResult = value;
            CommandCompleted?.Invoke();
        }
    }

    // All callers enqueue on the dispatcher. DDC handles are only used by the
    // serialized worker. Always drain a wake before switching to the next lock.
    public void TurnOff(MonitorPowerMode mode)
    {
        int generation = Interlocked.Increment(ref _generation);
        bool Current() => generation == Volatile.Read(ref _generation);
        _pending = _pending.ContinueWith(_ =>
        {
            if (!Current() || _offRequested)
            {
                return;
            }
            _offRequested = true;
            try
            {
                if (mode == MonitorPowerMode.HardwareDdc && _hardware.TryTurnOffHardware(Current))
                {
                    LastResult = "DDC/CI ✓";
                    return;
                }
                if (Current())
                {
                    LastResult = _sendPower(MONITOR_OFF) ? "Windows ✓" : "Windows ×";
                }
            }
            catch (Exception ex)
            {
                LastResult = ex.Message;
            }
        }, TaskScheduler.Default);
    }

    public void DisplayOnly()
    {
        int generation = Interlocked.Increment(ref _generation);
        _pending = _pending.ContinueWith(_ =>
        {
            if (generation == Volatile.Read(ref _generation))
            {
                LastResult = _sendPower(MONITOR_OFF) ? "Windows ✓" : "Windows ×";
            }
        }, TaskScheduler.Default);
    }

    public void TurnOn()
    {
        Interlocked.Increment(ref _generation);
        _pending = _pending.ContinueWith(_ =>
        {
            if (!_offRequested)
            {
                return;
            }
            _offRequested = false;
            try
            {
                LastResult = _hardware.TurnOnAndRelease() ? "ON ✓" : "DDC/CI ON ×";
            }
            catch (Exception ex)
            {
                LastResult = ex.Message;
            }
            finally
            {
                if (!_sendPower(MONITOR_ON))
                {
                    LastResult = "Windows ON ×";
                }
            }
        }, TaskScheduler.Default);
    }

    public Task<IReadOnlyList<MonitorCapability>> DetectAsync()
    {
        var result = _pending.ContinueWith(_ => _hardware.Detect(), TaskScheduler.Default);
        _pending = result;
        return result;
    }

    public Task DrainAsync() => _pending;

    private static bool SendPower(int state) =>
        SendNotifyMessage((IntPtr)HWND_BROADCAST, WM_SYSCOMMAND, (IntPtr)SC_MONITORPOWER, (IntPtr)state);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SendNotifyMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
