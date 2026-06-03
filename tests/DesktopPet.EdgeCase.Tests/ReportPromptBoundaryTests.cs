using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：DailyReportPromptBuilder 数据边界
/// </summary>
public class ReportPromptBoundaryTests
{
    private readonly DailyReportPromptBuilder _builder = new();

    // ──────────────── System Prompt 边界 ────────────────

    [Fact]
    public void BuildSystemPrompt_ShouldContainOrdisPersonality()
    {
        var prompt = _builder.BuildSystemPrompt();

        prompt.Should().Contain("Ordis");
        prompt.Should().Contain("Operator");
        prompt.Should().Contain("Cephalon");
    }

    [Fact]
    public void BuildSystemPrompt_ShouldContainGlitchChance()
    {
        var prompt = _builder.BuildSystemPrompt();

        prompt.Should().Contain("10%"); // 0.1 -> P0 format
    }

    // ──────────────── User Prompt 数据边界 ────────────────

    [Fact]
    public void BuildUserPrompt_AllZero_ShouldNotCrash()
    {
        var data = new DailyReportData(
            DateTime.Today, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
            new List<AppUsageInfo>(), new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("0.0");
        prompt.Should().Contain("无数据");
    }

    [Fact]
    public void BuildUserPrompt_MaxValues_ShouldNotCrash()
    {
        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.FromHours(24),
            TimeSpan.FromHours(24),
            TimeSpan.FromHours(24),
            Enumerable.Range(0, 50).Select(i => new AppUsageInfo($"App{i}", TimeSpan.FromHours(1), "Work")).ToList(),
            new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("24.0");
    }

    [Fact]
    public void BuildUserPrompt_NegativeTimeSpan_ShouldNotCrash()
    {
        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.FromHours(-1),
            TimeSpan.FromHours(-1),
            TimeSpan.FromHours(-1),
            new List<AppUsageInfo>(),
            new List<WebsiteVisitInfo>());

        var act = () => _builder.BuildUserPrompt(data);
        act.Should().NotThrow();
    }

    [Fact]
    public void BuildUserPrompt_EmptyTopApps_ShouldShowNoData()
    {
        var data = new DailyReportData(
            DateTime.Today, TimeSpan.FromHours(8), TimeSpan.FromHours(6), TimeSpan.FromHours(2),
            new List<AppUsageInfo>(), new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("无数据");
    }

    [Fact]
    public void BuildUserPrompt_ManyApps_ShouldTruncateTo5()
    {
        var apps = Enumerable.Range(0, 20)
            .Select(i => new AppUsageInfo($"App{i}", TimeSpan.FromMinutes(i), "Work"))
            .ToList();

        var data = new DailyReportData(
            DateTime.Today, TimeSpan.FromHours(8), TimeSpan.FromHours(6), TimeSpan.FromHours(2),
            apps, new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        // Should only contain top 5
        prompt.Should().Contain("App0");
        prompt.Should().Contain("App4");
        prompt.Should().NotContain("App19");
    }

    [Fact]
    public void BuildUserPrompt_SpecialCharacters_ShouldPreserve()
    {
        var apps = new List<AppUsageInfo>
        {
            new("🎉 游戏时间！", TimeSpan.FromHours(1), "Entertainment"),
            new("VS Code — 开发", TimeSpan.FromHours(2), "Work")
        };

        var data = new DailyReportData(
            DateTime.Today, TimeSpan.FromHours(3), TimeSpan.FromHours(2), TimeSpan.FromHours(1),
            apps, new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("🎉");
        prompt.Should().Contain("VS Code");
    }

    // ──────────────── BuildMessages 边界 ────────────────

    [Fact]
    public void BuildMessages_ShouldReturn2Messages()
    {
        var data = new DailyReportData(
            DateTime.Today, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
            new List<AppUsageInfo>(), new List<WebsiteVisitInfo>());

        var messages = _builder.BuildMessages(data);

        messages.Should().HaveCount(2);
        messages[0].Role.Should().Be("system");
        messages[1].Role.Should().Be("user");
    }

    [Fact]
    public void BuildMessages_SystemShouldContainPersonality()
    {
        var data = new DailyReportData(
            DateTime.Today, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
            new List<AppUsageInfo>(), new List<WebsiteVisitInfo>());

        var messages = _builder.BuildMessages(data);

        messages[0].Content.Should().Contain("Ordis");
        messages[1].Content.Should().Contain("今日数据");
    }
}
