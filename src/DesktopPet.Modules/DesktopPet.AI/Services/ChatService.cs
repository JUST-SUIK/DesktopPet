using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 对话服务
/// </summary>
public class ChatService
{
    private readonly IAIService _aiService;
    private readonly IRepository<ChatHistory> _chatRepository;
    private readonly IEventBus? _eventBus;
    private readonly List<ChatMessage> _conversationHistory;
    private const int MaxHistoryCount = 20;

    public event EventHandler<ChatResponseEventArgs>? ResponseReceived;

    public ChatService(IAIService aiService, IRepository<ChatHistory> chatRepository, IEventBus? eventBus = null)
    {
        _aiService = aiService;
        _chatRepository = chatRepository;
        _eventBus = eventBus!;
        _conversationHistory = new List<ChatMessage>();
    }

    public async Task<string> SendMessageAsync(string message)
    {
        Console.WriteLine($"[Chat] 发送消息: \"{message}\"");
        var userMessage = new ChatMessage("user", message, DateTime.Now);
        _conversationHistory.Add(userMessage);
        await SaveToDatabase(userMessage);

        var response = await _aiService.ChatAsync(message, _conversationHistory);
        Console.WriteLine($"[Chat] AI 回复: \"{response}\"");

        var assistantMessage = new ChatMessage("assistant", response, DateTime.Now);
        _conversationHistory.Add(assistantMessage);
        await SaveToDatabase(assistantMessage);

        ResponseReceived?.Invoke(this, new ChatResponseEventArgs
        {
            UserMessage = message,
            AssistantResponse = response
        });

        // 发布聊天事件以触发成就系统
        _eventBus?.Publish(new ChatSentEvent(message));

        if (_conversationHistory.Count > MaxHistoryCount)
            _conversationHistory.RemoveRange(0, _conversationHistory.Count - MaxHistoryCount);

        return response;
    }

    public List<ChatMessage> GetHistory() => _conversationHistory.ToList();

    public void ClearHistory() => _conversationHistory.Clear();

    private async Task SaveToDatabase(ChatMessage message)
    {
        try
        {
            await _chatRepository.AddAsync(new ChatHistory
            {
                Role = message.Role,
                Content = message.Content,
                Timestamp = message.Timestamp
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save chat history: {ex.Message}");
        }
    }
}

public class ChatResponseEventArgs : EventArgs
{
    public string UserMessage { get; init; } = string.Empty;
    public string AssistantResponse { get; init; } = string.Empty;
}
