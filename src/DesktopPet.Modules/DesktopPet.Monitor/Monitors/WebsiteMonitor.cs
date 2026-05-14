using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Timers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Timer = System.Timers.Timer;

namespace DesktopPet.Modules.DesktopPet.Monitor.Monitors;

/// <summary>
/// 网站监控器 - 监控浏览器访问的网站
/// </summary>
public class WebsiteMonitor : IDisposable
{
    private readonly IEventBus _eventBus;
    private readonly Timer _timer;
    private string _lastUrl = string.Empty;
    private DateTime _lastUrlStartTime;

    // 浏览器进程名
    private readonly HashSet<string> _browserProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "firefox", "msedge", "opera", "brave", "vivaldi"
    };

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public WebsiteMonitor(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _timer = new Timer(2000); // 每2秒检查一次
        _timer.Elapsed += CheckActiveBrowser;
    }

    public void Start()
    {
        _lastUrlStartTime = DateTime.Now;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void CheckActiveBrowser(object? sender, ElapsedEventArgs e)
    {
        var handle = GetForegroundWindow();
        GetWindowThreadProcessId(handle, out uint processId);

        try
        {
            var process = Process.GetProcessById((int)processId);
            if (_browserProcessNames.Contains(process.ProcessName))
            {
                var url = GetBrowserUrl(handle, process);
                if (!string.IsNullOrEmpty(url) && url != _lastUrl)
                {
                    _lastUrl = url;
                    _lastUrlStartTime = DateTime.Now;
                    // 可以通过事件总线发布网站访问事件
                }
            }
        }
        catch
        {
            // 进程可能已退出
        }
    }

    private static string GetBrowserUrl(IntPtr handle, Process process)
    {
        // 对于Chrome/Edge，尝试获取标题中的URL
        const int nChars = 256;
        var buff = new StringBuilder(nChars);
        if (GetWindowText(handle, buff, nChars) > 0)
        {
            var title = buff.ToString();
            // 从标题中提取域名（简化处理）
            if (title.Contains(" - "))
            {
                var parts = title.Split(" - ");
                return parts[^1]; // 最后一部分通常是浏览器名
            }
        }
        return string.Empty;
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
