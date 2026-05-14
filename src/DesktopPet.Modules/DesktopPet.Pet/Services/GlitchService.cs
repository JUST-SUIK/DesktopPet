using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class GlitchService
{
    private readonly IEventBus? _eventBus;
    private readonly DispatcherTimer _pollTimer;
    private readonly Dictionary<GlitchTriggerType, GlitchTriggerState> _states = new();
    private readonly Dictionary<GlitchTriggerType, GlitchTriggerConfig> _configs = new();
    private readonly Random _rng = new();

    private DateTime _entertainmentStart;
    private bool _isEntertainment;

    public double RandomGlitchChanceEmotion { get; set; } = 0.05;
    public double RandomGlitchChanceStartup { get; set; } = 0.08;

    public event EventHandler<GlitchEventArgs>? GlitchTriggered;

    public GlitchService(IEventBus? eventBus = null)
    {
        _eventBus = eventBus;
        _pollTimer = new DispatcherTimer();

        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            _configs[type] = GlitchDefaults.For(type);
            _states[type] = new GlitchTriggerState { Type = type };
        }

        SubscribeEvents();
    }

    // --- Public API ---

    public void Start()
    {
        _pollTimer.Interval = TimeSpan.FromSeconds(2);
        _pollTimer.Tick += OnPoll;
        _pollTimer.Start();
    }

    public void Stop()
    {
        _pollTimer.Stop();
    }

    public void NotifyAchievementUnlocked()
    {
        TryTrigger(GlitchTriggerType.Achievement);
    }

    public void NotifySttFailed()
    {
        _states[GlitchTriggerType.SttFail].ConsecutiveFailCount++;
    }

    public void NotifySttSuccess()
    {
        _states[GlitchTriggerType.SttFail].ConsecutiveFailCount = 0;
    }

    public void NotifyClick()
    {
        var state = _states[GlitchTriggerType.Poke];
        var now = DateTime.Now;
        if ((now - state.ClickWindowStart).TotalSeconds > 10)
        {
            state.ClickCount = 0;
            state.ClickWindowStart = now;
        }
        state.ClickCount++;
    }

    public void NotifyAwayStart()
    {
        var state = _states[GlitchTriggerType.AwayReturn];
        state.AwayStart = DateTime.Now;
        state.WasAway = true;
    }

    public void NotifyAwayEnd()
    {
        var state = _states[GlitchTriggerType.AwayReturn];
        if (state.WasAway)
        {
            var awayDuration = DateTime.Now - state.AwayStart;
            if (awayDuration.TotalMinutes >= _configs[GlitchTriggerType.AwayReturn].ConditionThreshold)
            {
                TryTrigger(GlitchTriggerType.AwayReturn);
            }
        }
        state.WasAway = false;
    }

    public void NotifyUpdateAvailable()
    {
        TryTrigger(GlitchTriggerType.UpdateAvailable);
    }

    public void NotifyNetworkLost()
    {
        TryTrigger(GlitchTriggerType.NetworkLost);
    }

    public void NotifyCrashRestart()
    {
        TryTrigger(GlitchTriggerType.CrashRestart);
    }

    public void NotifyBatteryLevel(double percent)
    {
        var threshold = _configs[GlitchTriggerType.LowBattery].ConditionThreshold;
        if (percent <= threshold)
        {
            var state = _states[GlitchTriggerType.LowBattery];
            state.CurrentValue = percent;
            var scaledProb = _configs[GlitchTriggerType.LowBattery].Probability
                * (1.0 + (threshold - percent) / threshold);
            TryTrigger(GlitchTriggerType.LowBattery, scaledProb);
        }
    }

    public bool TryRandomGlitch(double probability)
    {
        if (_rng.NextDouble() < probability)
        {
            var situational = new[] { GlitchTriggerType.Entertainment, GlitchTriggerType.LateNight, GlitchTriggerType.TaskSwitch, GlitchTriggerType.HighResource };
            var type = situational[_rng.Next(situational.Length)];
            return TryTrigger(type);
        }
        return false;
    }

    // --- Internal ---

    private void SubscribeEvents()
    {
        if (_eventBus == null) return;

        _eventBus.Subscribe<AppChangedEvent>(e =>
        {
            var isEnt = IsEntertainmentApp(e.AppName);
            if (isEnt && !_isEntertainment)
            {
                _entertainmentStart = DateTime.Now;
                _isEntertainment = true;
            }
            else if (!isEnt && _isEntertainment)
            {
                _isEntertainment = false;
            }

            var state = _states[GlitchTriggerType.TaskSwitch];
            var now = DateTime.Now;
            if ((now - state.SwitchWindowStart).TotalSeconds > 10)
            {
                state.SwitchCount = 0;
                state.SwitchWindowStart = now;
            }
            state.SwitchCount++;
        });
    }

    private void OnPoll(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        CheckEntertainment(now);
        CheckLateNight(now);
        CheckPoke(now);
        CheckSttFail(now);
        CheckTaskSwitch(now);
        CheckHighResource(now);
    }

    private void CheckEntertainment(DateTime now)
    {
        if (!_isEntertainment) return;
        var type = GlitchTriggerType.Entertainment;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if ((now - _entertainmentStart).TotalMinutes >= cfg.ConditionThreshold)
            TryTrigger(type);
    }

    private void CheckLateNight(DateTime now)
    {
        var type = GlitchTriggerType.LateNight;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (now.Hour >= 23 || now.Hour < 6)
            TryTrigger(type);
    }

    private void CheckPoke(DateTime now)
    {
        var type = GlitchTriggerType.Poke;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.ClickCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
                state.ClickCount = 0;
        }
    }

    private void CheckSttFail(DateTime now)
    {
        var type = GlitchTriggerType.SttFail;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.ConsecutiveFailCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
                state.ConsecutiveFailCount = 0;
        }
    }

    private void CheckTaskSwitch(DateTime now)
    {
        var type = GlitchTriggerType.TaskSwitch;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.SwitchCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
                state.SwitchCount = 0;
        }
    }

    private void CheckHighResource(DateTime now)
    {
        var type = GlitchTriggerType.HighResource;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        var memUsage = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
        if (memUsage > 200)
            TryTrigger(type);
    }

    private bool TryTrigger(GlitchTriggerType type, double? overrideProbability = null)
    {
        var cfg = _configs[type];
        var state = _states[type];
        var now = DateTime.Now;

        if (cfg.Cooldown > TimeSpan.Zero && (now - state.LastTriggered) < cfg.Cooldown)
            return false;

        var prob = overrideProbability ?? cfg.Probability;
        if (_rng.NextDouble() >= prob)
            return false;

        state.LastTriggered = now;

        GlitchTriggered?.Invoke(this, new GlitchEventArgs
        {
            TriggerType = type,
            Message = $"[Glitch:{type}]",
            IsAIGenerated = false,
        });

        return true;
    }

    private static bool IsEntertainmentApp(string appName)
    {
        var keywords = new[] { "game", "video", "bilibili", "youtube", "tiktok", "抖音", "steam", "epic" };
        return keywords.Any(k => appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
