using DesktopPet.Modules.DesktopPet.AI.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 对话服务实现
/// </summary>
public class ChatService : IChatService
{
    private readonly IAIService _aiService;
    private readonly IRepository<ChatHistory> _chatRepository;
    private readonly List<ChatMessage> _conversationHistory;
    private const int MaxHistoryCount = 20;

    public event EventHandler<ChatResponseEventArgs>? ResponseReceived;

    public ChatService(IAIService aiService, IRepository<ChatHistory> chatRepository)
    {
        _aiService = aiService;
        _chatRepository = chatRepository;
        _conversationHistory = new List<ChatMessage>();
    }

    public async Task<string> SendMessageAsync(string message)
    {
        // 添加用户消息到历史
        var userMessage = new ChatMessage
        {
            Role = "user",
            Content = message,
            Timestamp = DateTime.Now
        };
        _conversationHistory.Add(userMessage);

        // 保存到数据库
        await SaveToDatabase(userMessage);

        // 调用 AI 服务
        var response = await _aiService.ChatAsync(message, _conversationHistory);

        // 添加助手回复到历史
        var assistantMessage = new ChatMessage
        {
            Role = "assistant",
            Content = response,
            Timestamp = DateTime.Now
        };
        _conversationHistory.Add(assistantMessage);

        // 保存到数据库
        await SaveToDatabase(assistantMessage);

        // 触发事件
        ResponseReceived?.Invoke(this, new ChatResponseEventArgs
        {
            UserMessage = message,
            AssistantResponse = response
        });

        // 清理过长的历史
        if (_conversationHistory.Count > MaxHistoryCount)
        {
            _conversationHistory.RemoveRange(0, _conversationHistory.Count - MaxHistoryCount);
        }

        return response;
    }

    public List<ChatMessage> GetHistory()
    {
        return _conversationHistory.ToList();
    }

    public void ClearHistory()
    {
        _conversationHistory.Clear();
    }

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
