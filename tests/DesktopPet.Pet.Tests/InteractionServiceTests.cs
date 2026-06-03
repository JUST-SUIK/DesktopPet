using DesktopPet.Modules.DesktopPet.Pet.Services;
using Moq;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class InteractionServiceTests
{
    private readonly Mock<IAnimationService> _mockAnimationService;
    private readonly InteractionService _service;

    public InteractionServiceTests()
    {
        _mockAnimationService = new Mock<IAnimationService>();
        _service = new InteractionService(_mockAnimationService.Object);
    }

    [Fact]
    public void ShowDialogue_ShouldRaiseEvent()
    {
        // Arrange
        DialogueEventArgs? lastArgs = null;
        _service.DialogueRequested += (s, e) => lastArgs = e;

        // Act
        _service.ShowDialogue("测试对话");

        // Assert
        Assert.NotNull(lastArgs);
        Assert.Equal("测试对话", lastArgs!.Text);
    }

    [Fact]
    public void HideDialogue_ShouldRaiseEvent()
    {
        // Arrange
        bool eventRaised = false;
        _service.DialogueHidden += (s, e) => eventRaised = true;
        _service.ShowDialogue("测试");

        // Act
        _service.HideDialogue();

        // Assert
        Assert.True(eventRaised);
    }

    [Fact]
    public void OnClick_ShouldPlayWaveAnimation()
    {
        // Act
        _service.OnClick(0, 0);

        // Assert
        _mockAnimationService.Verify(s => s.PlayAnimation("wave"), Times.Once);
    }

    [Fact]
    public void OnDoubleClick_ShouldShowDialogue()
    {
        // Arrange
        DialogueEventArgs? lastArgs = null;
        _service.DialogueRequested += (s, e) => lastArgs = e;
        _service.OnClick(0, 0);
        Thread.Sleep(100);

        // Act — second click within 300ms triggers double-click
        _service.OnClick(0, 0);

        // Assert — double-click shows character dialogue, doesn't play an animation
        Assert.NotNull(lastArgs);
        Assert.NotEmpty(lastArgs!.Text);
    }

    [Fact]
    public void OnDragStart_ShouldPlayDraggedAnimation()
    {
        // Act
        _service.OnDragStart(0, 0);

        // Assert
        _mockAnimationService.Verify(s => s.PlayAnimation("dragged"), Times.Once);
    }

    [Fact]
    public void OnDragEnd_ShouldPlayIdleAnimation()
    {
        // Act
        _service.OnDragEnd();

        // Assert
        _mockAnimationService.Verify(s => s.PlayAnimation("idle"), Times.Once);
    }

    [Fact]
    public void LoadDialogues_ShouldLoadDialogues()
    {
        // Arrange
        var dialogues = new Dictionary<string, List<string>>
        {
            ["idle"] = new() { "对话1", "对话2" }
        };

        // Act & Assert
        var exception = Record.Exception(() => _service.LoadDialogues(dialogues));
        Assert.Null(exception);
    }
}
