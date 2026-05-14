namespace DesktopPet.Modules.DesktopPet.AI.Models;

/// <summary>
/// 对话消息
/// </summary>
public class ChatMessage
{
    public string Role { get; set; } = "user"; // user/assistant/system
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

/// <summary>
/// API 请求
/// </summary>
public class ChatRequest
{
    public string Model { get; set; } = "mimo-v2.5";
    public List<ChatMessage> Messages { get; set; } = new();
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 1024;
}

/// <summary>
/// API 响应
/// </summary>
public class ChatResponse
{
    public string Id { get; set; } = string.Empty;
    public List<Choice> Choices { get; set; } = new();
    public Usage? Usage { get; set; }
}

public class Choice
{
    public int Index { get; set; }
    public ChatMessage Message { get; set; } = new();
    public string FinishReason { get; set; } = string.Empty;
}

public class Usage
{
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
}

/// <summary>
/// 对话响应事件
/// </summary>
public class ChatResponseEventArgs : EventArgs
{
    public string UserMessage { get; init; } = string.Empty;
    public string AssistantResponse { get; init; } = string.Empty;
}
