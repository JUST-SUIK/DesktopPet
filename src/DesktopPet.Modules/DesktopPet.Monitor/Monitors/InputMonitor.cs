using System.Diagnostics;
using System.Runtime.InteropServices;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Monitor.Monitors;

/// <summary>
/// 键鼠监控器
/// </summary>
public class InputMonitor : IInputMonitor, IDisposable
{
    private readonly IEventBus _eventBus;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private IntPtr _mouseHookId = IntPtr.Zero;
    private readonly LowLevelKeyboardProc _keyboardProc;
    private readonly LowLevelMouseProc _mouseProc;

    // 统计数据
    private int _keyPressCount;
    private int _mouseClickCount;
    private DateTime _lastStatsTime = DateTime.Now;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, Delegate lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    public InputMonitor(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
    }

    public int KeyPressCount => _keyPressCount;
    public int MouseClickCount => _mouseClickCount;

    public void Start()
    {
        _keyboardHookId = SetKeyboardHook(_keyboardProc);
        _mouseHookId = SetMouseHook(_mouseProc);
    }

    public void Stop()
    {
        UnhookWindowsHookEx(_keyboardHookId);
        UnhookWindowsHookEx(_mouseHookId);
    }

    private IntPtr SetKeyboardHook(LowLevelKeyboardProc proc)
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule!.ModuleName!), 0);
    }

    private IntPtr SetMouseHook(LowLevelMouseProc proc)
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule!.ModuleName!), 0);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            _keyPressCount++;
            var keyCode = Marshal.ReadInt32(lParam);
            // Fire-and-forget: 不阻塞 hook 回调，让 hook 尽快返回
            _ = Task.Run(() => _eventBus.Publish(new KeyEvent(keyCode, DateTime.Now)));
        }
        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            if (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_RBUTTONDOWN)
            {
                _mouseClickCount++;
                _ = Task.Run(() => _eventBus.Publish(new MouseEvent(0, 0, true, DateTime.Now)));
            }
        }
        return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
    }

    public double GetKeyPressRate()
    {
        var elapsed = (DateTime.Now - _lastStatsTime).TotalSeconds;
        if (elapsed < 1) return 0;
        return _keyPressCount / elapsed;
    }

    public double GetMouseClickRate()
    {
        var elapsed = (DateTime.Now - _lastStatsTime).TotalSeconds;
        if (elapsed < 1) return 0;
        return _mouseClickCount / elapsed;
    }

    public void ResetStats()
    {
        _keyPressCount = 0;
        _mouseClickCount = 0;
        _lastStatsTime = DateTime.Now;
    }

    public void Dispose()
    {
        Stop();
    }
}
