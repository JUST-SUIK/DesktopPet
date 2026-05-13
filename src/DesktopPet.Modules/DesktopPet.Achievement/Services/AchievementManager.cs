using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Shared.Interfaces;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services;

public class AchievementManager
{
    private readonly IRepository<AchievementEntity> _repo;

    public AchievementManager(IRepository<AchievementEntity> repo)
    {
        _repo = repo;
    }

    public async Task<AchievementEntity?> GetAsync(string achievementId)
    {
        var results = await _repo.FindAsync(a => a.AchievementId == achievementId);
        return results.FirstOrDefault();
    }

    public async Task UnlockAsync(AchievementDefinition def)
    {
        var existing = await GetAsync(def.Id);
        if (existing != null)
        {
            if (existing.UnlockedAt == null)
            {
                existing.UnlockedAt = DateTime.Now;
                await _repo.UpdateAsync(existing);
            }
            return;
        }

        var achievement = new AchievementEntity
        {
            AchievementId = def.Id,
            Name = def.Name,
            Description = def.Description ?? "",
            UnlockedAt = DateTime.Now,
            Progress = def.Condition.Threshold,
            CreatedAt = DateTime.Now
        };
        await _repo.AddAsync(achievement);
    }

    public async Task UpdateProgressAsync(string achievementId, double progress)
    {
        var existing = await GetAsync(achievementId);
        if (existing != null)
        {
            existing.Progress = progress;
            await _repo.UpdateAsync(existing);
        }
        else
        {
            await _repo.AddAsync(new AchievementEntity
            {
                AchievementId = achievementId,
                Progress = progress,
                CreatedAt = DateTime.Now
            });
        }
    }

    public async Task<IEnumerable<AchievementEntity>> GetAllAsync()
    {
        return await _repo.GetAllAsync();
    }
}
