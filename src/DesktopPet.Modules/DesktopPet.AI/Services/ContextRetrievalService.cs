using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 上下文检索服务 — 从各数据源检索用户行为数据，构造结构化上下文摘要（RAG 的 Retrieval 环节）
/// </summary>
public class ContextRetrievalService
{
    private readonly IRepository<AppUsage> _appUsageRepo;
    private readonly IInputMonitor _inputMonitor;
    private readonly IAwayDetector _awayDetector;
    private readonly IConfiguration _config;

    public ContextRetrievalService(
        IRepository<AppUsage> appUsageRepo,
        IInputMonitor inputMonitor,
        IAwayDetector awayDetector,
        IConfiguration config)
    {
        _appUsageRepo = appUsageRepo;
        _inputMonitor = inputMonitor;
        _awayDetector = awayDetector;
        _config = config;
    }

    /// <summary>
    /// 构造主动对话上下文
    /// </summary>
    public virtual async Task<ProactiveContext> BuildContextAsync()
    {
        var recentApps = await GetRecentAppsSummaryAsync(TimeSpan.FromHours(2));
        var todayScreenTime = await GetTodayScreenTimeAsync();
        var currentTime = DateTime.Now.ToString("HH:mm");
        var workDays = await CalculateConsecutiveWorkDaysAsync();
        var inputActivity = $"{_inputMonitor.GetKeyPressRate():F1} 次/秒";

        return new ProactiveContext
        {
            RecentApps = recentApps,
            TodayScreenTime = todayScreenTime,
            CurrentTime = currentTime,
            ConsecutiveWorkDays = workDays,
            InputActivity = inputActivity,
            WasAway = _awayDetector.IsAway
        };
    }

    /// <summary>
    /// 获取最近 N 小时的应用使用摘要（前 5 个）
    /// </summary>
    private async Task<string> GetRecentAppsSummaryAsync(TimeSpan period)
    {
        var cutoff = DateTime.Now - period;
        var usages = await _appUsageRepo.FindAsync(u => u.StartTime > cutoff);

        var grouped = usages
            .GroupBy(u => u.AppName)
            .Select(g => new
            {
                App = g.Key,
                Duration = g.Sum(u => (double)u.DurationSeconds)
            })
            .OrderByDescending(x => x.Duration)
            .Take(5)
            .ToList();

        if (grouped.Count == 0)
            return "无应用使用记录";

        return string.Join(", ", grouped.Select(x =>
        {
            var mins = x.Duration / 60.0;
            return mins >= 60
                ? $"{x.App} ({mins / 60:F1}h)"
                : $"{x.App} ({mins:F0}min)";
        }));
    }

    /// <summary>
    /// 获取今日总屏幕时间
    /// </summary>
    private async Task<string> GetTodayScreenTimeAsync()
    {
        var today = DateTime.Today;
        var usages = await _appUsageRepo.FindAsync(u => u.StartTime >= today);
        var totalSeconds = usages.Sum(u => (double)u.DurationSeconds);
        var totalMinutes = totalSeconds / 60.0;

        if (totalMinutes < 60)
            return $"{totalMinutes:F0} 分钟";
        return $"{totalMinutes / 60:F1} 小时";
    }

    /// <summary>
    /// 计算连续工作天数（简化：检查每天是否有 AppUsage 记录）
    /// </summary>
    private async Task<int> CalculateConsecutiveWorkDaysAsync()
    {
        int days = 0;

        for (int i = 0; i < 30; i++)
        {
            var dayStart = DateTime.Today.AddDays(-i);
            var dayEnd = dayStart.AddDays(1);
            var records = await _appUsageRepo.FindAsync(
                u => u.StartTime >= dayStart && u.StartTime < dayEnd);
            var hasUsage = records.Any();

            if (hasUsage)
                days++;
            else
                break;
        }

        return days;
    }
}
