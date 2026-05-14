using DesktopPet.Core.Data;
using DesktopPet.Shared.Models;
using Xunit;

namespace DesktopPet.Core.Tests;

public class DatabaseContextTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DatabaseContext _context;

    public DatabaseContextTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.db");
        _context = new DatabaseContext($"Data Source={_dbPath}");
    }

    [Fact]
    public void EnsureCreated_ShouldCreateDatabase()
    {
        // Act
        var result = _context.Database.EnsureCreated();

        // Assert
        Assert.True(File.Exists(_dbPath));
    }

    [Fact]
    public void AppUsages_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var appUsages = _context.AppUsages.ToList();

        // Assert
        Assert.NotNull(appUsages);
    }

    [Fact]
    public void WebsiteVisits_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var websiteVisits = _context.WebsiteVisits.ToList();

        // Assert
        Assert.NotNull(websiteVisits);
    }

    [Fact]
    public void UserAways_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var userAways = _context.UserAways.ToList();

        // Assert
        Assert.NotNull(userAways);
    }

    [Fact]
    public void EmotionLogs_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var emotionLogs = _context.EmotionLogs.ToList();

        // Assert
        Assert.NotNull(emotionLogs);
    }

    [Fact]
    public void DailyReports_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var dailyReports = _context.DailyReports.ToList();

        // Assert
        Assert.NotNull(dailyReports);
    }

    [Fact]
    public void ChatHistories_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var chatHistories = _context.ChatHistories.ToList();

        // Assert
        Assert.NotNull(chatHistories);
    }

    [Fact]
    public void Achievements_ShouldBeQueryable()
    {
        // Arrange
        _context.Database.EnsureCreated();

        // Act
        var achievements = _context.Achievements.ToList();

        // Assert
        Assert.NotNull(achievements);
    }

    [Fact]
    public void AddAppUsage_ShouldPersist()
    {
        // Arrange
        _context.Database.EnsureCreated();
        var appUsage = new AppUsage
        {
            AppName = "TestApp",
            StartTime = DateTime.Now,
            Category = Shared.Enums.AppCategory.Work
        };

        // Act
        _context.AppUsages.Add(appUsage);
        _context.SaveChanges();

        // Assert
        var saved = _context.AppUsages.FirstOrDefault(a => a.AppName == "TestApp");
        Assert.NotNull(saved);
        Assert.Equal("TestApp", saved.AppName);
    }

    [Fact]
    public void AddDailyReport_ShouldEnforceUniqueDate()
    {
        // Arrange
        _context.Database.EnsureCreated();
        var report1 = new DailyReport
        {
            ReportDate = DateTime.Today,
            TotalScreenTimeSeconds = 3600
        };
        var report2 = new DailyReport
        {
            ReportDate = DateTime.Today,
            TotalScreenTimeSeconds = 7200
        };

        // Act
        _context.DailyReports.Add(report1);
        _context.SaveChanges();

        _context.DailyReports.Add(report2);
        var exception = Record.Exception(() => _context.SaveChanges());

        // Assert
        Assert.NotNull(exception);
    }

    public void Dispose()
    {
        _context.Dispose();
        try
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
        catch (IOException)
        {
            // 文件可能仍被占用，忽略
        }
    }
}
