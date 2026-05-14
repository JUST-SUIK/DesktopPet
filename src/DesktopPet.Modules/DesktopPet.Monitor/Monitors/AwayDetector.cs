using System.Runtime.InteropServices;
using System.Timers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Timer = System.Timers.Timer;

namespace DesktopPet.Modules.DesktopPet.Monitor.Monitors;

/// <summary>
/// 离开检测器
/// </summary>
public class AwayDetector : IDisposable
{
    private readonly IEventBus _eventBus;
    private readonly Timer _timer;
    private DateTime _lastActivityTime;
    private bool _isAway;

    public TimeSpan AwayThreshold { get; set; } = TimeSpan.FromMinutes(5);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    public AwayDetector(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _timer = new Timer(1000); // 每秒检查一次
        _timer.Elapsed += CheckActivity;
        _lastActivityTime = DateTime.Now;
    }

    public void Start()
    {
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void CheckActivity(object? sender, ElapsedEventArgs e)
    {
        var lastInput = GetLastInputTime();
        var idleTime = DateTime.Now - lastInput;

        if (idleTime > AwayThreshold && !_isAway)
        {
            _isAway = true;
            _lastActivityTime = lastInput;
            _eventBus.Publish(new UserLeftEvent(lastInput));
        }
        else if (idleTime < AwayThreshold && _isAway)
        {
            _isAway = false;
            var awayDuration = DateTime.Now - _lastActivityTime;
            _eventBus.Publish(new UserReturnedEvent(awayDuration));
        }
    }

    private static DateTime GetLastInputTime()
    {
        var lastInputInfo = new LASTINPUTINFO();
        lastInputInfo.cbSize = (uint)Marshal.SizeOf(lastInputInfo);

        if (GetLastInputInfo(ref lastInputInfo))
        {
            var lastInput = lastInputInfo.dwTime;
            var now = Environment.TickCount;
            var idleTime = now - (int)lastInput;
            return DateTime.Now - TimeSpan.FromMilliseconds(idleTime);
        }

        return DateTime.Now;
    }

    public bool IsAway => _isAway;

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
