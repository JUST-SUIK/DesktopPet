namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// 离开检测器接口 — 提供用户离开/返回状态
/// </summary>
public interface IAwayDetector
{
    /// <summary>用户当前是否处于离开状态</summary>
    bool IsAway { get; }

    /// <summary>用户最近是否离开过（回来后 5 分钟内为 true）</summary>
    bool WasRecentlyAway { get; }
}
