using DesktopPet.Modules.DesktopPet.AI.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 对话服务接口
/// </summary>
public interface IChatService
{
    Task<string> SendMessageAsync(string message);
    List<ChatMessage> GetHistory();
    void ClearHistory();
    event EventHandler<ChatResponseEventArgs>? ResponseReceived;
}
