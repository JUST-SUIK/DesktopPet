using DesktopPet.Modules.DesktopPet.Achievement.Models;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public interface IConditionHandler
{
    string ConditionType { get; }
    Task<UnlockResult> CheckAsync(AchievementDefinition def, AchievementEntity? existing, AchievementManager manager);
}
