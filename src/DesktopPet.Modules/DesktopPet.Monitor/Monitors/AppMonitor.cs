using System.Runtime.InteropServices;
using System.Text;
using System.Timers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Timer = System.Timers.Timer;

namespace DesktopPet.Modules.DesktopPet.Monitor.Monitors;

/// <summary>
/// 应用监控器 - 监控前台应用
/// </summary>
public class AppMonitor : IDisposable
{
    private readonly IEventBus _eventBus;
    private readonly Timer _timer;
    private string _lastApp = string.Empty;
    private DateTime _lastAppStartTime;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public AppMonitor(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _timer = new Timer(1000); // 每秒检查一次
        _timer.Elapsed += CheckActiveApp;
    }

    public void Start()
    {
        _lastAppStartTime = DateTime.Now;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void CheckActiveApp(object? sender, ElapsedEventArgs e)
    {
        var currentApp = GetActiveWindowTitle();
        if (currentApp != _lastApp)
        {
            _lastApp = currentApp;
            _lastAppStartTime = DateTime.Now;
            _eventBus.Publish(new AppChangedEvent(currentApp, DateTime.Now));
        }
    }

    private static string GetActiveWindowTitle()
    {
        const int nChars = 256;
        var buff = new StringBuilder(nChars);
        var handle = GetForegroundWindow();

        if (GetWindowText(handle, buff, nChars) > 0)
        {
            return buff.ToString();
        }
        return string.Empty;
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
