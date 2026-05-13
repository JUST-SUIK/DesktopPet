using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;
using Xunit;

namespace DesktopPet.Achievement.Tests;

public class CumulativeHandlerTests
{
    private readonly CumulativeHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeCumulative()
    {
        Assert.Equal("cumulative", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "work_50h",
            Condition = new ConditionDef { Type = "cumulative", Event = "work_hours", Threshold = 50 }
        };
        var existing = new AchievementEntity { AchievementId = "work_50h", Progress = 30 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.False(result.Unlocked);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "work_50h",
            Condition = new ConditionDef { Type = "cumulative", Event = "work_hours", Threshold = 50 }
        };
        var existing = new AchievementEntity { AchievementId = "work_50h", Progress = 50 };
        var result = await _handler.CheckAsync(def, existing, null!);
        Assert.True(result.Unlocked);
    }
}
