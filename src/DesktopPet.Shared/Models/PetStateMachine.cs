using DesktopPet.Shared.Enums;

namespace DesktopPet.Shared.Models;

/// <summary>
/// 宠物状态机 — 根据用户行为事件驱动状态转换
/// </summary>
public class PetStateMachine
{
    /// <summary>
    /// 当前宠物状态
    /// </summary>
    public PetState CurrentState { get; private set; } = PetState.Idle;

    /// <summary>
    /// 上次状态变更时间
    /// </summary>
    public DateTime LastStateChange { get; private set; } = DateTime.Now;

    /// <summary>
    /// 状态变更事件
    /// </summary>
    public event EventHandler<PetStateChangedEventArgs>? StateChanged;

    // ──────────────── 公共 API ────────────────

    /// <summary>
    /// 应用切换时调用：娱乐应用 -> Entertaining，其他 -> Working
    /// </summary>
    public void OnAppChanged(string appName)
    {
        if (CurrentState == PetState.Away || CurrentState == PetState.Sleeping)
            return;

        var newState = IsEntertainmentApp(appName) ? PetState.Entertaining : PetState.Working;
        TransitionTo(newState, appName);
    }

    /// <summary>
    /// 用户离开时调用：非 Sleeping 状态 -> Away
    /// </summary>
    public void OnUserLeft()
    {
        if (CurrentState == PetState.Sleeping)
            return;

        TransitionTo(PetState.Away);
    }

    /// <summary>
    /// 用户返回时调用：Away -> 根据时间判断 Sleeping 或 Idle
    /// </summary>
    public void OnUserReturned()
    {
        if (CurrentState != PetState.Away)
            return;

        var newState = IsSleepingTime() ? PetState.Sleeping : PetState.Idle;
        TransitionTo(newState);
    }

    /// <summary>
    /// 基于时间检查状态：睡眠时段应为 Sleeping，非睡眠时段 Sleeping 应恢复为 Idle
    /// </summary>
    public void CheckTimeBasedState()
    {
        if (IsSleepingTime())
        {
            if (CurrentState != PetState.Away)
                TransitionTo(PetState.Sleeping);
        }
        else
        {
            if (CurrentState == PetState.Sleeping)
                TransitionTo(PetState.Idle);
        }
    }

    /// <summary>
    /// 判断当前是否为睡眠时段（23:00 - 09:00）
    /// </summary>
    public static bool IsSleepingTime()
    {
        var hour = DateTime.Now.Hour;
        return hour >= 23 || hour < 9;
    }

    /// <summary>
    /// 判断应用是否为娱乐应用
    /// </summary>
    public static bool IsEntertainmentApp(string appName)
    {
        if (string.IsNullOrWhiteSpace(appName)) return false;

        var lower = appName.ToLowerInvariant();
        return EntertainmentKeywords.Any(k => lower.Contains(k));
    }

    // ──────────────── 内部逻辑 ────────────────

    private void TransitionTo(PetState newState, string? triggerAppName = null)
    {
        if (newState == CurrentState)
            return;

        var oldState = CurrentState;
        CurrentState = newState;
        LastStateChange = DateTime.Now;

        StateChanged?.Invoke(this, new PetStateChangedEventArgs(oldState, newState, triggerAppName));
    }

    private static readonly string[] EntertainmentKeywords =
    {
        "bilibili", "steam", "youtube", "netflix", "twitch",
        "抖音", "斗鱼", "虎牙", "epic", "origin", "战网",
        "游戏", "video", "媒体", "播放器", "potplayer", "vlc",
        "微信", "wechat", "qq", "微博", "weibo", "贴吧", "知乎",
        "直播", "漫画", "小说"
    };
}
