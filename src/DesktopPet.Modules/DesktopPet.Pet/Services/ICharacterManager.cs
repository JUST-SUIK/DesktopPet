using DesktopPet.Modules.DesktopPet.Pet.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 角色管理器接口
/// </summary>
public interface ICharacterManager
{
    PetCharacter? CurrentCharacter { get; }
    IReadOnlyList<PetCharacter> AvailableCharacters { get; }
    void LoadCharacters(string configPath);
    void SwitchCharacter(string characterId);
    PetCharacter? GetCharacter(string characterId);
}
