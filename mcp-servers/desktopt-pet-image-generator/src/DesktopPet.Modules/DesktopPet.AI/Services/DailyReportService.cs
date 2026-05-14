using System.Text.Json;
using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日报服务实现
/// </summary>
public class DailyReportService : IDailyReportService
{
    private readonly IRepository<AppUsage> _appUsageRepo;
    private readonly IRepository<WebsiteVisit> _websiteVisitRepo;
    private readonly IRepository<UserAway> _userAwayRepo;
    private readonly IRepository<EmotionLog> _emotionLogRepo;
    private readonly IRepository<DailyReport> _dailyReportRepo;
    private readonly IAIService _aiService;

    public DailyReportService(
        IRepository<AppUsage> appUsageRepo,
        IRepository<WebsiteVisit> websiteVisitRepo,
        IRepository<UserAway> userAwayRepo,
        IRepository<EmotionLog> emotionLogRepo,
        IRepository<DailyReport> dailyReportRepo,
        IAIService aiService)
    {
        _appUsageRepo = appUsageRepo;
        _websiteVisitRepo = websiteVisitRepo;
        _userAwayRepo = userAwayRepo;
        _emotionLogRepo = emotionLogRepo;
        _dailyReportRepo = dailyReportRepo;
        _aiService = aiService;
    }

    public async Task<DailyReport> GenerateTodayReportAsync()
    {
        return await GenerateReportAsync(DateTime.Today);
    }

    public async Task<DailyReport> GenerateReportAsync(DateTime date)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        // 查询应用使用数据
        var appUsages = await _appUsageRepo.FindAsync(
            a => a.StartTime >= startDate && a.StartTime < endDate);

        // 查询网站访问数据
        var websiteVisits = await _websiteVisitRepo.FindAsync(
            w => w.StartTime >= startDate && w.StartTime < endDate);

        // 查询离开记录
        var awayRecords = await _userAwayRepo.FindAsync(
            a => a.LeaveTime >= startDate && a.LeaveTime < endDate);

        // 查询情绪记录
        var emotionLogs = await _emotionLogRepo.FindAsync(
            e => e.Timestamp >= startDate && e.Timestamp < endDate);

        // 统计数据
        var reportData = new DailyReportData
        {
            Date = date,
            TotalScreenTime = TimeSpan.FromSeconds(appUsages.Sum(u => u.DurationSeconds)),
            WorkTime = TimeSpan.FromSeconds(
                appUsages.Where(u => u.Category == AppCategory.Work)
                         .Sum(u => u.DurationSeconds)),
            EntertainmentTime = TimeSpan.FromSeconds(
                appUsages.Where(u => u.Category == AppCategory.Entertainment)
                         .Sum(u => u.DurationSeconds)),
            BreakTime = TimeSpan.FromSeconds(awayRecords.Sum(a => a.DurationSeconds)),
            TopApps = GetTopApps(appUsages, 10),
            TopWebsites = GetTopWebsites(websiteVisits, 10),
            AwayRecords = awayRecords.Select(a => new AwayRecord
            {
                LeaveTime = a.LeaveTime,
                ReturnTime = a.ReturnTime,
                Duration = TimeSpan.FromSeconds(a.DurationSeconds),
                Reason = a.Reason
            }).ToList(),
            EmotionSummary = SummarizeEmotions(emotionLogs)
        };

        // 生成 AI 总结
        var aiSummary = await _aiService.GenerateDailyReportAsync(reportData);

        // 保存日报
        var report = new DailyReport
        {
            ReportDate = date,
            TotalScreenTimeSeconds = (int)reportData.TotalScreenTime.TotalSeconds,
            WorkTimeSeconds = (int)reportData.WorkTime.TotalSeconds,
            EntertainmentTimeSeconds = (int)reportData.EntertainmentTime.TotalSeconds,
            BreakTimeSeconds = (int)reportData.BreakTime.TotalSeconds,
            TopAppsJson = JsonSerializer.Serialize(reportData.TopApps),
            TopWebsitesJson = JsonSerializer.Serialize(reportData.TopWebsites),
            AISummary = aiSummary,
            AchievementsJson = JsonSerializer.Serialize(new List<string>())
        };

        await _dailyReportRepo.AddAsync(report);

        return report;
    }

    public async Task<List<DailyReport>> GetRecentReportsAsync(int days = 7)
    {
        var startDate = DateTime.Today.AddDays(-days);
        var reports = await _dailyReportRepo.FindAsync(r => r.ReportDate >= startDate);
        return reports.OrderByDescending(r => r.ReportDate).ToList();
    }

    private List<AppUsageInfo> GetTopApps(IEnumerable<AppUsage> usages, int count)
    {
        return usages
            .GroupBy(u => u.AppName)
            .Select(g => new AppUsageInfo
            {
                AppName = g.Key,
                Duration = TimeSpan.FromSeconds(g.Sum(u => u.DurationSeconds)),
                Category = g.First().Category.ToString(),
                LaunchCount = g.Count()
            })
            .OrderByDescending(a => a.Duration)
            .Take(count)
            .ToList();
    }

    private List<WebsiteVisitInfo> GetTopWebsites(IEnumerable<WebsiteVisit> visits, int count)
    {
        return visits
            .GroupBy(v => v.Url)
            .Select(g => new WebsiteVisitInfo
            {
                Url = g.Key,
                Title = g.First().Title ?? g.Key,
                Duration = TimeSpan.FromSeconds(g.Sum(v => v.DurationSeconds)),
                VisitCount = g.Count()
            })
            .OrderByDescending(w => w.Duration)
            .Take(count)
            .ToList();
    }

    private EmotionSummary SummarizeEmotions(IEnumerable<EmotionLog> logs)
    {
        var emotionCounts = logs
            .GroupBy(l => l.EmotionType)
            .ToDictionary(g => g.Key, g => g.Count());

        var dominantEmotion = emotionCounts.Any()
            ? emotionCounts.OrderByDescending(e => e.Value).First().Key
            : EmotionType.Idle;

        return new EmotionSummary
        {
            EmotionCounts = emotionCounts,
            DominantEmotion = dominantEmotion,
            AverageMoodScore = 0.5
        };
    }
}
