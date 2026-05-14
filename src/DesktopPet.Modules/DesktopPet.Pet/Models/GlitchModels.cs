namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// Glitch trigger type identifiers — matches docs/character/ai/ordis.md glitch_triggers table.
/// </summary>
public enum GlitchTriggerType
{
    // Situational (8)
    Entertainment,   // 连续娱乐/摸鱼超阈值
    LateNight,       // 深夜仍在使用
    Poke,            // 短时间内重复点击
    AwayReturn,      // 离开 >N 分钟后返回
    TaskSwitch,      // 窗口切换频率超阈值
    SttFail,         // STT 连续识别失败
    Achievement,     // 成就解锁
    HighResource,    // CPU/内存高占用

    // System events (4)
    LowBattery,      // 电量进入各区间
    CrashRestart,    // 非正常退出后重启
    UpdateAvailable, // 软件/系统更新可用
    NetworkLost,     // 断网
}

/// <summary>
/// Probability config for a single trigger type.
/// </summary>
public record GlitchTriggerConfig(
    GlitchTriggerType Type,
    bool Enabled,
    double Probability,           // 0.0 - 1.0
    TimeSpan Cooldown,            // 触发后冷却时间
    TimeSpan CheckInterval,       // 检查间隔
    double ConditionThreshold     // 触发条件阈值（含义因类型而异）
);

/// <summary>
/// State tracking for a single trigger (runtime, not persisted).
/// </summary>
public class GlitchTriggerState
{
    public GlitchTriggerType Type { get; init; }
    public DateTime LastTriggered { get; set; } = DateTime.MinValue;
    public DateTime LastChecked { get; set; } = DateTime.Now;
    public double CurrentValue { get; set; }

    // Type-specific accumulators
    public int ConsecutiveFailCount { get; set; }  // for SttFail
    public int ClickCount { get; set; }            // for Poke
    public DateTime ClickWindowStart { get; set; } // for Poke
    public int SwitchCount { get; set; }           // for TaskSwitch
    public DateTime SwitchWindowStart { get; set; }// for TaskSwitch
    public DateTime AwayStart { get; set; }        // for AwayReturn
    public bool WasAway { get; set; }              // for AwayReturn
}

/// <summary>
/// Event args raised when a glitch triggers.
/// </summary>
public class GlitchEventArgs : EventArgs
{
    public GlitchTriggerType TriggerType { get; init; }
    public string Message { get; init; } = string.Empty;
    public string NormalLine { get; init; } = string.Empty;
    public string GlitchLine { get; init; } = string.Empty;
    public string RecoveryLine { get; init; } = string.Empty;
    public bool IsAIGenerated { get; init; }
}

/// <summary>
/// Default configs for all 12 triggers (from grill-me decisions).
/// </summary>
public static class GlitchDefaults
{
    public static GlitchTriggerConfig For(GlitchTriggerType type) => type switch
    {
        GlitchTriggerType.Entertainment  => new(type, true, 0.15, TimeSpan.FromMinutes(10),  TimeSpan.FromMinutes(5),  30),
        GlitchTriggerType.LateNight      => new(type, true, 0.10, TimeSpan.FromMinutes(60),  TimeSpan.FromMinutes(30), 0),
        GlitchTriggerType.Poke           => new(type, true, 0.20, TimeSpan.FromMinutes(5),   TimeSpan.FromSeconds(2),  5),
        GlitchTriggerType.AwayReturn     => new(type, true, 0.15, TimeSpan.FromMinutes(30),  TimeSpan.FromSeconds(30), 15),
        GlitchTriggerType.TaskSwitch     => new(type, true, 0.12, TimeSpan.FromMinutes(5),   TimeSpan.FromSeconds(3),  8),
        GlitchTriggerType.SttFail        => new(type, true, 0.15, TimeSpan.FromMinutes(3),   TimeSpan.FromSeconds(5),  5),
        GlitchTriggerType.Achievement    => new(type, true, 0.08, TimeSpan.Zero,             TimeSpan.Zero,            0),
        GlitchTriggerType.HighResource   => new(type, true, 0.10, TimeSpan.FromMinutes(20),  TimeSpan.FromMinutes(10), 80),
        GlitchTriggerType.LowBattery     => new(type, true, 0.25, TimeSpan.FromMinutes(10),  TimeSpan.FromMinutes(2),  10),
        GlitchTriggerType.CrashRestart   => new(type, true, 0.80, TimeSpan.FromMinutes(60),  TimeSpan.Zero,            0),
        GlitchTriggerType.UpdateAvailable=> new(type, true, 0.08, TimeSpan.FromHours(2),     TimeSpan.FromMinutes(30), 0),
        GlitchTriggerType.NetworkLost    => new(type, true, 0.20, TimeSpan.FromMinutes(15),   TimeSpan.FromSeconds(30), 0),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
