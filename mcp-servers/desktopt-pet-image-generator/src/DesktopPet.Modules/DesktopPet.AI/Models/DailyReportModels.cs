using DesktopPet.Shared.Enums;

namespace DesktopPet.Modules.DesktopPet.AI.Models;

/// <summary>
/// 日报数据
/// </summary>
public class DailyReportData
{
    public DateTime Date { get; set; }
    public TimeSpan TotalScreenTime { get; set; }
    public TimeSpan WorkTime { get; set; }
    public TimeSpan EntertainmentTime { get; set; }
    public TimeSpan BreakTime { get; set; }
    public List<AppUsageInfo> TopApps { get; set; } = new();
    public List<WebsiteVisitInfo> TopWebsites { get; set; } = new();
    public List<AwayRecord> AwayRecords { get; set; } = new();
    public EmotionSummary EmotionSummary { get; set; } = new();
}

public class AppUsageInfo
{
    public string AppName { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public string Category { get; set; } = string.Empty;
    public int LaunchCount { get; set; }
}

public class WebsiteVisitInfo
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public int VisitCount { get; set; }
}

public class AwayRecord
{
    public DateTime LeaveTime { get; set; }
    public DateTime? ReturnTime { get; set; }
    public TimeSpan Duration { get; set; }
    public string? Reason { get; set; }
}

public class EmotionSummary
{
    public Dictionary<EmotionType, int> EmotionCounts { get; set; } = new();
    public EmotionType DominantEmotion { get; set; }
    public double AverageMoodScore { get; set; }
}
