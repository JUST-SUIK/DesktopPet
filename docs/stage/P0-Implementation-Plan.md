# P0 阶段实施文档

> **前置条件**：P0-Technical-Details.md 已批准
>
> **编写日期**：2026-06-03

---

## 实施总览

| 步骤 | 内容 | 预估耗时 | 依赖 |
|------|------|----------|------|
| Step 1 | 数据模型 + 配置 | 0.5 天 | 无 |
| Step 2 | ContextRetrievalService | 0.5 天 | Step 1 |
| Step 3 | ProactiveDialogueService | 1 天 | Step 1, 2 |
| Step 4 | DI 注册 + App.xaml.cs 接线 | 0.5 天 | Step 3 |
| Step 5 | DailyReportPromptBuilder（P0-B） | 0.5 天 | 无（可并行） |
| Step 6 | 单元测试 | 1 天 | Step 2, 3, 5 |
| Step 7 | 集成测试 + 手动验证 | 0.5 天 | Step 4, 6 |

**总计**：约 4-5 天

---

## Step 1：数据模型 + 配置

### 1.1 新增文件

**文件**：`src/DesktopPet.Shared/Models/ProactiveModels.cs`

```csharp
namespace DesktopPet.Shared.Models;

/// <summary>
/// 主动对话触发器类型
/// </summary>
public enum ProactiveTriggerType
{
    WorkTooLong,       // 连续工作过久
    Entertainment,     // 娱乐超时
    LateNightWork,     // 深夜工作
    WindowSwitching,   // 窗口频繁切换
    ReturnFromAway,    // 离开归来
    ConsecutiveDays    // 连续工作天数
}

/// <summary>
/// 触发优先级
/// </summary>
public enum ProactivePriority
{
    Low,
    Medium,
    High
}

/// <summary>
/// 触发器检查结果
/// </summary>
public record TriggerResult
{
    public ProactiveTriggerType Type { get; init; }
    public ProactivePriority Priority { get; init; }
    public double GlitchChance { get; init; }
    public string Instruction { get; init; } = string.Empty;
}

/// <summary>
/// 主动对话上下文（RAG 检索结果）
/// </summary>
public record ProactiveContext
{
    public string RecentApps { get; init; } = string.Empty;
    public string TodayScreenTime { get; init; } = string.Empty;
    public string CurrentTime { get; init; } = string.Empty;
    public int ConsecutiveWorkDays { get; init; }
    public string InputActivity { get; init; } = string.Empty;
    public bool WasAway { get; init; }
}

/// <summary>
/// 触发器运行时状态
/// </summary>
public class ProactiveTriggerState
{
    public ProactiveTriggerType Type { get; init; }
    public DateTime LastTriggered { get; set; } = DateTime.MinValue;
    public DateTime LastChecked { get; set; } = DateTime.MinValue;
    public int ConsecutiveCount { get; set; } = 0;
    public bool IsActive { get; set; } = false;
}
```

### 1.2 新增配置文件

**文件**：`config/proactive-triggers.json`

```json
{
  "ProactiveDialogue": {
    "Enabled": true,
    "PollIntervalSeconds": 30,
    "Triggers": {
      "WorkTooLong": {
        "Enabled": true,
        "ThresholdMinutes": 120,
        "CooldownMinutes": 30,
        "Priority": "High",
        "GlitchChance": 0.1
      },
      "Entertainment": {
        "Enabled": true,
        "ThresholdMinutes": 30,
        "CooldownMinutes": 15,
        "Priority": "High",
        "GlitchChance": 0.6
      },
      "LateNightWork": {
        "Enabled": true,
        "StartHour": 20,
        "CooldownMinutes": 60,
        "Priority": "Medium",
        "GlitchChance": 0.4
      },
      "WindowSwitching": {
        "Enabled": true,
        "ThresholdCount": 8,
        "WindowSeconds": 600,
        "CooldownMinutes": 15,
        "Priority": "Low",
        "GlitchChance": 0.3
      },
      "ReturnFromAway": {
        "Enabled": true,
        "ThresholdMinutes": 10,
        "CooldownMinutes": 30,
        "Priority": "Low",
        "GlitchChance": 0.5
      },
      "ConsecutiveDays": {
        "Enabled": true,
        "ThresholdDays": 5,
        "CooldownHours": 24,
        "Priority": "Low",
        "GlitchChance": 0.0
      }
    }
  }
}
```

### 1.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 新增类型无编译警告

---

## Step 2：ContextRetrievalService（RAG 的 R）

### 2.1 新增文件

**文件**：`src/DesktopPet.Modules.AI/Services/ContextRetrievalService.cs`

```csharp
namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 上下文检索服务 — 从各数据源检索用户行为数据，构造结构化上下文摘要
/// </summary>
public class ContextRetrievalService
{
    private readonly IRepository<AppUsage> _appUsageRepo;
    private readonly InputMonitor _inputMonitor;
    private readonly AwayDetector _awayDetector;
    private readonly IConfiguration _config;

    public ContextRetrievalService(
        IRepository<AppUsage> appUsageRepo,
        InputMonitor inputMonitor,
        AwayDetector awayDetector,
        IConfiguration config)
    {
        _appUsageRepo = appUsageRepo;
        _inputMonitor = inputMonitor;
        _awayDetector = awayDetector;
        _config = config;
    }

    /// <summary>
    /// 构造主动对话上下文
    /// </summary>
    public async Task<ProactiveContext> BuildContextAsync()
    {
        var recentApps = await GetRecentAppsSummary(TimeSpan.FromHours(2));
        var todayScreenTime = await GetTodayScreenTime();
        var currentTime = DateTime.Now.ToString("HH:mm");
        var workDays = await CalculateConsecutiveWorkDays();
        var inputActivity = $"{_inputMonitor.GetKeyPressRate():F1} 次/秒";

        return new ProactiveContext
        {
            RecentApps = recentApps,
            TodayScreenTime = todayScreenTime,
            CurrentTime = currentTime,
            ConsecutiveWorkDays = workDays,
            InputActivity = inputActivity,
            WasAway = _awayDetector.WasRecentlyAway
        };
    }

    /// <summary>
    /// 获取最近 N 小时的应用使用摘要（前 5 个）
    /// </summary>
    private async Task<string> GetRecentAppsSummary(TimeSpan period)
    {
        var cutoff = DateTime.Now - period;
        var usages = await _appUsageRepo.FindAsync(u => u.Timestamp > cutoff);

        var grouped = usages
            .GroupBy(u => u.AppName)
            .Select(g => new
            {
                App = g.Key,
                Duration = g.Sum(u => u.Duration.TotalMinutes)
            })
            .OrderByDescending(x => x.Duration)
            .Take(5)
            .ToList();

        if (grouped.Count == 0)
            return "无应用使用记录";

        return string.Join(", ", grouped.Select(x =>
            $"{x.App} ({x.Duration:F0}分钟)"));
    }

    /// <summary>
    /// 获取今日总屏幕时间
    /// </summary>
    private async Task<string> GetTodayScreenTime()
    {
        var today = DateTime.Today;
        var usages = await _appUsageRepo.FindAsync(u => u.Timestamp > today);
        var totalMinutes = usages.Sum(u => u.Duration.TotalMinutes);

        if (totalMinutes < 60)
            return $"{totalMinutes:F0} 分钟";
        return $"{totalMinutes / 60:F1} 小时";
    }

    /// <summary>
    /// 计算连续工作天数（简化：检查每天是否有 AppUsage 记录）
    /// </summary>
    private async Task<int> CalculateConsecutiveWorkDays()
    {
        int days = 0;
        var date = DateTime.Today;

        for (int i = 0; i < 30; i++)
        {
            var dayStart = date.AddDays(-i);
            var dayEnd = dayStart.AddDays(1);
            var hasUsage = (await _appUsageRepo.FindAsync(
                u => u.Timestamp >= dayStart && u.Timestamp < dayEnd)).Any();

            if (hasUsage)
                days++;
            else
                break;
        }

        return days;
    }
}
```

### 2.2 需要修改的现有文件

**文件**：`src/DesktopPet.Modules.Monitor/Monitors/AwayDetector.cs`

检查是否有 `WasRecentlyAway` 属性，如果没有需要新增：

```csharp
public bool WasRecentlyAway { get; private set; }
```

### 2.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 单元测试覆盖：空数据、正常数据、数据截断

---

## Step 3：ProactiveDialogueService（核心调度）

### 3.1 新增文件

**文件**：`src/DesktopPet.Modules.AI/Services/ProactiveDialogueService.cs`

```csharp
using System.Windows.Threading;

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

    private readonly Dictionary<ProactiveTriggerType, ProactiveTriggerState> _states = new();
    private Dictionary<ProactiveTriggerType, TriggerConfig> _triggerConfigs = new();

    public ProactiveDialogueService(
        ContextRetrievalService contextService,
        IAIService aiService,
        IInteractionService interactionService,
        IConfiguration config)
    {
        _contextService = contextService;
        _aiService = aiService;
        _interactionService = interactionService;
        _config = config;

        // 初始化所有触发器状态
        foreach (ProactiveTriggerType type in Enum.GetValues<ProactiveTriggerType>())
        {
            _states[type] = new ProactiveTriggerState { Type = type };
        }

        // 加载配置
        LoadConfig();

        // 初始化轮询定时器
        _pollTimer = new DispatcherTimer();
        _pollTimer.Interval = TimeSpan.FromSeconds(GetPollInterval());
        _pollTimer.Tick += OnPoll;
    }

    public void Start() => _pollTimer.Start();
    public void Stop() => _pollTimer.Stop();

    public void ReloadConfig()
    {
        LoadConfig();
        _pollTimer.Interval = TimeSpan.FromSeconds(GetPollInterval());
    }

    // ──────────────── 核心轮询 ────────────────

    private async void OnPoll(object? sender, EventArgs e)
    {
        try
        {
            // 1. 检查所有触发器
            var candidates = CheckAllTriggers()
                .Where(t => !IsCoolingDown(t.Type))
                .OrderByDescending(t => t.Priority)
                .ToList();

            if (candidates.Count == 0) return;

            // 2. 取最高优先级的触发器
            var triggered = candidates.First();

            // 3. RAG: 检索上下文
            var context = await _contextService.BuildContextAsync();

            // 4. 构造 Prompt
            var systemPrompt = BuildSystemPrompt(triggered.GlitchChance);
            var userPrompt = BuildUserPrompt(triggered, context);

            // 5. AI 生成台词
            var messages = new List<ChatMessage>
            {
                new("system", systemPrompt),
                new("user", userPrompt)
            };
            var line = await _aiService.ChatAsync(messages);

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

    private List<TriggerResult> CheckAllTriggers()
    {
        var results = new List<TriggerResult>();

        CheckWorkTooLong(results);
        CheckEntertainment(results);
        CheckLateNightWork(results);
        CheckWindowSwitching(results);
        CheckReturnFromAway(results);
        CheckConsecutiveDays(results);

        return results;
    }

    private void CheckWorkTooLong(List<TriggerResult> results)
    {
        var cfg = GetTriggerConfig("WorkTooLong");
        if (cfg == null || !cfg.Enabled) return;

        // 逻辑：当前应用非娱乐 + 持续时间 ≥ 阈值
        // 需要从 AppMonitor 获取当前应用信息
        // 简化：检查最近的应用记录
        var state = _states[ProactiveTriggerType.WorkTooLong];
        state.IsActive = true; // 具体判断逻辑在 Step 3 详细实现

        if (state.IsActive && state.ConsecutiveCount * 30 >= cfg.ThresholdMinutes * 60)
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

        // 逻辑：当前应用是娱乐类 + 持续时间 ≥ 阈值
        // 需要从 AppMonitor 获取当前应用并判断类别
        // 具体实现在 Step 3 详细版本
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
        // 逻辑：从 InputMonitor 获取窗口切换频率
        // 具体实现在 Step 3 详细版本
    }

    private void CheckReturnFromAway(List<TriggerResult> results)
    {
        // 逻辑：订阅 UserReturnedEvent，记录回来时间
        // 具体实现在 Step 3 详细版本
    }

    private void CheckConsecutiveDays(List<TriggerResult> results)
    {
        // 逻辑：从 ContextRetrievalService 获取连续工作天数
        // 具体实现在 Step 3 详细版本
    }

    // ──────────────── Prompt 构造 ────────────────

    private string BuildSystemPrompt(double glitchChance)
    {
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

        return (DateTime.Now - state.LastTriggered).TotalMinutes < cfg.CooldownMinutes;
    }

    private int GetPollInterval()
    {
        return _config.Get<int>("ProactiveDialogue.PollIntervalSeconds", 30);
    }

    private void LoadConfig()
    {
        // 从 JSON 配置文件加载触发器参数
        // 具体实现在 Step 3 详细版本
    }

    private TriggerConfig? GetTriggerConfig(string name)
    {
        return _triggerConfigs.GetValueOrDefault(
            Enum.Parse<ProactiveTriggerType>(name));
    }
}

// ──────────────── 配置模型 ────────────────

public class TriggerConfig
{
    public bool Enabled { get; set; } = true;
    public int ThresholdMinutes { get; set; }
    public int ThresholdCount { get; set; }
    public int ThresholdDays { get; set; }
    public int CooldownMinutes { get; set; }
    public int CooldownHours { get; set; }
    public int StartHour { get; set; }
    public int WindowSeconds { get; set; }
    public ProactivePriority Priority { get; set; }
    public double GlitchChance { get; set; }
}
```

### 3.2 关键实现要点

1. **`async void OnPoll`**：DispatcherTimer 的 Tick 事件只能用 `async void`，内部用 try-catch 包裹
2. **冷却检查**：在触发前检查 `LastTriggered + Cooldown < Now`
3. **优先级仲裁**：多个触发器同时满足时，只取最高优先级的一个
4. **错误处理**：AI 调用失败时不崩溃，静默跳过本轮

### 3.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 手动测试：将阈值改为 1 分钟，打开 B 站等待触发

---

## Step 4：DI 注册 + App.xaml.cs 接线

### 4.1 修改文件

**文件**：`src/DesktopPet.Modules.AI/AIModule.cs`

在 `Initialize()` 方法中新增：

```csharp
// 主动对话服务
var appUsageRepo = ...; // 需要注入 IRepository<AppUsage>
var inputMonitor = ...; // 需要从 MonitorModule 获取
var awayDetector = ...; // 需要从 MonitorModule 获取

ContextRetrievalService = new ContextRetrievalService(
    appUsageRepo, inputMonitor, awayDetector, _config);

ProactiveDialogueService = new ProactiveDialogueService(
    ContextRetrievalService, AIService, interactionService, _config);

ProactiveDialogueService.Start();
```

**文件**：`src/DesktopPet.Application/App.xaml.cs`

在 `OnStartup` 中新增接线：

```csharp
// 主动对话
_aiModule.ProactiveDialogueService?.Start();
```

在 `OnExit` 中新增清理：

```csharp
_aiModule.ProactiveDialogueService?.Stop();
```

### 4.2 依赖注入调整

AIModule 需要新增以下依赖：
- `IRepository<AppUsage>` — 应用使用数据
- `InputMonitor` — 键鼠监控（从 MonitorModule 获取）
- `AwayDetector` — 离开检测（从 MonitorModule 获取）

### 4.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 启动后控制台显示 `[Proactive] Service started`
- [ ] 等待 30 秒后控制台显示轮询日志

---

## Step 5：DailyReportPromptBuilder（P0-B）

### 5.1 新增文件

**文件**：`src/DesktopPet.Modules.AI/Services/DailyReportPromptBuilder.cs`

```csharp
namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// 日报 Prompt 构造器 — 用 Ordis 人格生成日报
/// </summary>
public class DailyReportPromptBuilder
{
    private static readonly Random _random = new();

    /// <summary>
    /// 构造 System Prompt
    /// </summary>
    public string BuildSystemPrompt()
    {
        var glitchChance = 0.1; // 日报场景 10% glitch 概率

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
        return $"""
            Operator 今日数据：
            - 屏幕时间：{data.TotalScreenTime}
            - 工作时间：{data.WorkTime}
            - 娱乐时间：{data.EntertainmentTime}
            - Top 应用：{data.TopApps}
            - 当前时间：{DateTime.Now:HH:mm}
            - 连续工作天数：{data.ConsecutiveWorkDays} 天

            请用 Ordis 的口吻写今日战报。
            """;
    }
}
```

### 5.2 修改现有文件

**文件**：`src/DesktopPet.Modules.AI/Services/DailyReportService.cs`

改造 `GenerateReportAsync()` 方法：

```csharp
// 现有代码：
// var response = await _aiService.GenerateDailyReportAsync(reportData);

// 改为：
var promptBuilder = new DailyReportPromptBuilder();
var systemPrompt = promptBuilder.BuildSystemPrompt();
var userPrompt = promptBuilder.BuildUserPrompt(reportData);

var messages = new List<ChatMessage>
{
    new("system", systemPrompt),
    new("user", userPrompt)
};
var response = await _aiService.ChatAsync(messages);
```

### 5.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 手动触发日报生成，输出为 Ordis 风格
- [ ] 单元测试覆盖 prompt 构造逻辑

---

## Step 6：单元测试

### 6.1 新增测试文件

**文件**：`tests/DesktopPet.AI.Tests/ProactiveDialogueServiceTests.cs`

```csharp
public class ProactiveDialogueServiceTests
{
    // 测试用例：
    [Fact] CheckWorkTooLong_刚好达到阈值_应返回触发结果
    [Fact] CheckWorkTooLong_未达阈值_应返回空
    [Fact] CheckWorkTooLong_冷却期内_应被过滤
    [Fact] CheckMultipleTriggers_同时满足_取最高优先级
    [Fact] CheckEntertainment_切回工作应用_应重置计时
}
```

**文件**：`tests/DesktopPet.AI.Tests/ContextRetrievalServiceTests.cs`

```csharp
public class ContextRetrievalServiceTests
{
    // 测试用例：
    [Fact] BuildContextAsync_无应用数据_返回空摘要
    [Fact] BuildContextAsync_正常数据_返回正确摘要
    [Fact] BuildContextAsync_应用过多_截断到前5个
    [Fact] GetRecentAppsSummary_超过2小时的数据_不包含
}
```

**文件**：`tests/DesktopPet.AI.Tests/DailyReportPromptBuilderTests.cs`

```csharp
public class DailyReportPromptBuilderTests
{
    // 测试用例：
    [Fact] BuildSystemPrompt_包含Ordis人格描述
    [Fact] BuildSystemPrompt_包含glitch概率
    [Fact] BuildUserPrompt_包含所有数据字段
    [Fact] BuildUserPrompt_数据为空时不崩溃
}
```

### 6.2 验证标准

- [ ] 所有新增测试通过
- [ ] 测试覆盖率 ≥ 80%
- [ ] `dotnet test` 全量通过（含原有 164 个测试）

---

## Step 7：集成测试 + 手动验证

### 7.1 集成测试

**文件**：`tests/DesktopPet.E2E.Tests/ProactiveDialogueE2ETests.cs`

```csharp
// 端到端测试：模拟完整流程
[Fact] ProactiveDialogue_完整流程_触发→检索→生成→显示
```

### 7.2 手动验证清单

| # | 验证项 | 操作 | 预期结果 | 通过 |
|---|--------|------|----------|------|
| 1 | 娱乐提醒 | 打开 B 站看 1 分钟（测试阈值） | 宠物冒泡 + TTS 播报 Ordis 风格台词 | ⬜ |
| 2 | 工作提醒 | 连续工作 2 分钟（测试阈值） | 宠物提醒休息 | ⬜ |
| 3 | 深夜提醒 | 修改系统时间到 21:00 | 宠物表达担忧 | ⬜ |
| 4 | Glitch 触发 | 娱乐超时时观察 | 10% 概率出现 glitch 格式台词 | ⬜ |
| 5 | 冷却机制 | 触发后立即再等待 | 同一触发器在冷却期内不重复 | ⬜ |
| 6 | UI 不卡顿 | 触发时操作鼠标 | 鼠标正常移动 | ⬜ |
| 7 | 日报风格 | 手动触发日报 | 输出为 Ordis 口吻 | ⬜ |

### 7.3 测试阈值配置

为了方便手动测试，临时修改 `proactive-triggers.json`：

```json
{
  "WorkTooLong": { "ThresholdMinutes": 2, "CooldownMinutes": 1 },
  "Entertainment": { "ThresholdMinutes": 1, "CooldownMinutes": 1 }
}
```

测试完成后恢复正式值。

---

## 实施检查清单

- [ ] Step 1: 数据模型 + 配置完成
- [ ] Step 2: ContextRetrievalService 完成
- [ ] Step 3: ProactiveDialogueService 完成
- [ ] Step 4: DI 注册 + 接线完成
- [ ] Step 5: DailyReportPromptBuilder 完成
- [ ] Step 6: 单元测试全部通过
- [ ] Step 7: 集成测试 + 手动验证通过
- [ ] 恢复正式阈值配置
- [ ] `dotnet test` 全量通过
- [ ] 代码审查通过
