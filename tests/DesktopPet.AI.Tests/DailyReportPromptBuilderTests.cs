using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using FluentAssertions;

namespace DesktopPet.AI.Tests;

public class DailyReportPromptBuilderTests
{
    private readonly DailyReportPromptBuilder _builder = new();

    [Fact]
    public void BuildSystemPrompt_ShouldContainOrdisPersonality()
    {
        var prompt = _builder.BuildSystemPrompt();

        prompt.Should().Contain("Ordis");
        prompt.Should().Contain("Cephalon");
        prompt.Should().Contain("Operator");
        prompt.Should().Contain("Ordan Karris");
        prompt.Should().Contain("glitch");
    }

    [Fact]
    public void BuildSystemPrompt_ShouldContainGlitchProbability()
    {
        var prompt = _builder.BuildSystemPrompt();

        prompt.Should().Contain("10%"); // 0.1 → P0 format produces "10%"
    }

    [Fact]
    public void BuildSystemPrompt_ShouldContainSpeakingRules()
    {
        var prompt = _builder.BuildSystemPrompt();

        prompt.Should().Contain("第三人称");
        prompt.Should().Contain("不能说");
        prompt.Should().Contain("破损的");
    }

    [Fact]
    public void BuildUserPrompt_ShouldContainAllDataFields()
    {
        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.FromHours(8.2),
            TimeSpan.FromHours(6.1),
            TimeSpan.FromHours(1.5),
            new List<AppUsageInfo>
            {
                new("VSCode", TimeSpan.FromHours(4.2), "Development"),
                new("Chrome", TimeSpan.FromHours(1.8), "Work")
            },
            new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("8.2");
        prompt.Should().Contain("6.1");
        prompt.Should().Contain("1.5");
        prompt.Should().Contain("VSCode");
        prompt.Should().Contain("Operator");
        prompt.Should().Contain("今日战报");
    }

    [Fact]
    public void BuildUserPrompt_WithEmptyTopApps_ShouldNotThrow()
    {
        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            new List<AppUsageInfo>(),
            new List<WebsiteVisitInfo>());

        var prompt = _builder.BuildUserPrompt(data);

        prompt.Should().Contain("无数据");
    }

    [Fact]
    public void BuildMessages_ShouldReturnTwoMessages()
    {
        var data = new DailyReportData(
            DateTime.Today,
            TimeSpan.FromHours(1),
            TimeSpan.FromHours(1),
            TimeSpan.Zero,
            new List<AppUsageInfo>(),
            new List<WebsiteVisitInfo>());

        var messages = _builder.BuildMessages(data);

        messages.Should().HaveCount(2);
        messages[0].Role.Should().Be("system");
        messages[1].Role.Should().Be("user");
        messages[0].Content.Should().Contain("Ordis");
        messages[1].Content.Should().Contain("Operator");
    }
}
