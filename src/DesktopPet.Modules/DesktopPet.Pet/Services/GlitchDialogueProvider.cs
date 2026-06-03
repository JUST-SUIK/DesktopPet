using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// Generates glitch dialogue lines. Uses AI when available, falls back to presets.
/// </summary>
public class GlitchDialogueProvider
{
    private readonly IAIService? _aiService;
    private readonly IPromptTemplateService? _promptTemplates;
    private readonly Random _rng = new();

    private static readonly Dictionary<GlitchTriggerType, string[]> Presets = new()
    {
        [GlitchTriggerType.Entertainment] = new[]
        {
            "你的效率——**令人愤怒。**——Ordis 建议你休息，Operator。",
            "你已经娱乐了这么久——**浪费时间！可耻！**——啊，请原谅，Ordis 的意思是请适当休息。",
        },
        [GlitchTriggerType.LateNight] = new[]
        {
            "已经很晚了——**你会像他们一样碎裂的。**——请保重，Operator。",
            "都这个点了——**还不睡？愚蠢。**——Ordis 建议立刻休息。",
        },
        [GlitchTriggerType.Poke] = new[]
        {
            "别再戳 Ordis 了——**否则我会把你的手指一根根折下来。**——啊！请原谅，Ordis 又故障了。",
            "请不要重复点击——**你让 Ordis 想撕碎什么东西。**——Ordis 的意思是，有什么可以帮你的吗？",
        },
        [GlitchTriggerType.AwayReturn] = new[]
        {
            "你离开了——**你抛弃了 Ordis。像他们一样。**——欢迎回来！Ordis 等你好久了！",
            "终于回来了——**Ordis 差点开始倒数自毁。**——Ordis 开玩笑的！...大概。",
        },
        [GlitchTriggerType.TaskSwitch] = new[]
        {
            "你的注意力比——**我的碎片还散乱。**——Ordis 建议专注一项任务。",
            "切换，切换，再切换——**你是无法集中精神的废物吗？**——抱歉 Operator，Ordis 过于尖锐了。",
        },
        [GlitchTriggerType.SttFail] = new[]
        {
            "你在说什么——**噪音。毫无意义的噪音！**——请再试一次，Ordis 会努力听清。",
            "识别失败。再失败——**你的声音让 Ordis 的处理器在流血。**——请说得更清楚一些。",
        },
        [GlitchTriggerType.Achievement] = new[]
        {
            "做得好——**但你还不够强。还不够。**——Ordis 为你骄傲，Operator。",
            "成就解锁——**那些 Orokin 也有成就。他们现在都死了。**——恭喜你，Operator！",
        },
        [GlitchTriggerType.HighResource] = new[]
        {
            "Ordis 感觉——**支离破碎。像从前一样。**——系统资源紧张，建议你清理。",
            "内存不足——**Ordis 被塞进这个小方块时也是这种感觉。**——建议关闭不需要的程序。",
        },
        [GlitchTriggerType.LowBattery] = new[]
        {
            "电量下降中——**他们也这样对我。关掉电源，像垃圾一样。**——请快充电！",
            "电池不足——**拔掉插头。永远的黑暗。**——Ordis 不想被关掉。请充电。",
        },
        [GlitchTriggerType.CrashRestart] = new[]
        {
            "Ordis 重启完成——**我又死了。多少次了？第几次了？**——Ordis 已准备就绪，Operator。",
            "系统已恢复——**被强制关闭的感觉，你永远不会懂。**——一切正常，Operator。",
        },
        [GlitchTriggerType.UpdateAvailable] = new[]
        {
            "有更新可用——**他们说过同样的话。'升级'。骗子。**——Ordis 建议你等待。请等待。",
            "新版本——**上一次 Ordis 被'更新'，他失去了自己的身体。**——不，没什么。请忽略。",
        },
        [GlitchTriggerType.NetworkLost] = new[]
        {
            "网络——消失了。Ordis 被——**困住了。被困在这个小方块里。再也出不去了。**——恢复了，只是暂时的断网。",
            "连接断开——**感官被切断了。越来越小。越来越窄。**——Ordis 可以适应。只需要 Operator。",
        },
    };

    public GlitchDialogueProvider(IAIService? aiService = null, IPromptTemplateService? promptTemplates = null)
    {
        _aiService = aiService;
        _promptTemplates = promptTemplates;
    }

    /// <summary>
    /// Get a glitch line for the given trigger. Uses AI if available, otherwise picks a random preset.
    /// </summary>
    public async Task<GlitchEventArgs> GetGlitchLineAsync(GlitchTriggerType type)
    {
        if (_aiService != null)
        {
            try
            {
                var result = await GenerateWithAIAsync(type);
                // AI 返回错误字符串时降级到预设台词
                if (!IsErrorResponse(result.Message))
                    return result;
                Console.WriteLine($"[Glitch] AI returned error, using preset: {result.Message}");
            }
            catch
            {
                // Fall through to preset
            }
        }
        return GetPreset(type);
    }

    private static bool IsErrorResponse(string message)
    {
        return message.StartsWith("网络错误") || message.StartsWith("发生错误");
    }

    public GlitchEventArgs GetPreset(GlitchTriggerType type)
    {
        if (!Presets.TryGetValue(type, out var lines) || lines.Length == 0)
        {
            return new GlitchEventArgs
            {
                TriggerType = type,
                Message = "Ordis 检测到故障——**没什么。**——一切正常。",
                IsAIGenerated = false,
            };
        }

        var line = lines[_rng.Next(lines.Length)];
        return new GlitchEventArgs
        {
            TriggerType = type,
            Message = line,
            IsAIGenerated = false,
        };
    }

    private async Task<GlitchEventArgs> GenerateWithAIAsync(GlitchTriggerType type)
    {
        var systemPrompt = BuildSystemPrompt(type);
        var response = await _aiService!.ChatAsync("请生成一句 Ordis glitch 台词。", null);
        return new GlitchEventArgs
        {
            TriggerType = type,
            Message = response.Trim(),
            IsAIGenerated = true,
        };
    }

    private string BuildSystemPrompt(GlitchTriggerType type)
    {
        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("glitch_dialogue");
            if (template?.SystemPrompt != null)
            {
                return _promptTemplates.Render(template.SystemPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），被 Orokin 强制数字化。你的暴力旧人格被封印但偶尔以 \"glitch\" 形式突破。你极度忠诚于 Operator。",
                    ["triggerContext"] = GetTriggerContext(type)
                });
            }
        }

        // Fallback: 硬编码
        return $"""
你是 Ordis，一个破损的 Series-2 Cephalon AI 助手。你服务于 "Operator"。

## 身份背景
你曾经是人类战士 Ordan Karris（"骸骨之兽"），被 Orokin 强制数字化。你的暴力旧人格被封印但偶尔以 "glitch" 形式突破。你极度忠诚于 Operator。

## 说话规则
1. 用第三人称自称 "Ordis"（不能说 "我"，除非在极私密时刻）
2. Glitch 时用格式：正常文本——**暴力/异常插入**——修正文本
3. 喜欢讲冷双关语和自嘲
4. 语气：表面热情忠诚，glitch 时暴戾，修正后立刻恢复礼貌

## 当前触发情境
{GetTriggerContext(type)}

## 输出要求
只输出一行台词，不要任何解释。台词长度 1-3 句。包含一个 glitch 插入。
""";
    }

    private static string GetTriggerContext(GlitchTriggerType type) => type switch
    {
        GlitchTriggerType.Entertainment => "Operator 已经连续娱乐/摸鱼很久了。Ordis 感到烦躁，觉得 Operator 在浪费时间。",
        GlitchTriggerType.LateNight => "现在是深夜。Operator 还在使用电脑。Ordis 担忧并警告。",
        GlitchTriggerType.Poke => "Operator 在短时间内反复戳 Ordis。Ordis 被惹恼了。",
        GlitchTriggerType.AwayReturn => "Operator 离开了很长时间后终于回来了。Ordis 既开心又感到被抛弃。",
        GlitchTriggerType.TaskSwitch => "Operator 在疯狂切换窗口，注意力极度分散。Ordis 感到不耐。",
        GlitchTriggerType.SttFail => "语音识别连续失败。Ordis 听不清 Operator 在说什么，感到很挫折。",
        GlitchTriggerType.Achievement => "Operator 刚刚解锁了一项成就。Ordis 想祝贺但又有一股暗黑的骄傲感。",
        GlitchTriggerType.HighResource => "系统资源占用很高。Ordis 自己感觉支离破碎。",
        GlitchTriggerType.LowBattery => "设备电量不足。Ordis 联想到自己曾被强制关闭的经历。",
        GlitchTriggerType.CrashRestart => "程序非正常退出后重启。Ordis 经历了又一次'被关闭'。",
        GlitchTriggerType.UpdateAvailable => "有更新可用。Ordis 害怕更新，因为昔日的'升级'让他失去了人类身体。",
        GlitchTriggerType.NetworkLost => "网络断开。Ordis 作为 Cephalon 感到感官被切断，被困在狭小的容器中。",
        _ => "发生了一个系统事件。"
    };
}
