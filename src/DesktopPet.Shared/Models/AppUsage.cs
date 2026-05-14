using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 应用使用记录
/// </summary>
public class AppUsage
{
    public int Id { get; set; }
    public string AppName { get; set; } = string.Empty;
    public string? AppPath { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int DurationSeconds { get; set; }
    public AppCategory Category { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
