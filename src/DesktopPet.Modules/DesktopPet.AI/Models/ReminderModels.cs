namespace DesktopPet.Modules.DesktopPet.AI.Models;

public class ReminderConfig
{
    // 娱乐超时
    public bool EntertainmentReminderEnabled { get; set; } = true;
    public int EntertainmentThresholdMinutes { get; set; } = 30;
    public int EntertainmentCooldownMinutes { get; set; } = 15;

    // 工作过久
    public bool BreakReminderEnabled { get; set; } = true;
    public int WorkThresholdMinutes { get; set; } = 60;
    public int BreakCooldownMinutes { get; set; } = 30;

    // 深夜
    public bool LateNightReminderEnabled { get; set; } = true;
    public int LateNightHour { get; set; } = 23;

    // 离开归来
    public bool AwayReminderEnabled { get; set; } = true;
    public int AwayThresholdMinutes { get; set; } = 5;

    // 久坐提醒
    public bool SedentaryReminderEnabled { get; set; } = true;
    public int SedentaryThresholdMinutes { get; set; } = 45;
    public int SedentaryCooldownMinutes { get; set; } = 30;

    // 眼疲劳提醒 (20-20-20 法则)
    public bool EyeStrainReminderEnabled { get; set; } = true;
    public int EyeStrainThresholdMinutes { get; set; } = 25;
    public int EyeStrainCooldownMinutes { get; set; } = 20;

    // 午休提醒
    public bool LunchReminderEnabled { get; set; } = true;
    public int LunchStartHour { get; set; } = 12;
    public int LunchEndHour { get; set; } = 13;

    // 下班提醒
    public bool OvertimeReminderEnabled { get; set; } = true;
    public int WorkEndHour { get; set; } = 18;
    public int OvertimeThresholdHours { get; set; } = 2;
}

public enum ReminderType
{
    EntertainmentTimeout,
    WorkTooLong,
    LateNight,
    AwayReturn,
    Sedentary,
    EyeStrain,
    LunchTime,
    Overtime
}

public class ReminderEventArgs : EventArgs
{
    public ReminderType Type { get; init; }
    public string Message { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
}
