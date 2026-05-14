using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 提醒服务实现
/// </summary>
public class ReminderService : IReminderService
{
    private readonly IEventBus _eventBus;
    private readonly DispatcherTimer _checkTimer;
    private ReminderConfig _config;

    // 状态跟踪
    private DateTime _lastEntertainmentStart;
    private DateTime _lastWorkStart;
    private DateTime _lastBreakReminder = DateTime.MinValue;
    private DateTime _lastEntertainmentReminder = DateTime.MinValue;
    private bool _isEntertainment;
    private bool _isWorking;

    public event EventHandler<ReminderEventArgs>? ReminderTriggered;

    public ReminderService(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _config = new ReminderConfig();

        _checkTimer = new DispatcherTimer();
        _checkTimer.Interval = TimeSpan.FromSeconds(30);
        _checkTimer.Tick += CheckReminders;
    }

    public void Start()
    {
        SubscribeToEvents();
        _checkTimer.Start();
    }

    public void Stop()
    {
        _checkTimer.Stop();
    }

    public void UpdateConfig(ReminderConfig config)
    {
        _config = config;
    }

    private void SubscribeToEvents()
    {
        _eventBus.Subscribe<AppChangedEvent>(OnAppChanged);
        _eventBus.Subscribe<UserLeftEvent>(OnUserLeft);
        _eventBus.Subscribe<UserReturnedEvent>(OnUserReturned);
    }

    private void OnAppChanged(AppChangedEvent e)
    {
        var isEntertainment = IsEntertainmentApp(e.AppName);

        if (isEntertainment && !_isEntertainment)
        {
            _lastEntertainmentStart = DateTime.Now;
            _isEntertainment = true;
            _isWorking = false;
        }
        else if (!isEntertainment && _isEntertainment)
        {
            _isEntertainment = false;
            _lastWorkStart = DateTime.Now;
            _isWorking = true;
        }
    }

    private void OnUserLeft(UserLeftEvent e)
    {
        _isWorking = false;
        _isEntertainment = false;
    }

    private void OnUserReturned(UserReturnedEvent e)
    {
        if (_config.AwayReminderEnabled && e.Duration.TotalMinutes >= _config.AwayThresholdMinutes)
        {
            TriggerReminder(ReminderType.AwayReturn, e.Duration);
        }
    }

    private void CheckReminders(object? sender, EventArgs e)
    {
        var now = DateTime.Now;

        // 检查娱乐超时
        if (_config.EntertainmentReminderEnabled && _isEntertainment)
        {
            var duration = now - _lastEntertainmentStart;
            if (duration.TotalMinutes >= _config.EntertainmentThresholdMinutes)
            {
                var timeSinceLast = now - _lastEntertainmentReminder;
                if (timeSinceLast.TotalMinutes >= _config.EntertainmentCooldownMinutes)
                {
                    TriggerReminder(ReminderType.EntertainmentTimeout, duration);
                    _lastEntertainmentReminder = now;
                }
            }
        }

        // 检查工作时间过长
        if (_config.BreakReminderEnabled && _isWorking)
        {
            var duration = now - _lastWorkStart;
            if (duration.TotalMinutes >= _config.WorkThresholdMinutes)
            {
                var timeSinceLast = now - _lastBreakReminder;
                if (timeSinceLast.TotalMinutes >= _config.BreakCooldownMinutes)
                {
                    TriggerReminder(ReminderType.WorkTooLong, duration);
                    _lastBreakReminder = now;
                }
            }
        }

        // 检查深夜
        if (_config.LateNightReminderEnabled)
        {
            if (now.Hour >= _config.LateNightHour && now.Hour < 6 && now.Minute == 0)
            {
                TriggerReminder(ReminderType.LateNight, TimeSpan.Zero);
            }
        }
    }

    private void TriggerReminder(ReminderType type, TimeSpan duration)
    {
        var message = GetReminderMessage(type, duration);

        ReminderTriggered?.Invoke(this, new ReminderEventArgs
        {
            Type = type,
            Message = message,
            Duration = duration
        });
    }

    private string GetReminderMessage(ReminderType type, TimeSpan duration)
    {
        return type switch
        {
            ReminderType.EntertainmentTimeout =>
                $"你已经娱乐了 {duration.TotalMinutes:F0} 分钟了，休息一下吧！",
            ReminderType.WorkTooLong =>
                $"你已经连续工作了 {duration.TotalMinutes:F0} 分钟，站起来活动活动！",
            ReminderType.LateNight =>
                "已经很晚了，早点休息对身体好哦~",
            ReminderType.AwayReturn =>
                "欢迎回来！你离开了好一会儿呢~",
            _ => "记得照顾好自己哦~"
        };
    }

    private bool IsEntertainmentApp(string appName)
    {
        var keywords = new[] { "game", "video", "bilibili", "youtube", "tiktok", "抖音", "游戏" };
        return keywords.Any(k => appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
