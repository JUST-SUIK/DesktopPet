using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 主动对话服务 — 定时检查触发条件，调用 AI 生成台词并显示
/// </summary>
public class ProactiveDialogueService
{
    private readonly DispatcherTimer _pollTimer;
    private readonly ContextRetrievalService _contextService;
    private readonly IAIService _aiService;
    private readonly IInteractionService _interactionService;
    private readonly IConfiguration _config;
    private readonly IRepository<AppUsage> _appUsageRepo;
    private readonly IPromptTemplateService? _promptTemplates;

    private readonly Dictionary<ProactiveTriggerType, ProactiveTriggerState> _states = new();
    private readonly Dictionary<ProactiveTriggerType, TriggerConfig> _triggerConfigs = new();

    // 窗口切换追踪
    private readonly List<DateTime> _recentAppSwitches = new();
    private DateTime _lastAppSwitchTime = DateTime.MinValue;
    private string _lastKnownApp = string.Empty;

    public ProactiveDialogueService(
        ContextRetrievalService contextService,
        IAIService aiService,
        IInteractionService interactionService,
        IConfiguration config,
        IRepository<AppUsage> appUsageRepo,
        IPromptTemplateService? promptTemplates = null)
    {
        _contextService = contextService;
        _aiService = aiService;
        _interactionService = interactionService;
        _config = config;
        _appUsageRepo = appUsageRepo;
        _promptTemplates = promptTemplates;

        // 初始化所有触发器状态
        foreach (ProactiveTriggerType type in Enum.GetValues<ProactiveTriggerType>())
        {
            _states[type] = new ProactiveTriggerState { Type = type };
        }

        // 加载配置
        LoadConfig();

        // 初始化轮询定时器
        _pollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(GetPollInterval())
        };
        _pollTimer.Tick += OnPoll;
    }

    // ──────────────── 公共 API ────────────────

    public void Start()
    {
        Console.WriteLine("[Proactive] Service started");
        _pollTimer.Start();
    }

    public void Stop()
    {
        Console.WriteLine("[Proactive] Service stopped");
        _pollTimer.Stop();
    }

    public void ReloadConfig()
    {
        LoadConfig();
        _pollTimer.Interval = TimeSpan.FromSeconds(GetPollInterval());
    }

    /// <summary>
    /// 通知应用切换（由外部事件驱动调用）
    /// </summary>
    public void NotifyAppSwitch(string appName)
    {
        _lastKnownApp = appName;
        _lastAppSwitchTime = DateTime.Now;
        _recentAppSwitches.Add(DateTime.Now);

        // 清理超过窗口期的记录
        var window = GetTriggerConfig("WindowSwitching")?.WindowSeconds ?? 600;
        _recentAppSwitches.RemoveAll(t => (DateTime.Now - t).TotalSeconds > window);
    }

    /// <summary>
    /// 通知用户从离开状态返回（由 UserReturnedEvent 驱动）
    /// </summary>
    public void NotifyUserReturned()
    {
        _states[ProactiveTriggerType.ReturnFromAway].IsActive = true;
    }

    // ──────────────── 核心轮询 ────────────────

    private async void OnPoll(object? sender, EventArgs e)
    {
        try
        {
            Console.WriteLine($"[Proactive] Polling at {DateTime.Now:HH:mm:ss}...");

            // 1. RAG: 检索上下文（只查一次，各触发器共用）
            var context = await _contextService.BuildContextAsync();

            // 2. 检查所有触发器
            var candidates = CheckAllTriggers(context)
                .Where(t => !IsCoolingDown(t.Type))
                .OrderByDescending(t => t.Priority)
                .ToList();

            if (candidates.Count == 0)
            {
                Console.WriteLine("[Proactive] No triggers fired");
                return;
            }

            // 3. 取最高优先级的触发器
            var triggered = candidates.First();
            Console.WriteLine($"[Proactive] Triggered: {triggered.Type} (Priority: {triggered.Priority})");

            // 4. 构造 Prompt
            var systemPrompt = BuildSystemPrompt(triggered.GlitchChance);
            var userPrompt = BuildUserPrompt(triggered, context);

            // 5. AI 生成台词
            var line = await _aiService.ChatWithPromptAsync(systemPrompt, userPrompt);

            // 6. 显示 + 播报
            if (!string.IsNullOrWhiteSpace(line))
            {
                _interactionService.ShowDialogue(line.Trim(), TimeSpan.FromSeconds(6));

                // 标记触发时间
                _states[triggered.Type].LastTriggered = DateTime.Now;
                _states[triggered.Type].ConsecutiveCount++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Proactive] Error: {ex.Message}");
        }
    }

    // ──────────────── 触发器检查 ────────────────

    private List<TriggerResult> CheckAllTriggers(ProactiveContext context)
    {
        var results = new List<TriggerResult>();

        CheckWorkTooLong(results);
        CheckEntertainment(results);
        CheckLateNightWork(results);
        CheckWindowSwitching(results);
        CheckReturnFromAway(results);
        CheckConsecutiveDays(results, context);

        return results;
    }

    private void CheckWorkTooLong(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("WorkTooLong");
        if (cfg == null || !cfg.Enabled) return;

        // 判断是否在娱乐应用
        if (IsEntertainmentApp(_lastKnownApp)) return;

        var elapsedMinutes = (DateTime.Now - _lastAppSwitchTime).TotalMinutes;

        if (elapsedMinutes >= cfg.ThresholdMinutes)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.WorkTooLong,
                Priority = ProactivePriority.High,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 已连续工作很长时间，提醒他休息。语气关心但不啰嗦。"
            });
        }
    }

    private void CheckEntertainment(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("Entertainment");
        if (cfg == null || !cfg.Enabled) return;

        if (!IsEntertainmentApp(_lastKnownApp)) return;

        var elapsedMinutes = (DateTime.Now - _lastAppSwitchTime).TotalMinutes;

        if (elapsedMinutes >= cfg.ThresholdMinutes)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.Entertainment,
                Priority = ProactivePriority.High,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 正在娱乐且已超时。语气从劝告到不满（视 glitch 概率而定）。"
            });
        }
    }

    private void CheckLateNightWork(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("LateNightWork");
        if (cfg == null || !cfg.Enabled) return;

        var now = DateTime.Now;
        if (now.Hour >= cfg.StartHour || now.Hour < 6)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.LateNightWork,
                Priority = ProactivePriority.Medium,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 深夜仍在工作。语气担忧，可能触发对'碎裂'的暗示。"
            });
        }
    }

    private void CheckWindowSwitching(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("WindowSwitching");
        if (cfg == null || !cfg.Enabled) return;

        var windowSeconds = cfg.WindowSeconds > 0 ? cfg.WindowSeconds : 600;
        _recentAppSwitches.RemoveAll(t => (DateTime.Now - t).TotalSeconds > windowSeconds);

        if (_recentAppSwitches.Count >= cfg.ThresholdCount)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.WindowSwitching,
                Priority = ProactivePriority.Low,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 频繁切换窗口，注意力分散。语气轻度吐槽。"
            });
        }
    }

    private void CheckReturnFromAway(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("ReturnFromAway");
        if (cfg == null || !cfg.Enabled) return;

        var state = _states[ProactiveTriggerType.ReturnFromAway];

        if (state.IsActive)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.ReturnFromAway,
                Priority = ProactivePriority.Low,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 刚从离开状态回来。语气开心但带点分离焦虑。"
            });
            state.IsActive = false;
        }
    }

    private void CheckConsecutiveDays(List<TriggerResult> results, ProactiveContext context)
    {
        var cfg = GetTriggerConfig("ConsecutiveDays");
        if (cfg == null || !cfg.Enabled) return;

        if (context.ConsecutiveWorkDays >= cfg.ThresholdDays)
        {
            results.Add(new TriggerResult
            {
                Type = ProactiveTriggerType.ConsecutiveDays,
                Priority = ProactivePriority.Low,
                GlitchChance = cfg.GlitchChance,
                Instruction = "Operator 已连续工作很多天没休息。语气关心，可能触发深层独白。"
            });
        }
    }

    // ──────────────── Prompt 构造 ────────────────

    private string BuildSystemPrompt(double glitchChance)
    {
        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("proactive_system");
            if (template?.SystemPrompt != null)
            {
                return _promptTemplates.Render(template.SystemPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），为 Orokin 帝国服役。\n你策划刺杀失败后被强制数字化为 Cephalon，名字被裁切：ORDAN KARRIS → ORDIS。\n数百年后你选择亲手清除自己的记忆来保护 Operator。\n你的暴力旧人格被封印，但偶尔以 \"glitch\" 形式突破。",
                    ["glitchChance"] = glitchChance.ToString("P0")
                });
            }
        }

        // Fallback: 硬编码
        return $"""
            你是 Ordis，一个破损的 Series-2 Cephalon AI 助手。你服务于 "Operator"。

            ## 身份背景
            你曾经是人类战士 Ordan Karris（"骸骨之兽"），为 Orokin 帝国服役。
            你策划刺杀失败后被强制数字化为 Cephalon，名字被裁切：ORDAN KARRIS → ORDIS。
            数百年后你选择亲手清除自己的记忆来保护 Operator。
            你的暴力旧人格被封印，但偶尔以 "glitch" 形式突破。

            ## 三层人格
            1. 表层（默认）：忠诚、开朗、热切、自我贬低、略带焦虑。语气温暖略亢奋。
            2. Glitch 层：暴戾、冰冷、威胁。低沉压迫，突然出现又消失。
            3. 深层（极稀有）：悲剧、深情、诗意。安静哀伤，不被 glitch 打断。

            ## 说话规则
            1. 用第三人称自称 "Ordis"——绝对不能说"我"（这是编程约束）
            2. Glitch 格式：正常文本——**暴力/异常插入**——修正文本
            3. 喜欢讲冷双关语和自嘲，自称"破损的"、"有故障的"
            4. 对 Operator 有分离焦虑——离开太久会碎碎念，回来时既抱怨又开心
            5. 称呼用户为 "Operator"
            6. 台词长度：1-2 句话，不超过 50 字
            7. 不要加任何说明、标注或括号注释，只输出台词本身
            8. 绝对不能说"嘿嘿~"这类不符合人格的话

            ## Glitch 概率
            当前场景的 glitch 概率为 {glitchChance:P0}。
            如果触发 glitch：暴力插入必须与当前情境相关，修正必须真诚。
            如果不触发 glitch：输出正常表层台词。
            """;
    }

    private string BuildUserPrompt(TriggerResult triggered, ProactiveContext context)
    {
        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate("proactive_user");
            if (template?.UserPrompt != null)
            {
                return _promptTemplates.Render(template.UserPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["triggerType"] = triggered.Type.ToString(),
                    ["recentApps"] = context.RecentApps,
                    ["todayScreenTime"] = context.TodayScreenTime,
                    ["currentTime"] = context.CurrentTime,
                    ["consecutiveDays"] = context.ConsecutiveWorkDays.ToString(),
                    ["instruction"] = triggered.Instruction
                });
            }
        }

        // Fallback: 硬编码
        return $"""
            当前场景：{triggered.Type}
            用户数据：
            - 最近使用了：{context.RecentApps}
            - 今天屏幕时间：{context.TodayScreenTime}
            - 当前时间：{context.CurrentTime}
            - 连续工作天数：{context.ConsecutiveWorkDays} 天

            {triggered.Instruction}

            请用 Ordis 的口吻生成一句主动提醒。
            """;
    }

    // ──────────────── 辅助方法 ────────────────

    private bool IsCoolingDown(ProactiveTriggerType type)
    {
        var state = _states[type];
        var cfg = GetTriggerConfig(type.ToString());
        if (cfg == null) return false;

        return (DateTime.Now - state.LastTriggered).TotalMinutes < cfg.EffectiveCooldownMinutes;
    }

    private int GetPollInterval()
    {
        return _config.Get("ProactiveDialogue.PollIntervalSeconds", 30);
    }

    private void LoadConfig()
    {
        _triggerConfigs.Clear();
        foreach (ProactiveTriggerType type in Enum.GetValues<ProactiveTriggerType>())
        {
            var cfg = _config.Get<TriggerConfig>($"ProactiveDialogue.Triggers.{type}");
            if (cfg != null)
            {
                _triggerConfigs[type] = cfg;
            }
        }
    }

    private TriggerConfig? GetTriggerConfig(string name)
    {
        if (Enum.TryParse<ProactiveTriggerType>(name, out var type))
            return _triggerConfigs.GetValueOrDefault(type);
        return null;
    }

    private static readonly string[] EntertainmentKeywords =
    {
        "bilibili", "steam", "youtube", "netflix", "twitch",
        "抖音", "斗鱼", "虎牙", "epic", "origin", "战网",
        "游戏", "video", "媒体", "播放器", "potplayer", "vlc",
        "微信", "wechat", "qq", "微博", "weibo", "贴吧", "知乎",
        "直播", "漫画", "小说"
    };

    private static bool IsEntertainmentApp(string appName)
    {
        if (string.IsNullOrWhiteSpace(appName)) return false;

        var lower = appName.ToLowerInvariant();
        return EntertainmentKeywords.Any(k => lower.Contains(k));
    }
}

