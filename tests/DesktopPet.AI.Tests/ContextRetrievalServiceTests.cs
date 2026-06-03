using System.Linq.Expressions;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;

namespace DesktopPet.AI.Tests;

public class ContextRetrievalServiceTests
{
    private readonly Mock<IRepository<AppUsage>> _appUsageRepoMock = new();
    private readonly Mock<IInputMonitor> _inputMonitorMock = new();
    private readonly Mock<IAwayDetector> _awayDetectorMock = new();
    private readonly Mock<IConfiguration> _configMock = new();
    private readonly ContextRetrievalService _service;

    public ContextRetrievalServiceTests()
    {
        _service = new ContextRetrievalService(
            _appUsageRepoMock.Object,
            _inputMonitorMock.Object,
            _awayDetectorMock.Object,
            _configMock.Object);
    }

    [Fact]
    public async Task BuildContextAsync_WithNoAppData_ShouldReturnEmptySummary()
    {
        _appUsageRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppUsage, bool>>>()))
            .ReturnsAsync(new List<AppUsage>());

        _inputMonitorMock.Setup(m => m.GetKeyPressRate()).Returns(0);

        var context = await _service.BuildContextAsync();

        context.RecentApps.Should().Be("无应用使用记录");
        context.TodayScreenTime.Should().Contain("0");
        context.CurrentTime.Should().NotBeNullOrEmpty();
        context.InputActivity.Should().Contain("次/秒");
    }

    [Fact]
    public async Task BuildContextAsync_WithNormalData_ShouldReturnCorrectSummary()
    {
        var apps = new List<AppUsage>
        {
            new() { AppName = "VSCode", DurationSeconds = 5400, StartTime = DateTime.Now.AddHours(-1) },
            new() { AppName = "Chrome", DurationSeconds = 1800, StartTime = DateTime.Now.AddMinutes(-30) }
        };

        _appUsageRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppUsage, bool>>>()))
            .ReturnsAsync(apps);

        _inputMonitorMock.Setup(m => m.GetKeyPressRate()).Returns(2.5);

        var context = await _service.BuildContextAsync();

        context.RecentApps.Should().Contain("VSCode");
        context.RecentApps.Should().Contain("Chrome");
        context.InputActivity.Should().Be("2.5 次/秒");
        context.CurrentTime.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task BuildContextAsync_ShouldTruncateToTop5Apps()
    {
        var apps = Enumerable.Range(1, 10).Select(i => new AppUsage
        {
            AppName = $"App{i}",
            DurationSeconds = 100 * i,
            StartTime = DateTime.Now.AddMinutes(-i)
        }).ToList();

        _appUsageRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppUsage, bool>>>()))
            .ReturnsAsync(apps);

        _inputMonitorMock.Setup(m => m.GetKeyPressRate()).Returns(1.0);

        var context = await _service.BuildContextAsync();

        // Should only contain top 5
        var appNames = context.RecentApps.Split(", ");
        appNames.Length.Should().BeLessThanOrEqualTo(5);
    }

    [Fact]
    public async Task BuildContextAsync_ShouldFormatHoursCorrectly()
    {
        var apps = new List<AppUsage>
        {
            new() { AppName = "VSCode", DurationSeconds = 7200, StartTime = DateTime.Now.AddHours(-2) }
        };

        _appUsageRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppUsage, bool>>>()))
            .ReturnsAsync(apps);

        _inputMonitorMock.Setup(m => m.GetKeyPressRate()).Returns(0);

        var context = await _service.BuildContextAsync();

        context.RecentApps.Should().Contain("2.0h");
    }
}
