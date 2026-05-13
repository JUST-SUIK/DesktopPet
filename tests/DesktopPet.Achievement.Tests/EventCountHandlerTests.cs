using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;
using Moq;
using Xunit;

namespace DesktopPet.Achievement.Tests;

public class EventCountHandlerTests
{
    private readonly EventCountHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeEventCount()
    {
        Assert.Equal("event_count", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 10 }
        };
        var existing = new AchievementEntity { AchievementId = "test", Progress = 3 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.False(result.Unlocked);
        Assert.Equal(3, result.Progress);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 10 }
        };
        var existing = new AchievementEntity { AchievementId = "test", Progress = 10 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.True(result.Unlocked);
    }

    [Fact]
    public async Task CheckAsync_NoExistingRecord_ShouldReturnProgressZero()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 5 }
        };
        var result = await _handler.CheckAsync(def, null, null!);
        Assert.False(result.Unlocked);
        Assert.Equal(0, result.Progress);
    }
}
