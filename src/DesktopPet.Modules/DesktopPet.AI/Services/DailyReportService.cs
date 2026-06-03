using System.Text.Json;
using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日报服务 — 数据源已切换为 ManicTime（替代自家 Monitor 采集）
/// </summary>
public class DailyReportService
{
    private readonly ManicTimeReportReader _manicTime;
    private readonly IRepository<UserAway> _userAwayRepo;
    private readonly IRepository<DailyReport> _dailyReportRepo;
    private readonly IAIService _aiService;
    private readonly IPromptTemplateService? _promptTemplates;

    public DailyReportService(
        ManicTimeReportReader manicTime,
        IRepository<UserAway> userAwayRepo,
        IRepository<DailyReport> dailyReportRepo,
        IAIService aiService,
        IPromptTemplateService? promptTemplates = null)
    {
        _manicTime = manicTime;
        _userAwayRepo = userAwayRepo;
        _dailyReportRepo = dailyReportRepo;
        _aiService = aiService;
        _promptTemplates = promptTemplates;
    }

    public async Task<DailyReport> GenerateTodayReportAsync()
    {
        return await GenerateReportAsync(DateTime.Today);
    }

    public async Task<DailyReport> GenerateReportAsync(DateTime date)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        // 从 ManicTime 读取应用和网站使用数据
        var appUsages = await _manicTime.GetAppUsageAsync(date);
        var totalScreenTime = await _manicTime.GetTotalScreenTimeAsync(date);
        var (workTime, entertainmentTime) = await _manicTime.GetTimeByCategoryAsync(date);

        // 离开/休息数据仍从自家数据库读取（ManicTime 无此概念）
        var awayRecords = await _userAwayRepo.FindAsync(
            a => a.LeaveTime >= startDate && a.LeaveTime < endDate);

        var topApps = appUsages.Take(10).ToList();

        // AI 总结（使用 Ordis 人格 Prompt Builder）
        var reportData = new DailyReportData(
            date, totalScreenTime, workTime, entertainmentTime,
            topApps, new List<WebsiteVisitInfo>());

        var promptBuilder = new DailyReportPromptBuilder(_promptTemplates);
        var aiSummary = await _aiService.ChatWithPromptAsync(
            promptBuilder.BuildSystemPrompt(),
            promptBuilder.BuildUserPrompt(reportData));

        var report = new DailyReport
        {
            ReportDate = date,
            TotalScreenTimeSeconds = (int)totalScreenTime.TotalSeconds,
            WorkTimeSeconds = (int)workTime.TotalSeconds,
            EntertainmentTimeSeconds = (int)entertainmentTime.TotalSeconds,
            BreakTimeSeconds = (int)awayRecords.Sum(a => a.DurationSeconds),
            TopAppsJson = JsonSerializer.Serialize(topApps),
            AISummary = aiSummary,
            CreatedAt = DateTime.Now
        };

        // ReportDate 有唯一索引，存在则更新，否则新增
        var existing = (await _dailyReportRepo.FindAsync(r => r.ReportDate == date)).FirstOrDefault();
        if (existing != null)
        {
            existing.TotalScreenTimeSeconds = report.TotalScreenTimeSeconds;
            existing.WorkTimeSeconds = report.WorkTimeSeconds;
            existing.EntertainmentTimeSeconds = report.EntertainmentTimeSeconds;
            existing.BreakTimeSeconds = report.BreakTimeSeconds;
            existing.TopAppsJson = report.TopAppsJson;
            existing.AISummary = report.AISummary;
            await _dailyReportRepo.UpdateAsync(existing);
            return existing;
        }

        await _dailyReportRepo.AddAsync(report);
        return report;
    }

    public async Task<List<DailyReport>> GetRecentReportsAsync(int days = 7)
    {
        var startDate = DateTime.Today.AddDays(-days);
        var reports = await _dailyReportRepo.FindAsync(r => r.ReportDate >= startDate);
        return reports.OrderByDescending(r => r.ReportDate).ToList();
    }
}
