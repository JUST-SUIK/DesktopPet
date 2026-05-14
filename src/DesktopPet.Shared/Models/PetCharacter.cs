using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 桌宠角色
/// </summary>
public class PetCharacter
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public PetPersonality Personality { get; set; }
    public EmotionState CurrentEmotion { get; set; } = EmotionState.Idle;
    public List<string> AnimationPaths { get; set; } = new();
    public Dictionary<string, List<string>> Dialogues { get; set; } = new();
}

/// <summary>
/// 情绪状态
/// </summary>
public enum EmotionState
{
    Idle,
    Happy,
    Sad,
    Angry,
    Surprised,
    Thinking,
    Sleeping
}
