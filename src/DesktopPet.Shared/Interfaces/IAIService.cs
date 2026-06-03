namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// AI服务接口
/// </summary>
public interface IAIService
{
    Task<string> ChatAsync(string message, List<ChatMessage>? history = null);
    Task<string> ChatWithPromptAsync(string systemPrompt, string userMessage);
    Task<string> GenerateDailyReportAsync(DailyReportData data);
    Task<string> AnalyzeBehaviorAsync(UserBehavior behavior);
}

public record ChatMessage(string Role, string Content, DateTime Timestamp);

public record DailyReportData(
    DateTime Date,
    TimeSpan TotalScreenTime,
    TimeSpan WorkTime,
    TimeSpan EntertainmentTime,
    List<AppUsageInfo> TopApps,
    List<WebsiteVisitInfo> TopWebsites
);

public record AppUsageInfo(string AppName, TimeSpan Duration, string Category);

public record WebsiteVisitInfo(string Url, TimeSpan Duration, string Category);

public record UserBehavior(
    int AppSwitches,
    TimeSpan TotalTime,
    TimeSpan EntertainmentTime,
    double AverageKeyPressRate,
    double AverageMouseClickRate,
    DateTime StartTime
);
