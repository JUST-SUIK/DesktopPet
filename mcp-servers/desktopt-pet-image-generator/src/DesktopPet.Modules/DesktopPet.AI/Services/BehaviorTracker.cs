namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 用户行为跟踪器
/// </summary>
public class BehaviorTracker
{
    private readonly Dictionary<string, TimeSpan> _appUsageTimes = new();
    private int _appSwitchCount;
    private int _keyPressCount;
    private int _mouseClickCount;
    private DateTime _sessionStartTime;
    private DateTime _lastInputTime;
    private string _currentApp = string.Empty;
    private DateTime _currentAppStartTime;

    public BehaviorTracker()
    {
        _sessionStartTime = DateTime.Now;
        _lastInputTime = DateTime.Now;
        _currentAppStartTime = DateTime.Now;
    }

    public void RecordAppSwitch(string appName)
    {
        // 记录上一个应用的使用时间
        if (!string.IsNullOrEmpty(_currentApp))
        {
            var duration = DateTime.Now - _currentAppStartTime;
            if (_appUsageTimes.ContainsKey(_currentApp))
                _appUsageTimes[_currentApp] += duration;
            else
                _appUsageTimes[_currentApp] = duration;
        }

        _currentApp = appName;
        _currentAppStartTime = DateTime.Now;
        _appSwitchCount++;
    }

    public void RecordKeyPress()
    {
        _keyPressCount++;
        _lastInputTime = DateTime.Now;
    }

    public void RecordMouseClick()
    {
        _mouseClickCount++;
        _lastInputTime = DateTime.Now;
    }

    public UserBehaviorData GetBehaviorData()
    {
        var sessionDuration = DateTime.Now - _sessionStartTime;

        return new UserBehaviorData
        {
            SessionDuration = sessionDuration,
            AppSwitchCount = _appSwitchCount,
            AppSwitchRate = sessionDuration.TotalMinutes > 0
                ? _appSwitchCount / sessionDuration.TotalMinutes : 0,
            KeyPressRate = sessionDuration.TotalMinutes > 0
                ? _keyPressCount / sessionDuration.TotalMinutes : 0,
            MouseClickRate = sessionDuration.TotalMinutes > 0
                ? _mouseClickCount / sessionDuration.TotalMinutes : 0,
            TimeSinceLastInput = DateTime.Now - _lastInputTime,
            Hour = DateTime.Now.Hour,
            TopApps = _appUsageTimes
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .Select(kv => (kv.Key, kv.Value))
                .ToList()
        };
    }

    public void Reset()
    {
        _appSwitchCount = 0;
        _keyPressCount = 0;
        _mouseClickCount = 0;
        _sessionStartTime = DateTime.Now;
        _appUsageTimes.Clear();
    }
}

/// <summary>
/// 用户行为数据
/// </summary>
public class UserBehaviorData
{
    public TimeSpan SessionDuration { get; set; }
    public int AppSwitchCount { get; set; }
    public double AppSwitchRate { get; set; }
    public double KeyPressRate { get; set; }
    public double MouseClickRate { get; set; }
    public TimeSpan TimeSinceLastInput { get; set; }
    public int Hour { get; set; }
    public List<(string AppName, TimeSpan Duration)> TopApps { get; set; } = new();
}
