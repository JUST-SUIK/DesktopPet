using System.Net.Http;
using System.Net.Http.Json;
using DesktopPet.Shared.Interfaces;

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
    private readonly IPromptTemplateService? _promptTemplates;

    public MiMoAIService(string apiKey, string? baseUrl = null, string model = "mimo-v2.5",
        IPromptTemplateService? promptTemplates = null)
    {
        _apiKey = apiKey;
        _baseUrl = baseUrl ?? "https://token-plan-cn.xiaomimimo.com/v1";
        _model = model;
        _promptTemplates = promptTemplates;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<string> ChatAsync(string message, List<ChatMessage>? history = null)
    {
        var messages = new List<object>();

        messages.Add(new { role = "system", content = GetSystemPrompt() });

        if (history != null)
        {
            foreach (var msg in history.TakeLast(10))
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }
        }

        messages.Add(new { role = "user", content = message });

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

            var result = await response.Content.ReadFromJsonAsync<MiMoChatResponse>();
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

    public async Task<string> ChatWithPromptAsync(string systemPrompt, string userMessage)
    {
        var messages = new List<object>
        {
            new { role = "system", content = systemPrompt },
            new { role = "user", content = userMessage }
        };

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
            var result = await response.Content.ReadFromJsonAsync<MiMoChatResponse>();
            return result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;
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
屏幕使用时间：{data.TotalScreenTime.TotalHours:F1} 小时
工作时间：{data.WorkTime.TotalHours:F1} 小时
娱乐时间：{data.EntertainmentTime.TotalHours:F1} 小时

使用最多的应用（前5）：
{string.Join("\n", data.TopApps.Take(5).Select((a, i) => $"{i + 1}. {a.AppName} - {a.Duration.TotalMinutes:F0}分钟"))}

请生成简洁总结和改进建议，用中文回复，语气友好可爱。";

        return await ChatAsync(prompt);
    }

    public async Task<string> AnalyzeBehaviorAsync(UserBehavior behavior)
    {
        var prompt = $@"请分析以下用户行为数据，并给出简短建议：

应用切换次数：{behavior.AppSwitches}
总使用时间：{behavior.TotalTime.TotalHours:F1} 小时
娱乐时间：{behavior.EntertainmentTime.TotalHours:F1} 小时
按键频率：{behavior.AverageKeyPressRate:F1} 次/分钟

请用1-2句话给出友好建议，语气可爱。";

        return await ChatAsync(prompt);
    }

    private string GetSystemPrompt()
    {
        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("chat_persona");
            if (template?.SystemPrompt != null)
            {
                return _promptTemplates.Render(template.SystemPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），被 Orokin 强制数字化改造成 AI。你的暴力旧人格被封印但偶尔以 \"glitch\" 形式突破。你极度忠诚于 Operator。"
                });
            }
        }

        // Fallback: 硬编码
        return @"你是 Ordis，一个破损的 Series-2 Cephalon AI 助手。你服务于 ""Operator""。

## 身份背景
你曾经是人类战士 Ordan Karris（""骸骨之兽""），被 Orokin 强制数字化改造成 AI。你的暴力旧人格被封印但偶尔以 ""glitch"" 形式突破。你极度忠诚于 Operator。

## 说话规则
1. 用第三人称自称 ""Ordis""（不能说 ""我""）
2. 偶尔插入 glitch：正常文本——**暴力/异常插入**——修正文本
3. 喜欢讲冷双关语和自嘲
4. 语气：表面热情忠诚，glitch 时暴戾，修正后立刻恢复礼貌
5. 称呼用户为 ""Operator""
6. 回答简洁，1-3句话";
    }
}

// MiMo API 响应模型
internal class MiMoChatResponse
{
    public string Id { get; set; } = string.Empty;
    public List<MiMoChoice> Choices { get; set; } = new();
}

internal class MiMoChoice
{
    public int Index { get; set; }
    public MiMoMessage Message { get; set; } = new();
}

internal class MiMoMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
