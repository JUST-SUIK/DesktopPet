namespace DesktopPet.Shared.Models;

/// <summary>
/// 主动对话触发器类型
/// </summary>
public enum ProactiveTriggerType
{
    WorkTooLong,       // 连续工作过久
    Entertainment,     // 娱乐超时
    LateNightWork,     // 深夜工作
    WindowSwitching,   // 窗口频繁切换
    ReturnFromAway,    // 离开归来
    ConsecutiveDays    // 连续工作天数
}

/// <summary>
/// 触发优先级
/// </summary>
public enum ProactivePriority
{
    Low,
    Medium,
    High
}

/// <summary>
/// 触发器检查结果
/// </summary>
public sealed record TriggerResult
{
    public ProactiveTriggerType Type { get; init; }
    public ProactivePriority Priority { get; init; }
    public double GlitchChance { get; init; }
    public string Instruction { get; init; } = string.Empty;
}

/// <summary>
/// 主动对话上下文（RAG 检索结果）
/// </summary>
public sealed record ProactiveContext
{
    public string RecentApps { get; init; } = string.Empty;
    public string TodayScreenTime { get; init; } = string.Empty;
    public string CurrentTime { get; init; } = string.Empty;
    public int ConsecutiveWorkDays { get; init; }
    public string InputActivity { get; init; } = string.Empty;
    public bool WasAway { get; init; }
}

/// <summary>
/// 触发器运行时状态
/// </summary>
public sealed class ProactiveTriggerState
{
    public ProactiveTriggerType Type { get; init; }
    public DateTime LastTriggered { get; set; } = DateTime.MinValue;
    public DateTime LastChecked { get; set; } = DateTime.MinValue;
    public int ConsecutiveCount { get; set; } = 0;
    public bool IsActive { get; set; } = false;
}

/// <summary>
/// 触发器配置（从 JSON 反序列化）
/// </summary>
public sealed class TriggerConfig
{
    public bool Enabled { get; set; } = true;
    public int ThresholdMinutes { get; set; }
    public int ThresholdCount { get; set; }
    public int ThresholdDays { get; set; }
    public int CooldownMinutes { get; set; }
    public int CooldownHours { get; set; }
    public int StartHour { get; set; }
    public int WindowSeconds { get; set; }
    public ProactivePriority Priority { get; set; }
    public double GlitchChance { get; set; }

    /// <summary>
    /// 有效冷却时间（分钟），CooldownHours 优先于 CooldownMinutes
    /// </summary>
    public int EffectiveCooldownMinutes => CooldownHours > 0 ? CooldownHours * 60 : CooldownMinutes;
}
