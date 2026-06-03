namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// 输入监控器接口 — 提供键盘/鼠标活跃度数据
/// </summary>
public interface IInputMonitor
{
    /// <summary>获取按键速率（次/秒）</summary>
    double GetKeyPressRate();

    /// <summary>获取鼠标点击速率（次/秒）</summary>
    double GetMouseClickRate();

    /// <summary>重置统计数据</summary>
    void ResetStats();
}
