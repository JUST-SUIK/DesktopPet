namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// 角色配置
/// </summary>
public class CharacterConfig
{
    public double Scale { get; set; } = 1.0;
    public int DefaultSize { get; set; } = 128;
    public EmotionSensitivity EmotionSensitivity { get; set; } = EmotionSensitivity.Medium;
    public List<string> GreetingMessages { get; set; } = new();
    public List<string> FarewellMessages { get; set; } = new();
}

/// <summary>
/// 情绪敏感度
/// </summary>
public enum EmotionSensitivity
{
    Off,
    Low,
    Medium,
    Standard
}
