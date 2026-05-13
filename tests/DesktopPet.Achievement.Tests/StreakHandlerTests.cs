using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;
using Xunit;

namespace DesktopPet.Achievement.Tests;

public class StreakHandlerTests
{
    private readonly StreakHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeStreak()
    {
        Assert.Equal("streak", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "health_3d",
            Condition = new ConditionDef { Type = "streak", Event = "health_streak", Threshold = 3 }
        };
        var existing = new AchievementEntity { AchievementId = "health_3d", Progress = 2 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.False(result.Unlocked);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "health_3d",
            Condition = new ConditionDef { Type = "streak", Event = "health_streak", Threshold = 3 }
        };
        var existing = new AchievementEntity { AchievementId = "health_3d", Progress = 3 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.True(result.Unlocked);
    }
}
