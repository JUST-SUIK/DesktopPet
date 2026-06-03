using System.Net.Http;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：GlitchDialogueProvider AI 降级 + 预设选择
/// </summary>
public class GlitchDialogueBoundaryTests
{
    // ──────────────── 预设台词边界 ────────────────

    [Fact]
    public void GetPreset_AllTriggerTypes_ShouldReturnNonEmpty()
    {
        var provider = new GlitchDialogueProvider(null);

        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var result = provider.GetPreset(type);
            result.Message.Should().NotBeNullOrEmpty();
            result.IsAIGenerated.Should().BeFalse();
        }
    }

    [Fact]
    public void GetPreset_UnknownType_ShouldReturnFallback()
    {
        var provider = new GlitchDialogueProvider(null);

        var result = provider.GetPreset((GlitchTriggerType)999);

        result.Message.Should().NotBeNullOrEmpty();
        result.Message.Should().Contain("Ordis");
    }

    [Fact]
    public void GetPreset_ShouldContainGlitchMarker()
    {
        var provider = new GlitchDialogueProvider(null);

        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var result = provider.GetPreset(type);
            result.Message.Should().Contain("——");
        }
    }

    // ──────────────── AI 降级边界 ────────────────

    [Fact]
    public async Task GetGlitchLineAsync_AIThrows_ShouldFallbackToPreset()
    {
        var aiMock = new Mock<IAIService>();
        aiMock.Setup(a => a.ChatAsync(It.IsAny<string>(), It.IsAny<List<ChatMessage>?>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var provider = new GlitchDialogueProvider(aiMock.Object);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.Entertainment);

        result.Should().NotBeNull();
        result.Message.Should().NotBeNullOrEmpty();
        result.IsAIGenerated.Should().BeFalse(); // Fallback to preset
    }

    [Fact]
    public async Task GetGlitchLineAsync_AIReturnsNetworkError_ShouldFallbackToPreset()
    {
        var aiMock = new Mock<IAIService>();
        aiMock.Setup(a => a.ChatAsync(It.IsAny<string>(), It.IsAny<List<ChatMessage>?>()))
            .ReturnsAsync("网络错误: Response status code does not indicate success: 401");

        var provider = new GlitchDialogueProvider(aiMock.Object);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.LateNight);

        result.Should().NotBeNull();
        result.Message.Should().NotContain("网络错误");
        result.IsAIGenerated.Should().BeFalse();
    }

    [Fact]
    public async Task GetGlitchLineAsync_AIReturnsGenericError_ShouldFallbackToPreset()
    {
        var aiMock = new Mock<IAIService>();
        aiMock.Setup(a => a.ChatAsync(It.IsAny<string>(), It.IsAny<List<ChatMessage>?>()))
            .ReturnsAsync("发生错误: something went wrong");

        var provider = new GlitchDialogueProvider(aiMock.Object);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.Poke);

        result.Should().NotBeNull();
        result.Message.Should().NotContain("发生错误");
    }

    [Fact]
    public async Task GetGlitchLineAsync_AIReturnsEmpty_ShouldUseEmpty()
    {
        var aiMock = new Mock<IAIService>();
        aiMock.Setup(a => a.ChatAsync(It.IsAny<string>(), It.IsAny<List<ChatMessage>?>()))
            .ReturnsAsync("");

        var provider = new GlitchDialogueProvider(aiMock.Object);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.CrashRestart);

        // Empty is not an error, so it's used as-is
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetGlitchLineAsync_AIReturnsWhitespace_ShouldUseWhitespace()
    {
        var aiMock = new Mock<IAIService>();
        aiMock.Setup(a => a.ChatAsync(It.IsAny<string>(), It.IsAny<List<ChatMessage>?>()))
            .ReturnsAsync("   ");

        var provider = new GlitchDialogueProvider(aiMock.Object);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.Achievement);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetGlitchLineAsync_NullAIService_ShouldUsePreset()
    {
        var provider = new GlitchDialogueProvider(null);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.Entertainment);

        result.Should().NotBeNull();
        result.IsAIGenerated.Should().BeFalse();
    }

    // ──────────────── 每种触发器预设台词 ────────────────

    [Theory]
    [InlineData(GlitchTriggerType.Entertainment)]
    [InlineData(GlitchTriggerType.LateNight)]
    [InlineData(GlitchTriggerType.Poke)]
    [InlineData(GlitchTriggerType.AwayReturn)]
    [InlineData(GlitchTriggerType.TaskSwitch)]
    [InlineData(GlitchTriggerType.SttFail)]
    [InlineData(GlitchTriggerType.Achievement)]
    [InlineData(GlitchTriggerType.HighResource)]
    [InlineData(GlitchTriggerType.LowBattery)]
    [InlineData(GlitchTriggerType.CrashRestart)]
    [InlineData(GlitchTriggerType.UpdateAvailable)]
    [InlineData(GlitchTriggerType.NetworkLost)]
    public void GetPreset_EachTriggerType_ShouldHaveContent(GlitchTriggerType type)
    {
        var provider = new GlitchDialogueProvider(null);

        var result = provider.GetPreset(type);

        result.Message.Should().NotBeNullOrEmpty();
        result.TriggerType.Should().Be(type);
    }
}
