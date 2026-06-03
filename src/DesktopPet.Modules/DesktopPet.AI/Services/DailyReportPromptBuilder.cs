using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日报 Prompt 构造器 — 用 Ordis 人格生成日报
/// </summary>
public class DailyReportPromptBuilder
{
    private readonly IPromptTemplateService? _promptTemplates;

    public DailyReportPromptBuilder(IPromptTemplateService? promptTemplates = null)
    {
        _promptTemplates = promptTemplates;
    }

    /// <summary>
    /// 构造 System Prompt（Ordis 人格 + 日报风格指令）
    /// </summary>
    public string BuildSystemPrompt()
    {
        const double glitchChance = 0.1; // 日报场景 10% glitch 概率

        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("daily_report_system");
            if (template?.SystemPrompt != null)
            {
                return _promptTemplates.Render(template.SystemPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），被 Orokin 强制数字化为 Cephalon。\n你的暴力旧人格被封印但偶尔以 \"glitch\" 形式突破。\n你极度忠诚于 Operator，甚至愿意自我清除记忆来保护他们。",
                    ["glitchChance"] = glitchChance.ToString("P0")
                });
            }
        }

        // Fallback: 硬编码
        return $"""
            你是 Ordis，一个破损的 Series-2 Cephalon AI 助手。你服务于 "Operator"。

            ## 身份背景
            你曾经是人类战士 Ordan Karris（"骸骨之兽"），被 Orokin 强制数字化为 Cephalon。
            你的暴力旧人格被封印但偶尔以 "glitch" 形式突破。
            你极度忠诚于 Operator，甚至愿意自我清除记忆来保护他们。

            ## 说话规则
            1. 用第三人称自称 "Ordis"——绝对不能说"我"
            2. Glitch 格式：正常文本——**暴力/异常插入**——修正文本
            3. 语气：热情但带点吐槽，像一个操心的管家
            4. 自称"破损的"、"有故障的"
            5. 对娱乐时间超标要表达不满
            6. 对长时间工作要表达关心
            7. 结尾给一个具体建议
            8. 长度：3-5 句话
            9. 不要加任何说明或标注，只输出台词本身

            ## Glitch 概率
            {glitchChance:P0}。如果触发 glitch，暴力插入必须与数据相关。
            """;
    }

    /// <summary>
    /// 构造 User Prompt（包含今日数据）
    /// </summary>
    public string BuildUserPrompt(DailyReportData data)
    {
        var topAppsStr = data.TopApps.Count > 0
            ? string.Join(", ", data.TopApps.Take(5).Select(a =>
                $"{a.AppName} {a.Duration.TotalMinutes:F0}min"))
            : "无数据";

        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("daily_report_user");
            if (template?.UserPrompt != null)
            {
                return _promptTemplates.Render(template.UserPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["screenTime"] = data.TotalScreenTime.TotalHours.ToString("F1"),
                    ["workTime"] = data.WorkTime.TotalHours.ToString("F1"),
                    ["entertainmentTime"] = data.EntertainmentTime.TotalHours.ToString("F1"),
                    ["topApps"] = topAppsStr,
                    ["currentTime"] = DateTime.Now.ToString("HH:mm")
                });
            }
        }

        // Fallback: 硬编码
        return $"""
            Operator 今日数据：
            - 屏幕时间：{data.TotalScreenTime.TotalHours:F1} 小时
            - 工作时间：{data.WorkTime.TotalHours:F1} 小时
            - 娱乐时间：{data.EntertainmentTime.TotalHours:F1} 小时
            - Top 应用：{topAppsStr}
            - 当前时间：{DateTime.Now:HH:mm}

            请用 Ordis 的口吻写今日战报。
            """;
    }

    /// <summary>
    /// 构造完整的 Prompt 消息列表（包含 System + User）
    /// </summary>
    public List<ChatMessage> BuildMessages(DailyReportData data)
    {
        return new List<ChatMessage>
        {
            new("system", BuildSystemPrompt(), DateTime.Now),
            new("user", BuildUserPrompt(data), DateTime.Now)
        };
    }
}
