using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：InteractionService TTS 阻塞 + 对话框行为
/// </summary>
public class InteractionBoundaryTests
{
    // ──────────────── TTS 阻塞边界 ────────────────

    [Fact]
    public void HandleSingleClick_DuringTTS_ShouldNotShowDialogue()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        bool dialogueRequested = false;
        service.DialogueRequested += (_, _) => dialogueRequested = true;

        // Simulate TTS speaking
        service.IsTtsSpeaking = () => true;

        service.OnClick(50, 50);

        dialogueRequested.Should().BeFalse();
    }

    [Fact]
    public void HandleSingleClick_NotDuringTTS_ShouldShowDialogue()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        service.LoadDialogues(new Dictionary<string, List<string>>
        {
            ["click"] = new() { "Hello!" }
        });

        bool dialogueRequested = false;
        service.DialogueRequested += (_, _) => dialogueRequested = true;

        service.IsTtsSpeaking = () => false;

        service.OnClick(50, 50);

        dialogueRequested.Should().BeTrue();
    }

    [Fact]
    public void OnDoubleClick_DuringTTS_ShouldNotShowDialogue()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        service.LoadDialogues(new Dictionary<string, List<string>>
        {
            ["double_click"] = new() { "Double!" }
        });

        bool dialogueRequested = false;
        service.DialogueRequested += (_, _) => dialogueRequested = true;

        service.IsTtsSpeaking = () => true;

        service.OnDoubleClick(50, 50);

        dialogueRequested.Should().BeFalse();
    }

    [Fact]
    public void ShowDialogue_DuringTTS_ShouldStillFire()
    {
        // ShowDialogue always fires (system events like reminders need to work during TTS)
        // Only click handlers (HandleSingleClick/OnDoubleClick) block during TTS
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        bool dialogueRequested = false;
        service.DialogueRequested += (_, _) => dialogueRequested = true;

        service.IsTtsSpeaking = () => true;

        service.ShowDialogue("Hello", TimeSpan.FromSeconds(3));

        dialogueRequested.Should().BeTrue();
    }

    // ──────────────── 对话框参数边界 ────────────────

    [Fact]
    public void ShowDialogue_NullDuration_ShouldUseDefault()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        DialogueEventArgs? receivedArgs = null;
        service.DialogueRequested += (_, args) => receivedArgs = args;

        service.ShowDialogue("test", null);

        receivedArgs.Should().NotBeNull();
        receivedArgs!.Duration.Should().Be(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void ShowDialogue_EmptyText_ShouldStillFire()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        bool fired = false;
        service.DialogueRequested += (_, _) => fired = true;

        service.ShowDialogue("", TimeSpan.FromSeconds(1));

        fired.Should().BeTrue();
    }

    [Fact]
    public void ShowDialogue_VeryLongText_ShouldNotCrash()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        var longText = new string('A', 10000);
        var act = () => service.ShowDialogue(longText, TimeSpan.FromSeconds(1));
        act.Should().NotThrow();
    }

    // ──────────────── 点击计数边界 ────────────────

    [Fact]
    public void OnClick_ManyRapidClicks_ShouldNotCrash()
    {
        var animMock = new Mock<IAnimationService>();
        var aiMock = new Mock<IAIService>();
        var eventBusMock = new Mock<IEventBus>();
        var service = new InteractionService(animMock.Object, aiMock.Object, eventBusMock.Object);

        service.LoadDialogues(new Dictionary<string, List<string>>
        {
            ["click"] = new() { "Hello!" }
        });

        service.IsTtsSpeaking = () => false;

        for (int i = 0; i < 100; i++)
        {
            service.OnClick(50, 50);
        }
    }

    // ──────────────── LoadDialogues 边界 ────────────────

    [Fact]
    public void LoadDialogues_EmptyDictionary_ShouldNotCrash()
    {
        var animMock = new Mock<IAnimationService>();
        var service = new InteractionService(animMock.Object);

        service.LoadDialogues(new Dictionary<string, List<string>>());

        service.IsTtsSpeaking = () => false;
        service.OnClick(50, 50); // Should not crash even with no dialogues
    }

    [Fact]
    public void LoadDialogues_Null_ShouldNotCrash()
    {
        var animMock = new Mock<IAnimationService>();
        var service = new InteractionService(animMock.Object);

        var act = () => service.LoadDialogues(null!);
        act.Should().NotThrow();
    }

    [Fact]
    public void LoadDialogues_EmptyCategory_ShouldFallback()
    {
        var animMock = new Mock<IAnimationService>();
        var service = new InteractionService(animMock.Object);

        service.LoadDialogues(new Dictionary<string, List<string>>
        {
            ["click"] = new List<string>() // Empty list
        });

        service.IsTtsSpeaking = () => false;
        service.OnClick(50, 50); // Should fallback to "..."
    }

    // ──────────────── HideDialogue 边界 ────────────────

    [Fact]
    public void HideDialogue_ShouldFireEvent()
    {
        var animMock = new Mock<IAnimationService>();
        var service = new InteractionService(animMock.Object);

        bool fired = false;
        service.DialogueHidden += (_, _) => fired = true;

        service.HideDialogue();

        fired.Should().BeTrue();
    }

    [Fact]
    public void HideDialogue_CalledMultipleTimes_ShouldFireEachTime()
    {
        var animMock = new Mock<IAnimationService>();
        var service = new InteractionService(animMock.Object);

        int count = 0;
        service.DialogueHidden += (_, _) => count++;

        service.HideDialogue();
        service.HideDialogue();
        service.HideDialogue();

        count.Should().Be(3);
    }
}
