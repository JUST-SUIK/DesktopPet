using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;
using Xunit;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Achievement.Tests;

public class AchievementServiceTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly Mock<AchievementManager> _mockManager;
    private readonly Mock<IConfiguration> _mockConfig;
    private readonly AchievementService _service;

    public AchievementServiceTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<AchievementEntity>>());
        _mockConfig = new Mock<IConfiguration>();

        _mockConfig.Setup(c => c.Get<string>("Achievement:ConfigPath", It.IsAny<string>()))
            .Returns("nonexistent.json");

        _service = new AchievementService(
            _mockEventBus.Object,
            _mockManager.Object,
            _mockConfig.Object);
    }

    [Fact]
    public void Start_ShouldNotThrow()
    {
        var exception = Record.Exception(() => _service.Start());
        Assert.Null(exception);
    }

    [Fact]
    public void Start_ShouldSubscribeToEvents()
    {
        _service.Start();
        _mockEventBus.Verify(
            e => e.Subscribe<ChatSentEvent>(It.IsAny<Action<ChatSentEvent>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void Stop_ShouldNotThrow()
    {
        _service.Start();
        var exception = Record.Exception(() => _service.Stop());
        Assert.Null(exception);
    }

    [Fact]
    public async Task GetAchievementViewModelsAsync_NoDefinitions_ShouldReturnEmpty()
    {
        _service.Start();
        var result = await _service.GetAchievementViewModelsAsync();
        Assert.Empty(result);
    }

    [Fact]
    public void CanShowPopup_ShouldReturnTrue()
    {
        Assert.True(_service.CanShowPopup());
    }
}
