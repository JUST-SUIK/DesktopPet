namespace DesktopPet.Shared.Models;

/// <summary>
/// 日报表
/// </summary>
public class DailyReport
{
    public int Id { get; set; }
    public DateTime ReportDate { get; set; }
    public int TotalScreenTimeSeconds { get; set; }
    public int WorkTimeSeconds { get; set; }
    public int EntertainmentTimeSeconds { get; set; }
    public int BreakTimeSeconds { get; set; }
    public string? TopAppsJson { get; set; }
    public string? TopWebsitesJson { get; set; }
    public string? AISummary { get; set; }
    public string? AchievementsJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
