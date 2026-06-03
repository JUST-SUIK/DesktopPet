using System.Runtime.InteropServices;
using System.Timers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Timer = System.Timers.Timer;

namespace DesktopPet.Modules.DesktopPet.Monitor.Monitors;

/// <summary>
/// 离开检测器
/// </summary>
public class AwayDetector : IAwayDetector, IDisposable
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
        // 重置 WasRecentlyAway（回来后超过 5 分钟）
        if (WasRecentlyAway && (DateTime.Now - _lastReturnTime).TotalMinutes > 5)
        {
            WasRecentlyAway = false;
        }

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
            _lastReturnTime = DateTime.Now;
            WasRecentlyAway = true;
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

    /// <summary>
    /// 用户最近是否离开过（回来后 5 分钟内为 true）
    /// </summary>
    public bool WasRecentlyAway { get; private set; }

    private DateTime _lastReturnTime = DateTime.MinValue;

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
