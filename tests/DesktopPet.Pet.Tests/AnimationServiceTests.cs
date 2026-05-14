using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class AnimationServiceTests
{
    private readonly AnimationService _service;

    public AnimationServiceTests()
    {
        _service = new AnimationService();
    }

    [Fact]
    public void CurrentAnimation_InitialState_ShouldBeNull()
    {
        Assert.Null(_service.CurrentAnimation);
    }

    [Fact]
    public void IsPlaying_InitialState_ShouldBeFalse()
    {
        Assert.False(_service.IsPlaying);
    }

    [Fact]
    public void CurrentFrame_InitialState_ShouldBeZero()
    {
        Assert.Equal(0, _service.CurrentFrame);
    }

    [Fact]
    public void PlayAnimation_WithValidAnimation_ShouldStartPlaying()
    {
        // Arrange
        var animations = CreateTestAnimations();
        _service.LoadAnimations(animations);

        // Act
        _service.PlayAnimation("idle");

        // Assert
        Assert.True(_service.IsPlaying);
        Assert.Equal("idle", _service.CurrentAnimation);
    }

    [Fact]
    public void PlayAnimation_WithInvalidAnimation_ShouldNotStart()
    {
        // Act
        _service.PlayAnimation("nonexistent");

        // Assert
        Assert.False(_service.IsPlaying);
    }

    [Fact]
    public void StopAnimation_ShouldStopPlaying()
    {
        // Arrange
        var animations = CreateTestAnimations();
        _service.LoadAnimations(animations);
        _service.PlayAnimation("idle");

        // Act
        _service.StopAnimation();

        // Assert
        Assert.False(_service.IsPlaying);
        Assert.Null(_service.CurrentAnimation);
    }

    [Fact]
    public void PauseAnimation_ShouldPause()
    {
        // Arrange
        var animations = CreateTestAnimations();
        _service.LoadAnimations(animations);
        _service.PlayAnimation("idle");

        // Act
        _service.PauseAnimation();

        // Assert
        Assert.False(_service.IsPlaying);
    }

    [Fact]
    public void ResumeAnimation_ShouldResume()
    {
        // Arrange
        var animations = CreateTestAnimations();
        _service.LoadAnimations(animations);
        _service.PlayAnimation("idle");
        _service.PauseAnimation();

        // Act
        _service.ResumeAnimation();

        // Assert
        Assert.True(_service.IsPlaying);
    }

    [Fact]
    public void FrameChanged_ShouldBeRaised()
    {
        // Arrange
        var animations = CreateTestAnimations();
        _service.LoadAnimations(animations);
        AnimationFrameChangedEventArgs? lastArgs = null;
        _service.FrameChanged += (s, e) => lastArgs = e;

        // Act
        _service.PlayAnimation("idle");

        // Assert
        Assert.NotNull(lastArgs);
        Assert.Equal("idle", lastArgs!.AnimationName);
    }

    private Dictionary<string, PetAnimation> CreateTestAnimations()
    {
        return new Dictionary<string, PetAnimation>
        {
            ["idle"] = new()
            {
                Id = "idle",
                Name = "待机",
                FrameDuration = TimeSpan.FromMilliseconds(100),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = "idle_01.png" },
                    new() { SpritePath = "idle_02.png" }
                }
            },
            ["wave"] = new()
            {
                Id = "wave",
                Name = "挥手",
                FrameDuration = TimeSpan.FromMilliseconds(100),
                IsLooping = false,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = "wave_01.png" },
                    new() { SpritePath = "wave_02.png" }
                }
            }
        };
    }
}
