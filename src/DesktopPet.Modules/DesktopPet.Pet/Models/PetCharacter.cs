using DesktopPet.Shared.Enums;

namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// 桌宠角色
/// </summary>
public class PetCharacter
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public PetPersonality Personality { get; set; }
    public string AvatarPath { get; set; } = string.Empty;
    public string AssetsPath { get; set; } = string.Empty;
    public CharacterConfig Config { get; set; } = new();
    public Dictionary<string, PetAnimation> Animations { get; set; } = new();
    public Dictionary<string, List<string>> Dialogues { get; set; } = new();
}
