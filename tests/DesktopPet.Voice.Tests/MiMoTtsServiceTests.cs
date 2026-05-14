using DesktopPet.Modules.DesktopPet.Voice.Services;
using Xunit;

namespace DesktopPet.Voice.Tests;

public class MiMoTtsServiceTests
{
    [Fact]
    public void Constructor_WithValidConfig_ShouldCreateService()
    {
        var service = new MiMoTtsService("sk-test-key", "https://api.xiaomimimo.com/v1", timeoutSeconds: 5);
        Assert.NotNull(service);
        Assert.True(service.IsAvailable);
    }

    [Fact]
    public void Constructor_WithEmptyApiKey_ShouldSetUnavailable()
    {
        var service = new MiMoTtsService("", "https://api.xiaomimimo.com/v1");
        Assert.False(service.IsAvailable);
    }

    [Fact]
    public void Constructor_WithWhitespaceApiKey_ShouldSetUnavailable()
    {
        var service = new MiMoTtsService("   ", "https://api.xiaomimimo.com/v1");
        Assert.False(service.IsAvailable);
    }

    [Fact]
    public async Task SynthesizeAsync_WhenUnavailable_ShouldReturnNull()
    {
        var service = new MiMoTtsService("", "https://api.xiaomimimo.com/v1");
        var result = await service.SynthesizeAsync("test", "prompt");
        Assert.Null(result);
    }
}
