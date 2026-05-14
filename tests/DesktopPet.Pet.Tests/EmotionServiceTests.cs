using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Enums;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class EmotionServiceTests
{
    private readonly EmotionService _service;

    public EmotionServiceTests()
    {
        _service = new EmotionService();
    }

    [Fact]
    public void CurrentEmotion_InitialState_ShouldBeIdle()
    {
        Assert.Equal(EmotionType.Idle, _service.CurrentEmotion);
    }

    [Fact]
    public void SetEmotion_ShouldUpdateEmotion()
    {
        // Act
        _service.SetEmotion(EmotionType.Happy);

        // Assert
        Assert.Equal(EmotionType.Happy, _service.CurrentEmotion);
    }

    [Fact]
    public void SetEmotion_ShouldRaiseEvent()
    {
        // Arrange
        EmotionChangedEventArgs? lastArgs = null;
        _service.EmotionChanged += (s, e) => lastArgs = e;

        // Act
        _service.SetEmotion(EmotionType.Happy);

        // Assert
        Assert.NotNull(lastArgs);
        Assert.Equal(EmotionType.Idle, lastArgs!.OldEmotion);
        Assert.Equal(EmotionType.Happy, lastArgs.NewEmotion);
    }

    [Fact]
    public void SetEmotion_SameEmotion_ShouldNotRaiseEvent()
    {
        // Arrange
        int callCount = 0;
        _service.EmotionChanged += (s, e) => callCount++;

        // Act
        _service.SetEmotion(EmotionType.Idle);

        // Assert
        Assert.Equal(0, callCount);
    }

    [Fact]
    public void UpdateEmotion_WithHighWorkRatio_ShouldBeHappy()
    {
        // Arrange
        var data = new EmotionUpdateData
        {
            WorkRatio = 0.8,
            TotalWorkTime = TimeSpan.FromMinutes(10),
            IdleTime = TimeSpan.Zero,
            Hour = 14
        };

        // Act
        _service.UpdateEmotion(data);

        // Assert
        Assert.Equal(EmotionType.Happy, _service.CurrentEmotion);
    }

    [Fact]
    public void UpdateEmotion_WithLongWorkTime_ShouldBeTired()
    {
        // Arrange
        var data = new EmotionUpdateData
        {
            WorkRatio = 0.5,
            TotalWorkTime = TimeSpan.FromHours(3),
            IdleTime = TimeSpan.Zero,
            Hour = 14
        };

        // Act
        _service.UpdateEmotion(data);

        // Assert
        Assert.Equal(EmotionType.Tired, _service.CurrentEmotion);
    }

    [Fact]
    public void UpdateEmotion_WithHighEntertainment_ShouldBeAngry()
    {
        // Arrange
        var data = new EmotionUpdateData
        {
            WorkRatio = 0.2,
            EntertainmentRatio = 0.8,
            TotalWorkTime = TimeSpan.FromMinutes(10),
            IdleTime = TimeSpan.Zero,
            Hour = 14
        };

        // Act
        _service.UpdateEmotion(data);

        // Assert
        Assert.Equal(EmotionType.Angry, _service.CurrentEmotion);
    }

    [Fact]
    public void UpdateEmotion_WithLongIdleTime_ShouldBeBored()
    {
        // Arrange
        var data = new EmotionUpdateData
        {
            WorkRatio = 0.5,
            TotalWorkTime = TimeSpan.FromMinutes(10),
            IdleTime = TimeSpan.FromMinutes(30),
            Hour = 14
        };

        // Act
        _service.UpdateEmotion(data);

        // Assert
        Assert.Equal(EmotionType.Bored, _service.CurrentEmotion);
    }

    [Fact]
    public void UpdateEmotion_LateNight_ShouldBeSleeping()
    {
        // Arrange
        var data = new EmotionUpdateData
        {
            WorkRatio = 0.5,
            TotalWorkTime = TimeSpan.FromMinutes(10),
            IdleTime = TimeSpan.Zero,
            Hour = 2
        };

        // Act
        _service.UpdateEmotion(data);

        // Assert
        Assert.Equal(EmotionType.Sleeping, _service.CurrentEmotion);
    }
}
