using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 网站访问记录
/// </summary>
public class WebsiteVisit
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Browser { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int DurationSeconds { get; set; }
    public AppCategory Category { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
