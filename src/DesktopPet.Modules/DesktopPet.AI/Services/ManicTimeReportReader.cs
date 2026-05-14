using System.IO;
using Microsoft.Data.Sqlite;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 读取 ManicTime 的 SQLite 数据库获取使用统计，
/// 替代 DesktopPet 自带的监控数据采集。
/// </summary>
public class ManicTimeReportReader
{
    private readonly string _dbPath;

    /// <summary>
    /// 娱乐/非工作应用关键词列表（与 ReminderService 保持一致并补充）
    /// </summary>
    private static readonly string[] EntertainmentKeywords =
        ["game", "video", "bilibili", "youtube", "tiktok", "抖音", "游戏",
         "cloudmusic", "netease", "music", "音乐", "电影", "影视", "直播",
         "acfun", "niconico", "netflix", "spotify", "twitch", "steam"];

    public ManicTimeReportReader()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _dbPath = Path.Combine(localAppData, @"Finkit\ManicTime\ManicTimeReports.db");
    }

    /// <summary>
    /// ManicTime 是否已安装并可访问
    /// </summary>
    public bool IsAvailable => File.Exists(_dbPath);

    /// <summary>
    /// 获取指定日期的应用使用排名
    /// </summary>
    public async Task<List<AppUsageInfo>> GetAppUsageAsync(DateTime date)
    {
        var results = new List<AppUsageInfo>();
        if (!IsAvailable) return results;

        var start = date.Date;
        var end = start.AddDays(1);

        try
        {
            using var conn = CreateConnection();
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT g.Name, CAST(SUM(a.TotalSeconds) AS INTEGER) as TotalSec
                FROM Ar_ApplicationByDay a
                JOIN Ar_CommonGroup g ON a.CommonId = g.CommonId
                WHERE a.Hour >= @start AND a.Hour < @end
                GROUP BY g.Name
                HAVING TotalSec > 0
                ORDER BY TotalSec DESC";

            cmd.Parameters.AddWithValue("@start", start);
            cmd.Parameters.AddWithValue("@end", end);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var name = reader.GetString(0);
                var seconds = reader.GetInt32(1);
                var category = IsEntertainment(name) ? "Entertainment" : "Work";
                results.Add(new AppUsageInfo(name, TimeSpan.FromSeconds(seconds), category));
            }
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ManicTime] 读取失败: {ex.Message}");
        }

        return results;
    }

    /// <summary>
    /// 获取指定日期的总屏幕使用时间
    /// </summary>
    public async Task<TimeSpan> GetTotalScreenTimeAsync(DateTime date)
    {
        if (!IsAvailable) return TimeSpan.Zero;

        var start = date.Date;
        var end = start.AddDays(1);

        try
        {
            using var conn = CreateConnection();
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(TotalSeconds), 0) FROM Ar_ApplicationByDay WHERE Hour >= @start AND Hour < @end";
            cmd.Parameters.AddWithValue("@start", start);
            cmd.Parameters.AddWithValue("@end", end);

            var result = await cmd.ExecuteScalarAsync();
            return TimeSpan.FromSeconds(Convert.ToInt32(result));
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ManicTime] 读取总时间失败: {ex.Message}");
            return TimeSpan.Zero;
        }
    }

    /// <summary>
    /// 获取指定日期的工作/娱乐细分时间
    /// </summary>
    public async Task<(TimeSpan Work, TimeSpan Entertainment)> GetTimeByCategoryAsync(DateTime date)
    {
        var apps = await GetAppUsageAsync(date);
        var work = TimeSpan.Zero;
        var entertainment = TimeSpan.Zero;

        foreach (var app in apps)
        {
            if (app.Category == "Entertainment")
                entertainment += app.Duration;
            else
                work += app.Duration;
        }

        return (work, entertainment);
    }

    /// <summary>
    /// 获取指定日期的网站使用排名
    /// </summary>
    public async Task<List<WebsiteVisitInfo>> GetWebsiteUsageAsync(DateTime date)
    {
        var results = new List<WebsiteVisitInfo>();
        if (!IsAvailable) return results;

        var start = date.Date;
        var end = start.AddDays(1);

        try
        {
            using var conn = CreateConnection();
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT g.Name, CAST(SUM(w.TotalSeconds) AS INTEGER) as TotalSec
                FROM Ar_WebsiteByDay w
                JOIN Ar_CommonGroup g ON w.CommonId = g.CommonId
                WHERE w.Hour >= @start AND w.Hour < @end
                GROUP BY g.Name
                HAVING TotalSec > 0
                ORDER BY TotalSec DESC";

            cmd.Parameters.AddWithValue("@start", start);
            cmd.Parameters.AddWithValue("@end", end);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var name = reader.GetString(0);
                var seconds = reader.GetInt32(1);
                var category = IsEntertainment(name) ? "Entertainment" : "Work";
                results.Add(new WebsiteVisitInfo(name, TimeSpan.FromSeconds(seconds), category));
            }
        }
        catch (SqliteException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ManicTime] 网站读取失败: {ex.Message}");
        }

        return results;
    }

    private SqliteConnection CreateConnection()
    {
        // Mode=ReadOnly 确保不会意外写入 ManicTime 的数据
        // Pooling=false 避免连接池缓存锁定文件
        return new SqliteConnection($"Data Source={_dbPath};Mode=ReadOnly;Pooling=False;");
    }

    private static bool IsEntertainment(string appName)
    {
        return EntertainmentKeywords.Any(k =>
            appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
