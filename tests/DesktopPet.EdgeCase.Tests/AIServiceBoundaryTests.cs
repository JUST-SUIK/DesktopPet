using System.Net.Http;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：MiMoAIService 网络错误 + 参数边界
/// </summary>
public class AIServiceBoundaryTests
{
    // ──────────────── 构造边界 ────────────────

    [Fact]
    public void Constructor_EmptyApiKey_ShouldNotThrow()
    {
        var act = () => new MiMoAIService("", "https://example.com/v1", "model");
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_NullBaseUrl_ShouldUseDefault()
    {
        var service = new MiMoAIService("key", null, "model");
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_EmptyModel_ShouldNotThrow()
    {
        var act = () => new MiMoAIService("key", "https://example.com/v1", "");
        act.Should().NotThrow();
    }

    // ──────────────── ChatAsync 边界 ────────────────

    [Fact]
    public async Task ChatAsync_EmptyMessage_ShouldReturnResponse()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var result = await service.ChatAsync("", null);

        // Should return error message, not crash
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatAsync_VeryLongMessage_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var longMessage = new string('A', 100000);
        var result = await service.ChatAsync(longMessage, null);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatAsync_NullHistory_ShouldNotThrow()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var result = await service.ChatAsync("hello", null);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatAsync_EmptyHistory_ShouldNotThrow()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var result = await service.ChatAsync("hello", new List<ChatMessage>());

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatAsync_LargeHistory_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var history = Enumerable.Range(0, 100)
            .Select(i => new ChatMessage("user", $"message {i}", DateTime.Now))
            .ToList();

        var result = await service.ChatAsync("hello", history);

        result.Should().NotBeNull();
    }

    // ──────────────── ChatWithPromptAsync 边界 ────────────────

    [Fact]
    public async Task ChatWithPromptAsync_EmptyPrompts_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var result = await service.ChatWithPromptAsync("", "");

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatWithPromptAsync_VeryLongSystemPrompt_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var longPrompt = new string('A', 50000);
        var result = await service.ChatWithPromptAsync(longPrompt, "hello");

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task ChatAsync_InvalidUrl_ShouldReturnError()
    {
        var service = new MiMoAIService("key", "https://this-domain-does-not-exist-12345.com/v1", "model");

        var result = await service.ChatAsync("hello", null);

        result.Should().Contain("错误");
    }

    [Fact]
    public async Task ChatAsync_NullApiKey_ShouldReturnError()
    {
        var service = new MiMoAIService(null!, "https://httpbin.org/status/401", "model");

        var result = await service.ChatAsync("hello", null);

        result.Should().NotBeNull();
    }

    // ──────────────── GenerateDailyReportAsync 边界 ────────────────

    [Fact]
    public async Task GenerateDailyReportAsync_EmptyData_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            new List<AppUsageInfo>(),
            new List<WebsiteVisitInfo>());

        var result = await service.GenerateDailyReportAsync(data);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GenerateDailyReportAsync_MaxValues_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.FromHours(24),
            TimeSpan.FromHours(24),
            TimeSpan.FromHours(24),
            Enumerable.Range(0, 100).Select(i => new AppUsageInfo($"App{i}", TimeSpan.FromHours(1), "Work")).ToList(),
            new List<WebsiteVisitInfo>());

        var result = await service.GenerateDailyReportAsync(data);

        result.Should().NotBeNull();
    }

    // ──────────────── AnalyzeBehaviorAsync 边界 ────────────────

    [Fact]
    public async Task AnalyzeBehaviorAsync_ZeroValues_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var behavior = new UserBehavior(
            0, TimeSpan.Zero, TimeSpan.Zero, 0, 0, DateTime.Now);

        var result = await service.AnalyzeBehaviorAsync(behavior);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AnalyzeBehaviorAsync_MaxValues_ShouldNotCrash()
    {
        var service = new MiMoAIService("fake-key", "https://httpbin.org/status/404", "model");

        var behavior = new UserBehavior(
            int.MaxValue, TimeSpan.FromHours(1000), TimeSpan.FromHours(500),
            999.9, 999.9, DateTime.MinValue);

        var result = await service.AnalyzeBehaviorAsync(behavior);

        result.Should().NotBeNull();
    }
}
