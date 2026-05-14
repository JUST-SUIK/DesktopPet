namespace DesktopPet.Shared.Models;

/// <summary>
/// 用户离开记录
/// </summary>
public class UserAway
{
    public int Id { get; set; }
    public DateTime LeaveTime { get; set; }
    public DateTime? ReturnTime { get; set; }
    public int DurationSeconds { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
