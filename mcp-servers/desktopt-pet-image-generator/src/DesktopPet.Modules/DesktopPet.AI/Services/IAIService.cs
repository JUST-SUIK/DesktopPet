using DesktopPet.Modules.DesktopPet.AI.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// AI 服务接口
/// </summary>
public interface IAIService
{
    Task<string> ChatAsync(string message, List<ChatMessage>? history = null);
    Task<string> GenerateDailyReportAsync(DailyReportData data);
    Task<string> AnalyzeBehaviorAsync(string behaviorSummary);
}
