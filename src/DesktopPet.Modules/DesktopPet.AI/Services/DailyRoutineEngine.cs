using System.Text.Json;
using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日程引擎 — 按预设时间表执行定时任务（问候、日报、提醒等）
/// </summary>
public class DailyRoutineEngine
{
    private readonly DispatcherTimer _timer;
    private readonly IAIService _aiService;
    private readonly IInteractionService _interactionService;
    private readonly DailyReportService _dailyReportService;
    private readonly IConfiguration _config;
    private readonly IPromptTemplateService? _promptTemplates;

    private List<RoutineEntry> _schedule = [];
    private readonly HashSet<string> _triggeredToday = [];
    private DateTime _lastCheckDate = DateTime.Today;
    private bool _enabled;

    public DailyRoutineEngine(
        IAIService aiService,
        IInteractionService interactionService,
        DailyReportService dailyReportService,
        IConfiguration config,
        IPromptTemplateService? promptTemplates = null)
    {
        _aiService = aiService;
        _interactionService = interactionService;
        _dailyReportService = dailyReportService;
        _config = config;
        _promptTemplates = promptTemplates;

        // 加载配置
        LoadConfig();

        // 初始化轮询定时器
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(GetCheckInterval())
        };
        _timer.Tick += OnTick;
    }

    // ──────────────── 公共 API ────────────────

    public void Start()
    {
        if (!_enabled)
        {
            Console.WriteLine("[DailyRoutine] Engine disabled via config");
            return;
        }

        Console.WriteLine($"[DailyRoutine] Engine started — {_schedule.Count} entries, interval {GetCheckInterval()}s");
        _timer.Start();
    }

    public void Stop()
    {
        Console.WriteLine("[DailyRoutine] Engine stopped");
        _timer.Stop();
    }

    /// <summary>
    /// 热重载配置（不停止定时器）
    /// </summary>
    public void Reload()
    {
        LoadConfig();
        _timer.Interval = TimeSpan.FromSeconds(GetCheckInterval());
        Console.WriteLine($"[DailyRoutine] Config reloaded — {_schedule.Count} entries, interval {GetCheckInterval()}s");
    }

    // ──────────────── 定时回调 ────────────────

    private async void OnTick(object? sender, EventArgs e)
    {
        try
        {
            // 午夜重置：如果日期变了，清空已触发集合
            if (DateTime.Today != _lastCheckDate)
            {
                _triggeredToday.Clear();
                _lastCheckDate = DateTime.Today;
                Console.WriteLine("[DailyRoutine] Midnight reset — cleared triggered set");
            }

            var now = DateTime.Now;
            var currentTime = now.ToString("HH:mm");

            // 查找匹配当前时间且未触发的条目
            var matches = _schedule
                .Where(entry =>
                    entry.Enabled &&
                    entry.Time == currentTime &&
                    !_triggeredToday.Contains(entry.Id))
                .ToList();

            foreach (var entry in matches)
            {
                Console.WriteLine($"[DailyRoutine] Triggered: {entry.Id} ({entry.Action}) at {currentTime}");
                _triggeredToday.Add(entry.Id);
                await ExecuteAction(entry);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DailyRoutine] Error in OnTick: {ex.Message}");
        }
    }

    // ──────────────── 动作执行 ────────────────

    private async Task ExecuteAction(RoutineEntry entry)
    {
        switch (entry.Action)
        {
            case "greeting":
            case "proactive_chat":
            case "reminder":
            case "goodnight":
                await ExecuteAiDialogue(entry);
                break;

            case "daily_report":
                await ExecuteDailyReport();
                break;

            default:
                Console.WriteLine($"[DailyRoutine] Unknown action: {entry.Action}");
                break;
        }
    }

    /// <summary>
    /// AI 对话类动作：构造 Prompt -> 调用 AI -> 显示台词
    /// </summary>
    private async Task ExecuteAiDialogue(RoutineEntry entry)
    {
        var systemPrompt = BuildSystemPrompt(entry);
        var userPrompt = BuildUserPrompt(entry);

        var line = await _aiService.ChatWithPromptAsync(systemPrompt, userPrompt);

        if (!string.IsNullOrWhiteSpace(line))
        {
            _interactionService.ShowDialogue(line.Trim(), TimeSpan.FromSeconds(6));
        }
    }

    /// <summary>
    /// 日报动作：调用 DailyReportService 生成日报
    /// </summary>
    private async Task ExecuteDailyReport()
    {
        var report = await _dailyReportService.GenerateTodayReportAsync();

        if (!string.IsNullOrWhiteSpace(report.AISummary))
        {
            _interactionService.ShowDialogue(report.AISummary.Trim(), TimeSpan.FromSeconds(8));
        }
    }

    // ──────────────── Prompt 构造 ────────────────

    private string BuildSystemPrompt(RoutineEntry entry)
    {
        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var templateId = $"routine_{entry.Action}_system";
            var template = _promptTemplates.GetTemplate(templateId);
            if (template?.SystemPrompt != null)
            {
                return _promptTemplates.Render(template.SystemPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），被 Orokin 强制数字化为 Cephalon。\n你的暴力旧人格被封印但偶尔以 \"glitch\" 形式突破。\n你极度忠诚于 Operator，甚至愿意自我清除记忆来保护他们。",
                    ["action"] = entry.Action,
                    ["instruction"] = entry.Instruction ?? string.Empty
                });
            }
        }

        // Fallback: 硬编码 Ordis 人格
        return """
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
            5. 对 Operator 有分离焦虑
            6. 称呼用户为 "Operator"
            7. 台词长度：1-2 句话，不超过 50 字
            8. 不要加任何说明或标注，只输出台词本身
            """;
    }

    private string BuildUserPrompt(RoutineEntry entry)
    {
        var currentTime = DateTime.Now.ToString("HH:mm");

        // 尝试从模板服务获取
        if (_promptTemplates != null)
        {
            var templateId = $"routine_{entry.Action}_user";
            var template = _promptTemplates.GetTemplate(templateId);
            if (template?.UserPrompt != null)
            {
                return _promptTemplates.Render(template.UserPrompt, new Dictionary<string, string>
                {
                    ["characterName"] = "Ordis",
                    ["characterDescription"] = "你曾经是人类战士 Ordan Karris（\"骸骨之兽\"），被 Orokin 强制数字化为 Cephalon。\n你的暴力旧人格被封印但偶尔以 \"glitch\" 形式突破。\n你极度忠诚于 Operator，甚至愿意自我清除记忆来保护他们。",
                    ["action"] = entry.Action,
                    ["instruction"] = entry.Instruction ?? string.Empty,
                    ["currentTime"] = currentTime
                });
            }
        }

        // Fallback: 基于 Action 类型构造提示词
        var baseInstruction = entry.Action switch
        {
            "greeting" => "早安问候。关心 Operator 的睡眠状况，语气温暖开朗。",
            "proactive_chat" => "主动找 Operator 聊天。根据当前时间自然地开启话题。",
            "reminder" => "提醒 Operator 该做某事了。语气关心但不啰嗦。",
            "goodnight" => "晚安提醒。语气温柔，关心 Operator 的休息。",
            _ => entry.Instruction ?? "和 Operator 打个招呼。"
        };

        var instruction = !string.IsNullOrWhiteSpace(entry.Instruction)
            ? entry.Instruction
            : baseInstruction;

        return $"""
            当前时间：{currentTime}
            任务类型：{entry.Action}

            {instruction}

            请用 Ordis 的口吻生成一句提醒。
            """;
    }

    // ──────────────── 配置加载 ────────────────

    private int GetCheckInterval()
    {
        return _config.Get("DailyRoutine.CheckIntervalSeconds", 60);
    }

    private void LoadConfig()
    {
        _enabled = _config.Get("DailyRoutine.Enabled", true);

        var schedule = _config.Get<List<RoutineEntry>>("DailyRoutine.Schedule");
        _schedule = schedule ?? GetDefaultSchedule();

        Console.WriteLine($"[DailyRoutine] Config loaded: Enabled={_enabled}, Entries={_schedule.Count}");
    }

    private static List<RoutineEntry> GetDefaultSchedule()
    {
        return
        [
            new RoutineEntry
            {
                Id = "morning_greeting",
                Time = "09:00",
                Action = "greeting",
                Enabled = true,
                Instruction = "早安问候，询问昨晚睡得怎样"
            },
            new RoutineEntry
            {
                Id = "morning_report",
                Time = "09:05",
                Action = "daily_report",
                Enabled = true
            },
            new RoutineEntry
            {
                Id = "lunch_reminder",
                Time = "12:00",
                Action = "reminder",
                Enabled = true,
                Instruction = "提醒吃午饭"
            },
            new RoutineEntry
            {
                Id = "evening_check",
                Time = "20:00",
                Action = "proactive_chat",
                Enabled = true,
                Instruction = "如果还在工作，关心提醒下班休息"
            },
            new RoutineEntry
            {
                Id = "goodnight",
                Time = "23:00",
                Action = "goodnight",
                Enabled = true,
                Instruction = "晚安提醒"
            }
        ];
    }
}

// ──────────────── 数据模型 ────────────────

/// <summary>
/// 日程条目（从 JSON 反序列化）
/// </summary>
public sealed class RoutineEntry
{
    public string Id { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string? Instruction { get; set; }
}

/// <summary>
/// 日程配置根对象（从 JSON 反序列化）
/// </summary>
public sealed class DailyRoutineConfig
{
    public bool Enabled { get; set; } = true;
    public int CheckIntervalSeconds { get; set; } = 60;
    public List<RoutineEntry> Schedule { get; set; } = [];
}
