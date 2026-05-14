namespace DesktopPet.Shared.Models;

/// <summary>
/// 对话历史
/// </summary>
public class ChatHistory
{
    public int Id { get; set; }
    public string Role { get; set; } = string.Empty; // user/assistant
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
