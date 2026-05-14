namespace DesktopPet.Modules.DesktopPet.AI.Models;

/// <summary>
/// 提醒配置
/// </summary>
public class ReminderConfig
{
    // 娱乐超时提醒
    public bool EntertainmentReminderEnabled { get; set; } = true;
    public int EntertainmentThresholdMinutes { get; set; } = 30;
    public int EntertainmentCooldownMinutes { get; set; } = 15;

    // 休息提醒
    public bool BreakReminderEnabled { get; set; } = true;
    public int WorkThresholdMinutes { get; set; } = 60;
    public int BreakCooldownMinutes { get; set; } = 30;

    // 深夜提醒
    public bool LateNightReminderEnabled { get; set; } = true;
    public int LateNightHour { get; set; } = 23;

    // 离开提醒
    public bool AwayReminderEnabled { get; set; } = true;
    public int AwayThresholdMinutes { get; set; } = 5;

    // 提醒方式
    public bool ShowDialogue { get; set; } = true;
    public bool PlaySound { get; set; } = true;
    public bool BlockScreen { get; set; } = false;
}

/// <summary>
/// 提醒类型
/// </summary>
public enum ReminderType
{
    EntertainmentTimeout,
    WorkTooLong,
    LateNight,
    AwayReturn
}

/// <summary>
/// 提醒事件
/// </summary>
public class ReminderEventArgs : EventArgs
{
    public ReminderType Type { get; init; }
    public string Message { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
}
