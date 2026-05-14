using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 应用切换事件
/// </summary>
public record AppChangedEvent(string AppName, DateTime Timestamp) : IEvent;

/// <summary>
/// 用户离开事件
/// </summary>
public record UserLeftEvent(DateTime LeaveTime) : IEvent
{
    public DateTime Timestamp => LeaveTime;
}

/// <summary>
/// 用户返回事件
/// </summary>
public record UserReturnedEvent(TimeSpan Duration) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 情绪检测事件
/// </summary>
public record EmotionDetectedEvent(EmotionType Emotion, double Confidence) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 键盘事件
/// </summary>
public record KeyEvent(int KeyCode, DateTime Timestamp) : IEvent;

/// <summary>
/// 鼠标事件
/// </summary>
public record MouseEvent(int X, int Y, bool IsClick, DateTime Timestamp) : IEvent;

/// <summary>
/// 娱乐超时事件
/// </summary>
public record EntertainmentTimeoutEvent(string AppName, TimeSpan Duration) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 成就解锁事件
/// </summary>
public record AchievementUnlockedEvent(Achievement Achievement) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 聊天发送事件
/// </summary>
public record ChatSentEvent(string Message) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 宠物交互事件
/// </summary>
public record PetInteractionEvent(string Type) : IEvent  // "click"|"double_click"|"drag"
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 健康行为事件
/// </summary>
public record HealthActionEvent(string Action) : IEvent  // "break_taken"|"eye_rest"|"lunch_taken"
{
    public DateTime Timestamp => DateTime.Now;
}

/// <summary>
/// 角色切换事件
/// </summary>
public record CharacterSwitchEvent(string CharacterId) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}
