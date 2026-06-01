using System.Collections.ObjectModel;
using System.Windows;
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

public partial class AchievementItemViewModel : ObservableObject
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

    public string StatusIcon => IsUnlocked ? "✅" : (Threshold > 0 ? "⏳" : "❓");
    public string UnlockedAtText => UnlockedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
    public Visibility UnlockedVisibility => IsUnlocked ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProgressVisibility => (!IsUnlocked && Threshold > 0) ? Visibility.Visible : Visibility.Collapsed;
    public string ProgressText => $"{Progress:F0}/{Threshold:F0}";
    public string ProgressBar => ProgressPercent > 0
        ? new string('█', Math.Min((int)(ProgressPercent / 10), 10)) + new string('░', Math.Max(10 - (int)(ProgressPercent / 10), 0))
        : "░░░░░░░░░░";
}
