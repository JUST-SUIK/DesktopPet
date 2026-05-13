namespace DesktopPet.Modules.DesktopPet.Achievement.Models;

public class AchievementDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool Hidden { get; set; }
    public string Icon { get; set; } = "🏆";
    public ConditionDef Condition { get; set; } = new();
}

public class ConditionDef
{
    public string Type { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public double Threshold { get; set; }
}

public class AchievementConfig
{
    public List<AchievementDefinition> Achievements { get; set; } = new();
}

public class UnlockResult
{
    public bool Unlocked { get; init; }
    public double Progress { get; init; }
    public double Threshold { get; init; }
}
