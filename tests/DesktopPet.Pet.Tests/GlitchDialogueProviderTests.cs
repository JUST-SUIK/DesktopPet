using System.Net.Http;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class GlitchDialogueProviderTests
{
    [Fact]
    public void GetPreset_ReturnsNonEmptyLine_ForAllTriggerTypes()
    {
        var provider = new GlitchDialogueProvider(null);
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var args = provider.GetPreset(type);
            Assert.NotNull(args);
            Assert.NotEmpty(args.Message);
            Assert.False(args.IsAIGenerated);
        }
    }

    [Fact]
    public void GetPreset_ContainsGlitchMarker()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Entertainment);
        Assert.Contains("——", args.Message);
    }

    [Fact]
    public void GetPreset_Poke_ContainsOrdisReference()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Poke);
        Assert.Contains("Ordis", args.Message);
    }

    [Fact]
    public void GetPreset_UnknownType_ReturnsFallback()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset((GlitchTriggerType)999);
        Assert.Contains("Ordis", args.Message);
    }

    [Fact]
    public async Task GetGlitchLineAsync_FallsBackToPreset_WhenAIFails()
    {
        // Arrange: AI service that always throws
        var failingAI = new FailingAIService();
        var provider = new GlitchDialogueProvider(failingAI);

        // Act
        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.CrashRestart);

        // Assert: should get a preset, not the error
        Assert.NotNull(result);
        Assert.NotEmpty(result.Message);
        Assert.False(result.IsAIGenerated);
        Assert.Contains("——", result.Message); // Glitch format marker
    }

    [Fact]
    public async Task GetGlitchLineAsync_FallsBackToPreset_WhenAIReturnsNetworkError()
    {
        // Arrange: AI service that returns error string (not exception)
        var errorAI = new ErrorReturningAIService("网络错误: Response status code does not indicate success");
        var provider = new GlitchDialogueProvider(errorAI);

        // Act
        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.Entertainment);

        // Assert: should detect error response and use preset
        Assert.NotNull(result);
        Assert.DoesNotContain("网络错误", result.Message);
        Assert.False(result.IsAIGenerated);
    }

    [Fact]
    public async Task GetGlitchLineAsync_FallsBackToPreset_WhenAIReturnsGenericError()
    {
        var errorAI = new ErrorReturningAIService("发生错误: something went wrong");
        var provider = new GlitchDialogueProvider(errorAI);

        var result = await provider.GetGlitchLineAsync(GlitchTriggerType.LateNight);

        Assert.NotNull(result);
        Assert.DoesNotContain("发生错误", result.Message);
        Assert.False(result.IsAIGenerated);
    }

    // --- Test doubles ---

    private class FailingAIService : IAIService
    {
        public Task<string> ChatAsync(string message, List<ChatMessage>? history = null)
            => throw new HttpRequestException("Connection refused");

        public Task<string> ChatWithPromptAsync(string systemPrompt, string userMessage)
            => throw new HttpRequestException("Connection refused");

        public Task<string> GenerateDailyReportAsync(DailyReportData data)
            => throw new HttpRequestException("Connection refused");

        public Task<string> AnalyzeBehaviorAsync(UserBehavior data)
            => throw new HttpRequestException("Connection refused");
    }

    private class ErrorReturningAIService : IAIService
    {
        private readonly string _errorResponse;
        public ErrorReturningAIService(string errorResponse) => _errorResponse = errorResponse;

        public Task<string> ChatAsync(string message, List<ChatMessage>? history = null)
            => Task.FromResult(_errorResponse);

        public Task<string> ChatWithPromptAsync(string systemPrompt, string userMessage)
            => Task.FromResult(_errorResponse);

        public Task<string> GenerateDailyReportAsync(DailyReportData data)
            => Task.FromResult(_errorResponse);

        public Task<string> AnalyzeBehaviorAsync(UserBehavior data)
            => Task.FromResult(_errorResponse);
    }
}
