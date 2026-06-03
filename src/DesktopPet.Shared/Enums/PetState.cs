namespace DesktopPet.Shared.Enums;

/// <summary>
/// 宠物状态
/// </summary>
public enum PetState
{
    Sleeping,       // 睡觉（23:00-09:00 或用户离开后进入睡眠时段）
    Idle,           // 空闲（默认状态）
    Working,        // 工作中（检测到非娱乐应用）
    Entertaining,   // 娱乐中（检测到娱乐应用）
    Away            // 离开（用户离开座位）
}
