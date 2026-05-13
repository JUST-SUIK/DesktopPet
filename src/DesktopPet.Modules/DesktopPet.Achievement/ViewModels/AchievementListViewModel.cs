using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Modules.DesktopPet.Achievement.Services;

namespace DesktopPet.Modules.DesktopPet.Achievement.ViewModels;

public partial class AchievementListViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<AchievementItemViewModel> achievements = new();

    [ObservableProperty]
    private int unlockedCount;

    [ObservableProperty]
    private int totalCount;

    [ObservableProperty]
    private string progressText = "0/0";

    public void UpdateFrom(IEnumerable<AchievementViewModel> items)
    {
        Achievements.Clear();
        foreach (var item in items)
        {
            Achievements.Add(new AchievementItemViewModel
            {
                Id = item.Id,
                DisplayName = item.DisplayName,
                DisplayDescription = item.DisplayDescription,
                Icon = item.Icon,
                IsUnlocked = item.IsUnlocked,
                UnlockedAt = item.UnlockedAt,
                Progress = item.Progress,
                Threshold = item.Threshold,
                ProgressPercent = item.ProgressPercent
            });
        }

        UnlockedCount = items.Count(i => i.IsUnlocked);
        TotalCount = items.Count();
        ProgressText = $"{UnlockedCount}/{TotalCount}";
    }
}

public class AchievementItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string DisplayDescription { get; set; } = string.Empty;
    public string Icon { get; set; } = "🏆";
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public double Progress { get; set; }
    public double Threshold { get; set; }
    public double ProgressPercent { get; set; }

    public string StatusIcon => IsUnlocked ? "✅" : "⏳";
    public string UnlockedAtText => UnlockedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
    public string ProgressBar => ProgressPercent >= 100 ? "██████████" :
        new string('█', (int)(ProgressPercent / 10)) + new string('░', 10 - (int)(ProgressPercent / 10));
}
