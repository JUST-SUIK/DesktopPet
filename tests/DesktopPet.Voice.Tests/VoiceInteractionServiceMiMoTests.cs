using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.Voice.Services;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using Moq;
using Xunit;

namespace DesktopPet.Voice.Tests;

public class VoiceInteractionServiceMiMoTests
{
    [Fact]
    public async Task SpeakAsync_WithMimoTtsEnabled_ShouldCallMimoFirst()
    {
        var mimoMock = new Mock<IMiMoTtsService>();
        var ttsMock = new Mock<ITTSService>();
        var sttMock = new Mock<ISTTService>();
        var configMock = new Mock<IConfiguration>();

        mimoMock.Setup(m => m.IsAvailable).Returns(true);
        mimoMock.Setup(m => m.SynthesizeAsync("测试", It.IsAny<string>()))
            .ReturnsAsync(new byte[] { 1, 2, 3 });

        configMock.Setup(c => c.Get<VoiceConfig>("Voice")).Returns(new VoiceConfig
        {
            MimoTtsEnabled = true,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(
            ttsMock.Object, sttMock.Object, configMock.Object,
            null, null, mimoMock.Object);

        await service.SpeakAsync("测试");

        mimoMock.Verify(m => m.SynthesizeAsync("测试", It.IsAny<string>()), Times.Once);
        ttsMock.Verify(t => t.SpeakAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task SpeakAsync_WhenMimoReturnsNull_ShouldFallbackToWindowsTts()
    {
        var mimoMock = new Mock<IMiMoTtsService>();
        var ttsMock = new Mock<ITTSService>();
        var sttMock = new Mock<ISTTService>();
        var configMock = new Mock<IConfiguration>();

        mimoMock.Setup(m => m.IsAvailable).Returns(true);
        mimoMock.Setup(m => m.SynthesizeAsync("测试", It.IsAny<string>()))
            .ReturnsAsync((byte[]?)null);

        configMock.Setup(c => c.Get<VoiceConfig>("Voice")).Returns(new VoiceConfig
        {
            MimoTtsEnabled = true,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(
            ttsMock.Object, sttMock.Object, configMock.Object,
            null, null, mimoMock.Object);

        await service.SpeakAsync("测试");

        ttsMock.Verify(t => t.SpeakAsync("测试"), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenMimoTtsDisabled_ShouldUseWindowsTtsDirectly()
    {
        var mimoMock = new Mock<IMiMoTtsService>();
        var ttsMock = new Mock<ITTSService>();
        var sttMock = new Mock<ISTTService>();
        var configMock = new Mock<IConfiguration>();

        configMock.Setup(c => c.Get<VoiceConfig>("Voice")).Returns(new VoiceConfig
        {
            MimoTtsEnabled = false,
            TtsEnabled = true,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(
            ttsMock.Object, sttMock.Object, configMock.Object,
            null, null, mimoMock.Object);

        await service.SpeakAsync("测试");

        mimoMock.Verify(m => m.SynthesizeAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        ttsMock.Verify(t => t.SpeakAsync("测试"), Times.Once);
    }

    [Fact]
    public void SetOrdisVoiceMode_ShouldUpdateCurrentMode()
    {
        var ttsMock = new Mock<ITTSService>();
        var sttMock = new Mock<ISTTService>();
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c.Get<VoiceConfig>("Voice")).Returns(new VoiceConfig());

        var service = new VoiceInteractionService(
            ttsMock.Object, sttMock.Object, configMock.Object);

        service.SetOrdisVoiceMode(OrdisVoiceMode.Glitch);
        Assert.Equal(OrdisVoiceMode.Glitch, service.CurrentVoiceMode);

        service.SetOrdisVoiceMode(OrdisVoiceMode.Vitruvian);
        Assert.Equal(OrdisVoiceMode.Vitruvian, service.CurrentVoiceMode);
    }

    [Fact]
    public async Task SpeakAsync_WhenTtsDisabled_ShouldNotCallAnyTts()
    {
        var mimoMock = new Mock<IMiMoTtsService>();
        var ttsMock = new Mock<ITTSService>();
        var sttMock = new Mock<ISTTService>();
        var configMock = new Mock<IConfiguration>();

        configMock.Setup(c => c.Get<VoiceConfig>("Voice")).Returns(new VoiceConfig
        {
            MimoTtsEnabled = true,
            TtsEnabled = false,
            AutoSpeakResponse = false
        });

        var service = new VoiceInteractionService(
            ttsMock.Object, sttMock.Object, configMock.Object,
            null, null, mimoMock.Object);

        await service.SpeakAsync("测试");

        mimoMock.Verify(m => m.SynthesizeAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        ttsMock.Verify(t => t.SpeakAsync(It.IsAny<string>()), Times.Never);
    }
}
