using DesktopPet.Modules.DesktopPet.AI.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 提醒服务接口
/// </summary>
public interface IReminderService
{
    void Start();
    void Stop();
    void UpdateConfig(ReminderConfig config);
    event EventHandler<ReminderEventArgs>? ReminderTriggered;
}
