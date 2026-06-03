# P2 阶段实施文档

> **前置条件**：P2-Technical-Details.md 已批准，P0 + P1 全部完成
>
> **编写日期**：2026-06-03

---

## 实施总览

| 步骤 | 内容 | 预估耗时 | 依赖 |
|------|------|----------|------|
| Step 1 | PetState 枚举 + PetStateMachine | 0.5 天 | 无 |
| Step 2 | DailyRoutineEngine + 配置文件 | 1 天 | 无 |
| Step 3 | App.xaml.cs 接线 + 状态转换行为 | 0.5 天 | Step 1, 2 |
| Step 4 | Prompt 模板（routine_*） | 0.5 天 | Step 1 |
| Step 5 | 单元测试 + 边界测试 | 0.5 天 | Step 1, 2 |
| Step 6 | 集成测试 + 手动验证 | 0.5 天 | Step 3, 4, 5 |

**总计**：约 3.5 天

---

## Step 1：PetState 枚举 + PetStateMachine

### 1.1 新增枚举

**文件**：`src/DesktopPet.Shared/Enums/PetState.cs`

```csharp
namespace DesktopPet.Shared.Enums;

public enum PetState
{
    Sleeping,       // 睡觉（23:00 - 09:00）
    Idle,           // 空闲（默认）
    Working,        // 陪伴工作
    Entertaining,   // 陪伴娱乐
    Away            // 用户离开
}
```

### 1.2 新增状态机

**文件**：`src/DesktopPet.Shared/Models/PetStateMachine.cs`

```csharp
namespace DesktopPet.Shared.Models;

public class PetStateMachine
{
    public PetState CurrentState { get; private set; } = PetState.Idle;
    public DateTime LastStateChange { get; private set; } = DateTime.Now;

    public event EventHandler<PetStateChangedEventArgs>? StateChanged;

    // 由 AppChangedEvent 驱动
    public void OnAppChanged(string appName) { ... }

    // 由 UserLeftEvent 驱动
    public void OnUserLeft() { ... }

    // 由 UserReturnedEvent 驱动
    public void OnUserReturned() { ... }

    // 由定时器每分钟调用，检查时间相关状态
    public void CheckTimeBasedState() { ... }

    private void TransitionTo(PetState newState) { ... }
}

public record PetStateChangedEventArgs(
    PetState OldState,
    PetState NewState,
    string? TriggerAppName = null
);
```

### 1.3 状态转换逻辑

```
OnAppChanged(appName):
  if IsEntertainmentApp(appName):
    if CurrentState != Entertaining: TransitionTo(Entertaining)
  else:
    if CurrentState != Working: TransitionTo(Working)

OnUserLeft():
  if CurrentState != Away: TransitionTo(Away)

OnUserReturned():
  if CurrentState == Away:
    // 根据当前时间决定回到哪个状态
    if IsSleepingTime(): TransitionTo(Sleeping)
    else: TransitionTo(Idle)

CheckTimeBasedState():
  if IsSleepingTime() && CurrentState != Sleeping && CurrentState != Away:
    TransitionTo(Sleeping)
  if !IsSleepingTime() && CurrentState == Sleeping:
    TransitionTo(Idle)
```

### 1.4 验证标准

- [ ] `dotnet build` 通过
- [ ] 5 种状态枚举存在
- [ ] 状态转换逻辑正确

---

## Step 2：DailyRoutineEngine + 配置文件

### 2.1 新增配置文件

**文件**：`config/daily-routine.json`

按 P2-Technical-Details 2.3 节的结构创建。

### 2.2 新增引擎

**文件**：`src/DesktopPet.Modules/DesktopPet.AI/Services/DailyRoutineEngine.cs`

```csharp
namespace DesktopPet.Modules.DesktopPet.AI.Services;

public class DailyRoutineEngine
{
    private readonly DispatcherTimer _timer;
    private readonly IAIService _aiService;
    private readonly IInteractionService _interactionService;
    private readonly DailyReportService _dailyReportService;
    private readonly IConfiguration _config;

    private List<RoutineEntry> _schedule = new();
    private HashSet<string> _triggeredToday = new();

    public DailyRoutineEngine(
        IAIService aiService,
        IInteractionService interactionService,
        DailyReportService dailyReportService,
        IConfiguration config)
    {
        _aiService = aiService;
        _interactionService = interactionService;
        _dailyReportService = dailyReportService;
        _config = config;

        LoadSchedule();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(GetCheckInterval())
        };
        _timer.Tick += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();
    public void Reload() => LoadSchedule();

    private async void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var currentTime = now.ToString("HH:mm");

        // 每天 00:00 重置
        if (now.Hour == 0 && now.Minute == 0 && _triggeredToday.Count > 0)
        {
            _triggeredToday.Clear();
        }

        foreach (var entry in _schedule)
        {
            if (!entry.Enabled) continue;
            if (entry.Time != currentTime) continue;
            if (_triggeredToday.Contains(entry.Id)) continue;

            _triggeredToday.Add(entry.Id);
            await ExecuteAction(entry);
        }
    }

    private async Task ExecuteAction(RoutineEntry entry)
    {
        try
        {
            switch (entry.Action)
            {
                case "greeting":
                case "proactive_chat":
                case "reminder":
                case "goodnight":
                    var prompt = BuildPrompt(entry);
                    var response = await _aiService.ChatWithPromptAsync(
                        prompt.SystemPrompt, prompt.UserPrompt);
                    _interactionService.ShowDialogue(response, TimeSpan.FromSeconds(5));
                    break;

                case "daily_report":
                    await _dailyReportService.GenerateTodayReportAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DailyRoutine] Error executing {entry.Id}: {ex.Message}");
        }
    }
}

public class RoutineEntry
{
    public string Id { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string? Instruction { get; set; }
}

public class DailyRoutineConfig
{
    public bool Enabled { get; set; } = true;
    public int CheckIntervalSeconds { get; set; } = 60;
    public List<RoutineEntry> Schedule { get; set; } = new();
}
```

### 2.3 验证标准

- [ ] `dotnet build` 通过
- [ ] 配置文件可正确解析
- [ ] 引擎可启动和停止

---

## Step 3：App.xaml.cs 接线 + 状态转换行为

### 3.1 注册 DailyRoutineEngine

在 `App.xaml.cs` 的 `ConfigureServices` 中：

```csharp
services.AddSingleton<DailyRoutineEngine>();
```

### 3.2 接线 PetStateMachine

在 `OnStartup` 中：

```csharp
// 状态机
var stateMachine = new PetStateMachine();
stateMachine.StateChanged += async (_, args) =>
{
    // 情绪变化
    var emotion = args.NewState switch
    {
        PetState.Sleeping => EmotionType.Sleeping,
        PetState.Idle => EmotionType.Idle,
        PetState.Working => EmotionType.Thinking,
        PetState.Entertaining => EmotionType.Happy,
        PetState.Away => EmotionType.Sleeping,
        _ => EmotionType.Idle
    };
    _petModule?.EmotionService?.SetEmotion(emotion);

    // AI 台词（重要转换）
    if (ShouldGenerateAILine(args))
    {
        var line = await GenerateStateChangeLine(args);
        if (!string.IsNullOrEmpty(line))
            _petModule?.InteractionService?.ShowDialogue(line, TimeSpan.FromSeconds(4));
    }
};

// 订阅事件
eventBus.Subscribe<AppChangedEvent>(e => stateMachine.OnAppChanged(e.AppName));
eventBus.Subscribe<UserLeftEvent>(_ => stateMachine.OnUserLeft());
eventBus.Subscribe<UserReturnedEvent>(_ => stateMachine.OnUserReturned());

// 启动引擎
var routineEngine = _serviceProvider.GetRequiredService<DailyRoutineEngine>();
routineEngine.Start();
```

### 3.3 验证标准

- [ ] 启动后状态机正常工作
- [ ] 切换应用时状态变化
- [ ] 日常作息按时间触发

---

## Step 4：Prompt 模板

### 4.1 新增模板

在 `config/prompt-templates.json` 中新增：

```json
"routine_greeting": {
  "Id": "routine_greeting",
  "Description": "早安问候",
  "SystemPrompt": "你是 {characterName}，{characterDescription}。...",
  "UserPrompt": "现在是早上 {currentTime}。请用 {characterName} 的口吻问候 Operator 早安。",
  "Variables": ["characterName", "characterDescription", "currentTime"]
},
"routine_evening": { ... },
"routine_goodnight": { ... },
"routine_reminder": { ... },
"state_return": { ... }
```

### 4.2 验证标准

- [ ] 模板可正确加载
- [ ] 变量插值正确

---

## Step 5：单元测试 + 边界测试

### 5.1 新增测试文件

**文件**：`tests/DesktopPet.Core.Tests/PetStateMachineTests.cs`

```csharp
public class PetStateMachineTests
{
    [Fact] InitialState_ShouldBeIdle
    [Fact] OnAppChanged_WorkApp_ShouldTransitionToWorking
    [Fact] OnAppChanged_EntertainmentApp_ShouldTransitionToEntertaining
    [Fact] OnUserLeft_ShouldTransitionToAway
    [Fact] OnUserReturned_FromAway_ShouldTransitionToIdle
    [Fact] OnUserReturned_DuringSleepTime_ShouldTransitionToSleeping
    [Fact] CheckTimeBasedState_SleepTime_ShouldTransitionToSleeping
    [Fact] CheckTimeBasedState_WakeTime_FromSleeping_ShouldTransitionToIdle
    [Fact] StateChanged_ShouldFireEvent
    [Fact] SameState_ShouldNotFireEvent
}
```

**文件**：`tests/DesktopPet.AI.Tests/DailyRoutineEngineTests.cs`

```csharp
public class DailyRoutineEngineTests
{
    [Fact] LoadSchedule_ValidJson_ShouldLoad
    [Fact] LoadSchedule_EmptySchedule_ShouldNotThrow
    [Fact] OnTick_MatchingTime_ShouldTrigger
    [Fact] OnTick_AlreadyTriggered_ShouldNotRepeat
    [Fact] OnTick_Midnight_ShouldResetTriggeredSet
    [Fact] OnTick_DisabledEntry_ShouldNotTrigger
}
```

### 5.2 验证标准

- [ ] 所有新增测试通过
- [ ] `dotnet test` 全量通过

---

## Step 6：集成测试 + 手动验证

### 6.1 手动验证清单

| # | 验证项 | 操作 | 预期结果 | 通过 |
|---|--------|------|----------|------|
| 1 | 状态机：工作 | 打开 VSCode | 控制台显示状态变为 Working | ⬜ |
| 2 | 状态机：娱乐 | 打开 B 站 | 状态变为 Entertaining | ⬜ |
| 3 | 状态机：离开 | 离开电脑 5 分钟 | 状态变为 Away | ⬜ |
| 4 | 状态机：回来 | 回来操作 | 状态恢复 + 问候 | ⬜ |
| 5 | 作息：早安 | 等到 09:00 或改系统时间 | 气泡问候 + TTS | ⬜ |
| 6 | 作息：午饭 | 等到 12:00 或改系统时间 | 提醒吃午饭 | ⬜ |
| 7 | 作息：晚安 | 等到 23:00 或改系统时间 | 晚安提醒 | ⬜ |
| 8 | 不重复 | 同一时间点等待 2 分钟 | 只触发一次 | ⬜ |
| 9 | 配置修改 | 改 daily-routine.json → 重启 | 使用新时间 | ⬜ |
| 10 | UI 不卡顿 | 触发时操作鼠标 | 鼠标正常移动 | ⬜ |

### 6.2 验证标准

- [ ] 所有手动验证项通过
- [ ] `dotnet test` 全量通过

---

## 实施检查清单

- [ ] Step 1: PetState 枚举 + PetStateMachine 完成
- [ ] Step 2: DailyRoutineEngine + 配置文件完成
- [ ] Step 3: App.xaml.cs 接线完成
- [ ] Step 4: Prompt 模板完成
- [ ] Step 5: 单元测试全部通过
- [ ] Step 6: 集成测试 + 手动验证通过
- [ ] `dotnet test` 全量通过
- [ ] 代码审查通过
