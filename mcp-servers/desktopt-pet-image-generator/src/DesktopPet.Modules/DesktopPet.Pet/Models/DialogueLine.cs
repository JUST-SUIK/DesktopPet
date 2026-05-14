namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// 对话台词
/// </summary>
public class DialogueLine
{
    public string Text { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(3);
    public string? AnimationTrigger { get; set; }
}
