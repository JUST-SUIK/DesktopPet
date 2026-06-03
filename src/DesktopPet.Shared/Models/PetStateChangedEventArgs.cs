using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 宠物状态变更事件参数
/// </summary>
public record PetStateChangedEventArgs(PetState OldState, PetState NewState, string? TriggerAppName);
