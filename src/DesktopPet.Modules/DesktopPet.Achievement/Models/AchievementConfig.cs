using System.Text.Json.Serialization;

namespace DesktopPet.Modules.DesktopPet.Achievement.Models;

public class AchievementDefinition
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;
    [JsonPropertyName("hidden")]
    public bool Hidden { get; set; }
    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "🏆";
    [JsonPropertyName("condition")]
    public ConditionDef Condition { get; set; } = new();
}

public class ConditionDef
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    [JsonPropertyName("event")]
    public string Event { get; set; } = string.Empty;
    [JsonPropertyName("threshold")]
    public double Threshold { get; set; }
}

public class AchievementConfig
{
    [JsonPropertyName("achievements")]
    public List<AchievementDefinition> Achievements { get; set; } = new();
}

public class UnlockResult
{
    public bool Unlocked { get; init; }
    public double Progress { get; init; }
    public double Threshold { get; init; }
}
