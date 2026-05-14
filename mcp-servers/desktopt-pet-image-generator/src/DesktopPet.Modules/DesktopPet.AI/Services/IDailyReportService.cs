using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日报服务接口
/// </summary>
public interface IDailyReportService
{
    Task<DailyReport> GenerateTodayReportAsync();
    Task<DailyReport> GenerateReportAsync(DateTime date);
    Task<List<DailyReport>> GetRecentReportsAsync(int days = 7);
}
