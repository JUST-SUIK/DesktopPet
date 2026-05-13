using DesktopPet.Modules.DesktopPet.Achievement.Models;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public class EventCountHandler : IConditionHandler
{
    public string ConditionType => "event_count";

    public Task<UnlockResult> CheckAsync(AchievementDefinition def, AchievementEntity? existing, AchievementManager manager)
    {
        var progress = existing?.Progress ?? 0;
        return Task.FromResult(new UnlockResult
        {
            Unlocked = progress >= def.Condition.Threshold,
            Progress = progress,
            Threshold = def.Condition.Threshold
        });
    }
}
