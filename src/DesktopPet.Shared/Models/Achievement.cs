namespace DesktopPet.Shared.Models;

/// <summary>
/// 成就（预留）
/// </summary>
public class Achievement
{
    public int Id { get; set; }
    public string AchievementId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public double Progress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
