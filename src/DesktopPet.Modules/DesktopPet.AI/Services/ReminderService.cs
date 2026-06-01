using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

public class ReminderService
{
    private readonly IEventBus _eventBus;
    private readonly DispatcherTimer _checkTimer;
    private ReminderConfig _config;

    // 娱乐/工作跟踪
    private DateTime _lastEntertainmentStart;
    private DateTime _lastWorkStart;
    private DateTime _lastBreakReminder = DateTime.MinValue;
    private DateTime _lastEntertainmentReminder = DateTime.MinValue;
    private bool _isEntertainment;
    private bool _isWorking;

    // 久坐跟踪
    private DateTime _sessionStartTime = DateTime.Now;
    private DateTime _lastSedentaryReminder = DateTime.MinValue;

    // 眼疲劳跟踪
    private DateTime _lastEyeRestTime = DateTime.Now;
    private DateTime _lastEyeStrainReminder = DateTime.MinValue;

    // 午休/下班 — 每日只提醒一次
    private DateTime _lastLunchCheck = DateTime.Today;
    private DateTime _lastOvertimeCheck = DateTime.Today;

    public event EventHandler<ReminderEventArgs>? ReminderTriggered;

    public ReminderService(IEventBus eventBus)
    {
        _eventBus = eventBus;
        _config = new ReminderConfig();
        _checkTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _checkTimer.Tick += CheckReminders;
    }

    public void Start()
    {
        _eventBus.Subscribe<AppChangedEvent>(OnAppChanged);
        _eventBus.Subscribe<UserLeftEvent>(e =>
        {
            _isWorking = false;
            _isEntertainment = false;
        });
        _eventBus.Subscribe<UserReturnedEvent>(OnUserReturned);
        _checkTimer.Start();
    }

    public void Stop() => _checkTimer.Stop();

    public void UpdateConfig(ReminderConfig config) => _config = config;

    private void OnAppChanged(AppChangedEvent e)
    {
        var isEntertainment = IsEntertainmentApp(e.AppName);

        if (isEntertainment)
        {
            if (!_isEntertainment)
                _lastEntertainmentStart = DateTime.Now;
            _isEntertainment = true;
            _isWorking = false;
        }
        else
        {
            if (!_isWorking)
                _lastWorkStart = DateTime.Now;
            _isWorking = true;
            _isEntertainment = false;
        }
    }

    private void OnUserReturned(UserReturnedEvent e)
    {
        // 离开回来重置久坐计时
        _sessionStartTime = DateTime.Now;
        _lastEyeRestTime = DateTime.Now;

        if (_config.AwayReminderEnabled && e.Duration.TotalMinutes >= _config.AwayThresholdMinutes)
            TriggerReminder(ReminderType.AwayReturn, e.Duration);
    }

    private void CheckReminders(object? sender, EventArgs e)
    {
        var now = DateTime.Now;

        CheckEntertainment(now);
        CheckWorkTooLong(now);
        CheckLateNight(now);
        CheckSedentary(now);
        CheckEyeStrain(now);
        CheckLunch(now);
        CheckOvertime(now);
    }

    private bool IsWorkingHours()
    {
        var h = DateTime.Now.Hour;
        return h >= 9 && h <= _config.WorkEndHour;
    }

    private string GetGreeting()
    {
        var greetings = new[]
        {
            "主人", "小主人", "亲爱的主人",
            "亲爱的", "宝贝", "呐"
        };
        return greetings[Random.Shared.Next(greetings.Length)];
    }

    #region Reminder Checks

    private void CheckEntertainment(DateTime now)
    {
        if (!_config.EntertainmentReminderEnabled || !_isEntertainment) return;
        var duration = now - _lastEntertainmentStart;
        if (duration.TotalMinutes >= _config.EntertainmentThresholdMinutes)
        {
            var cooldownRemaining = _config.EntertainmentCooldownMinutes - (now - _lastEntertainmentReminder).TotalMinutes;
            if (cooldownRemaining > 0)
            {
                Console.WriteLine($"[DEBUG:Reminder] Skipped EntertainmentTimeout — cooldown active ({cooldownRemaining:F0}s left)");
                return;
            }
            var msg = $"{GetGreeting()}～你已经娱乐了 {duration.TotalMinutes:F0} 分钟啦，该歇歇眼睛了！";
            TriggerReminder(ReminderType.EntertainmentTimeout, duration, msg);
            _lastEntertainmentReminder = now;
        }
    }

    private void CheckWorkTooLong(DateTime now)
    {
        if (!_config.BreakReminderEnabled || !_isWorking) return;
        var duration = now - _lastWorkStart;
        if (duration.TotalMinutes >= _config.WorkThresholdMinutes)
        {
            var cooldownRemaining = _config.BreakCooldownMinutes - (now - _lastBreakReminder).TotalMinutes;
            if (cooldownRemaining > 0)
            {
                Console.WriteLine($"[DEBUG:Reminder] Skipped WorkTooLong — cooldown active ({cooldownRemaining:F0}s left)");
                return;
            }
            var msg = $"{GetGreeting()}～你已经连续工作 {duration.TotalMinutes:F0} 分钟了，起来走走喝杯水吧！";
            TriggerReminder(ReminderType.WorkTooLong, duration, msg);
            _lastBreakReminder = now;
        }
    }

    private void CheckLateNight(DateTime now)
    {
        if (!_config.LateNightReminderEnabled) return;
        if (now.Hour >= _config.LateNightHour || now.Hour < 6)
        {
            if (now.Minute == 0 || (now - _lastBreakReminder).TotalHours > 1)
            {
                var msg = now.Hour >= _config.LateNightHour
                    ? $"都 {_config.LateNightHour} 点啦！早点睡吧，明天精神才好哟～"
                    : "这么晚了还在熬，我会心疼的...快去睡觉！";
                TriggerReminder(ReminderType.LateNight, TimeSpan.Zero, msg);
                _lastBreakReminder = now;
            }
        }
    }

    private void CheckSedentary(DateTime now)
    {
        if (!_config.SedentaryReminderEnabled) return;
        if (_isWorking || _isEntertainment)
        {
            var sessionDuration = now - _sessionStartTime;
            if (sessionDuration.TotalMinutes >= _config.SedentaryThresholdMinutes)
            {
                var cooldownRemaining = _config.SedentaryCooldownMinutes - (now - _lastSedentaryReminder).TotalMinutes;
                if (cooldownRemaining > 0)
                {
                    Console.WriteLine($"[DEBUG:Reminder] Skipped Sedentary — cooldown active ({cooldownRemaining:F0}s left)");
                    return;
                }
                var msg = $"{GetGreeting()}～你已经连续坐了 {sessionDuration.TotalMinutes:F0} 分钟，站起来伸个懒腰吧！🧘";
                TriggerReminder(ReminderType.Sedentary, sessionDuration, msg);
                _lastSedentaryReminder = now;
            }
        }
    }

    private void CheckEyeStrain(DateTime now)
    {
        if (!_config.EyeStrainReminderEnabled) return;
        if (_isWorking || _isEntertainment)
        {
            var sinceRest = now - _lastEyeRestTime;
            if (sinceRest.TotalMinutes >= _config.EyeStrainThresholdMinutes)
            {
                var cooldownRemaining = _config.EyeStrainCooldownMinutes - (now - _lastEyeStrainReminder).TotalMinutes;
                if (cooldownRemaining > 0)
                {
                    Console.WriteLine($"[DEBUG:Reminder] Skipped EyeStrain — cooldown active ({cooldownRemaining:F0}s left)");
                    return;
                }
                var msg = $"{GetGreeting()}～盯着屏幕 {sinceRest.TotalMinutes:F0} 分钟啦！看看远方 20 秒，让眼睛休息一下吧 👀";
                TriggerReminder(ReminderType.EyeStrain, sinceRest, msg);
                _lastEyeStrainReminder = now;
                _lastEyeRestTime = now;
            }
        }
    }

    private void CheckLunch(DateTime now)
    {
        if (!_config.LunchReminderEnabled) return;
        if (_lastLunchCheck.Date == now.Date) return; // 已提醒过今天

        if (now.Hour >= _config.LunchStartHour && now.Hour < _config.LunchEndHour && _isWorking)
        {
            var msg = $"{GetGreeting()}～中午啦！该吃午饭了，别饿着肚子干活哦 🍚";
            TriggerReminder(ReminderType.LunchTime, TimeSpan.Zero, msg);
            _lastLunchCheck = now.Date;
        }
    }

    private void CheckOvertime(DateTime now)
    {
        if (!_config.OvertimeReminderEnabled) return;
        if (_lastOvertimeCheck.Date == now.Date && _lastOvertimeCheck.Hour == now.Hour) return;

        if (now.Hour >= _config.WorkEndHour + _config.OvertimeThresholdHours && _isWorking)
        {
            var extraHours = now.Hour - _config.WorkEndHour;
            var msg = $"{GetGreeting()}～已经加班 {extraHours} 小时了！今天的工作明天再做吧，身体要紧 💪";
            TriggerReminder(ReminderType.Overtime, TimeSpan.FromHours(extraHours), msg);
            _lastOvertimeCheck = now;
        }
    }

    #endregion

    private void TriggerReminder(ReminderType type, TimeSpan duration, string? customMessage = null)
    {
        var message = customMessage ?? (type switch
        {
            ReminderType.EntertainmentTimeout => $"你已经娱乐了 {duration.TotalMinutes:F0} 分钟了，休息一下吧！",
            ReminderType.WorkTooLong => $"你已经连续工作了 {duration.TotalMinutes:F0} 分钟，站起来活动活动！",
            ReminderType.LateNight => "已经很晚了，早点休息对身体好哦~",
            ReminderType.AwayReturn => "欢迎回来！你离开了好一会儿呢~",
            ReminderType.Sedentary => $"你已经坐了 {duration.TotalMinutes:F0} 分钟了，起来动一动！",
            ReminderType.EyeStrain => "盯着屏幕太久了，让眼睛休息一下吧！",
            ReminderType.LunchTime => "到饭点啦，去吃午饭吧！",
            ReminderType.Overtime => "已经加班很久了，早些回去吧！",
            _ => "记得照顾好自己哦~"
        });
        Console.WriteLine($"[DEBUG:Reminder] Triggered: {type} — \"{message}\" at {DateTime.Now:HH:mm:ss}");
        ReminderTriggered?.Invoke(this, new ReminderEventArgs { Type = type, Message = message, Duration = duration });

        // 发布健康行为事件 → 触发成就系统
        var action = type switch
        {
            ReminderType.Sedentary => "break_taken",
            ReminderType.EyeStrain => "eye_rest",
            ReminderType.LunchTime => "lunch_taken",
            _ => null
        };
        if (action != null)
            _eventBus.Publish(new HealthActionEvent(action));
    }

    private bool IsEntertainmentApp(string appName)
    {
        var keywords = new[] { "game", "video", "bilibili", "youtube", "tiktok", "抖音", "游戏", "娱乐" };
        return keywords.Any(k => appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
