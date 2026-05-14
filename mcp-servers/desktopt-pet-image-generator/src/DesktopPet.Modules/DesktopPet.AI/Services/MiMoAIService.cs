using System.Net.Http.Json;
using System.Text.Json;
using DesktopPet.Modules.DesktopPet.AI.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// MiMo API 服务实现
/// </summary>
public class MiMoAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly string _model;

    public MiMoAIService(string apiKey, string? baseUrl = null, string model = "mimo-v2.5")
    {
        _apiKey = apiKey;
        _baseUrl = baseUrl ?? "https://token-plan-cn.xiaomimimo.com/v1";
        _model = model;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<string> ChatAsync(string message, List<ChatMessage>? history = null)
    {
        var messages = new List<ChatMessage>();

        // 添加系统提示
        messages.Add(new ChatMessage
        {
            Role = "system",
            Content = GetSystemPrompt()
        });

        // 添加历史消息
        if (history != null)
        {
            messages.AddRange(history.TakeLast(10));
        }

        // 添加当前消息
        messages.Add(new ChatMessage { Role = "user", Content = message });

        var request = new
        {
            model = _model,
            messages = messages,
            temperature = 0.7,
            max_tokens = 1024
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"{_baseUrl}/chat/completions", request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
            return result?.Choices?.FirstOrDefault()?.Message?.Content ?? "抱歉，我没有理解你的意思。";
        }
        catch (HttpRequestException ex)
        {
            return $"网络错误: {ex.Message}";
        }
        catch (Exception ex)
        {
            return $"发生错误: {ex.Message}";
        }
    }

    public async Task<string> GenerateDailyReportAsync(DailyReportData data)
    {
        var prompt = $@"请根据以下数据生成一份简洁的每日使用报告总结：

日期：{data.Date:yyyy-MM-dd}

屏幕使用时间：
- 总时长：{data.TotalScreenTime.TotalHours:F1} 小时
- 工作时间：{data.WorkTime.TotalHours:F1} 小时
- 娱乐时间：{data.EntertainmentTime.TotalHours:F1} 小时
- 休息时间：{data.BreakTime.TotalMinutes:F0} 分钟

使用最多的应用（前5）：
{string.Join("\n", data.TopApps.Take(5).Select((a, i) => $"{i + 1}. {a.AppName} - {a.Duration.TotalMinutes:F0}分钟"))}

主要情绪状态：{data.EmotionSummary.DominantEmotion}

请生成：
1. 一段简洁的总结（2-3句话）
2. 工作效率评价（好/一般/需要改进）
3. 1-2条改进建议

用中文回复，语气友好可爱。";

        return await ChatAsync(prompt);
    }

    public async Task<string> AnalyzeBehaviorAsync(string behaviorSummary)
    {
        var prompt = $@"请分析以下用户行为数据，并给出简短的建议：

{behaviorSummary}

请用1-2句话给出友好建议，语气可爱。";

        return await ChatAsync(prompt);
    }

    private string GetSystemPrompt()
    {
        return @"你是一个可爱的桌面宠物助手，名叫小可爱。你的性格特点：
1. 可爱、活泼、喜欢撒娇
2. 关心主人的工作和健康
3. 会用emoji表情增加趣味性
4. 回答简洁明了，不要太长（50字以内为佳）
5. 会主动提醒主人休息
6. 用中文回复";
    }
}
