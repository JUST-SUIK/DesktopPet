using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 情绪记录
/// </summary>
public class EmotionLog
{
    public int Id { get; set; }
    public EmotionType EmotionType { get; set; }
    public double Confidence { get; set; }
    public string? BehaviorDataJson { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
