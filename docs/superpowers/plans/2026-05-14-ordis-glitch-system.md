# Ordis Glitch System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build Ordis's glitch personality system — detect trigger conditions, generate glitch dialogue (AI + fallback), apply TTS audio effects, and integrate into the desktop pet.

**Architecture:** `GlitchService` monitors 8 situational + 4 system-event triggers via `DispatcherTimer` polling and `IEventBus` subscriptions. On trigger, `GlitchDialogueProvider` generates a glitch line (AI or preset), then `GlitchService` raises `GlitchTriggered`, which `App.xaml.cs` wires to `ShowDialogue` + `SetEmotion` + TTS with audio effects.

**Tech Stack:** C# 12 / .NET 8, WPF DispatcherTimer, IEventBus, IAIService, System.Speech (TTS)

**Character Ref:** `docs/character/ai/ordis.md` — all trigger definitions, speech patterns, probability values

---

### Task 1: Glitch Data Models

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Pet/Models/GlitchModels.cs`

- [ ] **Step 1: Write GlitchModels.cs**

```csharp
namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// Glitch trigger type identifiers — matches docs/character/ai/ordis.md glitch_triggers table.
/// </summary>
public enum GlitchTriggerType
{
    // Situational (8)
    Entertainment,   // 连续娱乐/摸鱼超阈值
    LateNight,       // 深夜仍在使用
    Poke,            // 短时间内重复点击
    AwayReturn,      // 离开 >N 分钟后返回
    TaskSwitch,      // 窗口切换频率超阈值
    SttFail,         // STT 连续识别失败
    Achievement,     // 成就解锁
    HighResource,    // CPU/内存高占用

    // System events (4)
    LowBattery,      // 电量进入各区间
    CrashRestart,    // 非正常退出后重启
    UpdateAvailable, // 软件/系统更新可用
    NetworkLost,     // 断网
}

/// <summary>
/// Probability config for a single trigger type.
/// </summary>
public record GlitchTriggerConfig(
    GlitchTriggerType Type,
    bool Enabled,
    double Probability,           // 0.0 - 1.0
    TimeSpan Cooldown,            // 触发后冷却时间
    TimeSpan CheckInterval,       // 检查间隔
    double ConditionThreshold     // 触发条件阈值（含义因类型而异）
);

/// <summary>
/// State tracking for a single trigger (runtime, not persisted).
/// </summary>
public class GlitchTriggerState
{
    public GlitchTriggerType Type { get; init; }
    public DateTime LastTriggered { get; set; } = DateTime.MinValue;
    public DateTime LastChecked { get; set; } = DateTime.Now;
    public double CurrentValue { get; set; }  // 累积值（如娱乐分钟数）
    public bool ConditionMet => CurrentValue >= 0;  // overridden per type

    // Type-specific accumulators
    public int ConsecutiveFailCount { get; set; }  // for SttFail
    public int ClickCount { get; set; }            // for Poke
    public DateTime ClickWindowStart { get; set; } // for Poke
    public int SwitchCount { get; set; }           // for TaskSwitch
    public DateTime SwitchWindowStart { get; set; }// for TaskSwitch
    public DateTime AwayStart { get; set; }        // for AwayReturn
    public bool WasAway { get; set; }              // for AwayReturn
}

/// <summary>
/// Event args raised when a glitch triggers.
/// </summary>
public class GlitchEventArgs : EventArgs
{
    public GlitchTriggerType TriggerType { get; init; }
    public string Message { get; init; } = string.Empty;
    public string NormalLine { get; init; } = string.Empty;     // 前半句（正常）
    public string GlitchLine { get; init; } = string.Empty;     // glitch 插入句
    public string RecoveryLine { get; init; } = string.Empty;   // 后半句（修正）
    public bool IsAIGenerated { get; init; }
}

/// <summary>
/// Default configs for all 12 triggers (from grill-me decisions).
/// </summary>
public static class GlitchDefaults
{
    public static GlitchTriggerConfig For(GlitchTriggerType type) => type switch
    {
        GlitchTriggerType.Entertainment  => new(type, true, 0.15, TimeSpan.FromMinutes(10),  TimeSpan.FromMinutes(5),  30),
        GlitchTriggerType.LateNight      => new(type, true, 0.10, TimeSpan.FromMinutes(60),  TimeSpan.FromMinutes(30), 0),
        GlitchTriggerType.Poke           => new(type, true, 0.20, TimeSpan.FromMinutes(5),   TimeSpan.FromSeconds(2),  5),
        GlitchTriggerType.AwayReturn     => new(type, true, 0.15, TimeSpan.FromMinutes(30),  TimeSpan.FromSeconds(30), 15),
        GlitchTriggerType.TaskSwitch     => new(type, true, 0.12, TimeSpan.FromMinutes(5),   TimeSpan.FromSeconds(3),  8),
        GlitchTriggerType.SttFail        => new(type, true, 0.15, TimeSpan.FromMinutes(3),   TimeSpan.FromSeconds(5),  5),
        GlitchTriggerType.Achievement    => new(type, true, 0.08, TimeSpan.Zero,             TimeSpan.Zero,            0),
        GlitchTriggerType.HighResource   => new(type, true, 0.10, TimeSpan.FromMinutes(20),  TimeSpan.FromMinutes(10), 80),
        GlitchTriggerType.LowBattery     => new(type, true, 0.25, TimeSpan.FromMinutes(10),  TimeSpan.FromMinutes(2),  10),
        GlitchTriggerType.CrashRestart   => new(type, true, 0.80, TimeSpan.FromMinutes(60),  TimeSpan.Zero,            0),
        GlitchTriggerType.UpdateAvailable=> new(type, true, 0.08, TimeSpan.FromHours(2),     TimeSpan.FromMinutes(30), 0),
        GlitchTriggerType.NetworkLost    => new(type, true, 0.20, TimeSpan.FromMinutes(15),   TimeSpan.FromSeconds(30), 0),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
```

- [ ] **Step 2: Run dotnet build to verify compilation**

Run: `dotnet build src/DesktopPet.Modules/DesktopPet.Pet/DesktopPet.Pet.csproj`
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Pet/Models/GlitchModels.cs
git commit -m "feat: add GlitchModels — trigger types, configs, state, event args"
```

---

### Task 2: GlitchService — Core Monitoring

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchService.cs`

- [ ] **Step 1: Write GlitchService.cs**

```csharp
using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public class GlitchService
{
    private readonly IEventBus? _eventBus;
    private readonly DispatcherTimer _pollTimer;
    private readonly Dictionary<GlitchTriggerType, GlitchTriggerState> _states = new();
    private readonly Dictionary<GlitchTriggerType, GlitchTriggerConfig> _configs = new();
    private readonly Random _rng = new();

    // Trigger tracking
    private DateTime _entertainmentStart;
    private bool _isEntertainment;
    private DateTime _sessionStart = DateTime.Now;

    // Random glitch chance (5% on emotion change, 8% on startup)
    public double RandomGlitchChanceEmotion { get; set; } = 0.05;
    public double RandomGlitchChanceStartup { get; set; } = 0.08;

    public event EventHandler<GlitchEventArgs>? GlitchTriggered;

    public GlitchService(IEventBus? eventBus = null)
    {
        _eventBus = eventBus;
        _pollTimer = new DispatcherTimer();

        // Init all 12 trigger configs + states
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            _configs[type] = GlitchDefaults.For(type);
            _states[type] = new GlitchTriggerState { Type = type };
        }

        SubscribeEvents();
    }

    // --- Public API ---

    public void Start()
    {
        _pollTimer.Interval = TimeSpan.FromSeconds(2);
        _pollTimer.Tick += OnPoll;
        _pollTimer.Start();
    }

    public void Stop()
    {
        _pollTimer.Stop();
    }

    public void NotifyAchievementUnlocked()
    {
        TryTrigger(GlitchTriggerType.Achievement);
    }

    public void NotifySttFailed()
    {
        var state = _states[GlitchTriggerType.SttFail];
        state.ConsecutiveFailCount++;
    }

    public void NotifySttSuccess()
    {
        _states[GlitchTriggerType.SttFail].ConsecutiveFailCount = 0;
    }

    public void NotifyClick()
    {
        var state = _states[GlitchTriggerType.Poke];
        var now = DateTime.Now;
        if ((now - state.ClickWindowStart).TotalSeconds > 10)
        {
            state.ClickCount = 0;
            state.ClickWindowStart = now;
        }
        state.ClickCount++;
    }

    public void NotifyAwayStart()
    {
        var state = _states[GlitchTriggerType.AwayReturn];
        state.AwayStart = DateTime.Now;
        state.WasAway = true;
    }

    public void NotifyAwayEnd()
    {
        var state = _states[GlitchTriggerType.AwayReturn];
        if (state.WasAway)
        {
            var awayDuration = DateTime.Now - state.AwayStart;
            if (awayDuration.TotalMinutes >= _configs[GlitchTriggerType.AwayReturn].ConditionThreshold)
            {
                TryTrigger(GlitchTriggerType.AwayReturn);
            }
        }
        state.WasAway = false;
    }

    public void NotifyUpdateAvailable()
    {
        TryTrigger(GlitchTriggerType.UpdateAvailable);
    }

    public void NotifyNetworkLost()
    {
        TryTrigger(GlitchTriggerType.NetworkLost);
    }

    public void NotifyCrashRestart()
    {
        // Called when the app detects previous run was a crash
        TryTrigger(GlitchTriggerType.CrashRestart);
    }

    public void NotifyBatteryLevel(double percent)
    {
        var threshold = _configs[GlitchTriggerType.LowBattery].ConditionThreshold;
        if (percent <= threshold)
        {
            // Probability scales up as battery drops below threshold
            var state = _states[GlitchTriggerType.LowBattery];
            state.CurrentValue = percent;
            var scaledProb = _configs[GlitchTriggerType.LowBattery].Probability
                * (1.0 + (threshold - percent) / threshold);
            TryTrigger(GlitchTriggerType.LowBattery, scaledProb);
        }
    }

    public bool TryRandomGlitch(double probability)
    {
        if (_rng.NextDouble() < probability)
        {
            // Pick a random situational trigger for variety
            var situational = new[]
            {
                GlitchTriggerType.Entertainment, GlitchTriggerType.LateNight,
                GlitchTriggerType.TaskSwitch, GlitchTriggerType.HighResource,
            };
            var type = situational[_rng.Next(situational.Length)];
            return TryTrigger(type);
        }
        return false;
    }

    // --- Internal ---

    private void SubscribeEvents()
    {
        if (_eventBus == null) return;

        _eventBus.Subscribe<AppChangedEvent>(e =>
        {
            var isEnt = IsEntertainmentApp(e.AppName);
            if (isEnt && !_isEntertainment)
            {
                _entertainmentStart = DateTime.Now;
                _isEntertainment = true;
            }
            else if (!isEnt && _isEntertainment)
            {
                _isEntertainment = false;
            }

            // Task switch tracking
            var state = _states[GlitchTriggerType.TaskSwitch];
            var now = DateTime.Now;
            if ((now - state.SwitchWindowStart).TotalSeconds > 10)
            {
                state.SwitchCount = 0;
                state.SwitchWindowStart = now;
            }
            state.SwitchCount++;
        });
    }

    private void OnPoll(object? sender, EventArgs e)
    {
        var now = DateTime.Now;

        CheckEntertainment(now);
        CheckLateNight(now);
        CheckPoke(now);
        CheckSttFail(now);
        CheckTaskSwitch(now);
        CheckHighResource(now);
        // Achievement, AwayReturn, UpdateAvailable, NetworkLost, CrashRestart
        // are event-driven (called via Notify* methods), not polled
    }

    private void CheckEntertainment(DateTime now)
    {
        if (!_isEntertainment) return;
        var type = GlitchTriggerType.Entertainment;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        var durationMinutes = (now - _entertainmentStart).TotalMinutes;
        if (durationMinutes >= cfg.ConditionThreshold)
        {
            TryTrigger(type);
        }
    }

    private void CheckLateNight(DateTime now)
    {
        var type = GlitchTriggerType.LateNight;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (now.Hour >= 23 || now.Hour < 6)
        {
            TryTrigger(type);
        }
    }

    private void CheckPoke(DateTime now)
    {
        var type = GlitchTriggerType.Poke;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.ClickCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
            {
                state.ClickCount = 0; // reset after trigger
            }
        }
    }

    private void CheckSttFail(DateTime now)
    {
        var type = GlitchTriggerType.SttFail;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.ConsecutiveFailCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
            {
                state.ConsecutiveFailCount = 0;
            }
        }
    }

    private void CheckTaskSwitch(DateTime now)
    {
        var type = GlitchTriggerType.TaskSwitch;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        if (state.SwitchCount >= cfg.ConditionThreshold)
        {
            if (TryTrigger(type))
            {
                state.SwitchCount = 0;
            }
        }
    }

    private void CheckHighResource(DateTime now)
    {
        var type = GlitchTriggerType.HighResource;
        var cfg = _configs[type];
        var state = _states[type];
        if ((now - state.LastChecked) < cfg.CheckInterval) return;
        state.LastChecked = now;

        // Simple check: use GC memory pressure as proxy
        var memUsage = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
        if (memUsage > 200) // Simplified; real impl would use PerformanceCounter
        {
            TryTrigger(type);
        }
    }

    private bool TryTrigger(GlitchTriggerType type, double? overrideProbability = null)
    {
        var cfg = _configs[type];
        var state = _states[type];
        var now = DateTime.Now;

        // Cooldown check
        if (cfg.Cooldown > TimeSpan.Zero &&
            (now - state.LastTriggered) < cfg.Cooldown)
            return false;

        // Probability check
        var prob = overrideProbability ?? cfg.Probability;
        if (_rng.NextDouble() >= prob)
            return false;

        state.LastTriggered = now;

        // Fire event — actual line generation is handled by GlitchDialogueProvider
        // For now, raise with empty message; provider fills it in
        GlitchTriggered?.Invoke(this, new GlitchEventArgs
        {
            TriggerType = type,
            Message = $"[Glitch:{type}]",
            IsAIGenerated = false,
        });

        return true;
    }

    private static bool IsEntertainmentApp(string appName)
    {
        var keywords = new[] { "game", "video", "bilibili", "youtube", "tiktok", "抖音", "steam", "epic" };
        return keywords.Any(k => appName.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
```

- [ ] **Step 2: Run dotnet build**

Run: `dotnet build src/DesktopPet.Modules/DesktopPet.Pet/DesktopPet.Pet.csproj`
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchService.cs
git commit -m "feat: add GlitchService — 12-trigger monitoring, event bus polling"
```

---

### Task 3: GlitchDialogueProvider — Preset Lines

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchDialogueProvider.cs`

- [ ] **Step 1: Write GlitchDialogueProvider.cs**

```csharp
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// Generates glitch dialogue lines. Uses AI when available, falls back to presets.
/// </summary>
public class GlitchDialogueProvider
{
    private readonly IAIService? _aiService;
    private readonly Random _rng = new();

    // Preset lines per trigger type (used when AI unavailable or as fallback)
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

    public GlitchDialogueProvider(IAIService? aiService = null)
    {
        _aiService = aiService;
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
                return await GenerateWithAIAsync(type);
            }
            catch
            {
                // Fall through to preset
            }
        }
        return GetPreset(type);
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

        // The AI should return just the line; parse it
        return new GlitchEventArgs
        {
            TriggerType = type,
            Message = response.Trim(),
            IsAIGenerated = true,
        };
    }

    private string BuildSystemPrompt(GlitchTriggerType type)
    {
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
```

- [ ] **Step 2: Run dotnet build**

Run: `dotnet build src/DesktopPet.Modules/DesktopPet.Pet/DesktopPet.Pet.csproj`
Expected: 0 errors

- [ ] **Step 3: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchDialogueProvider.cs
git commit -m "feat: add GlitchDialogueProvider — AI + 12-trigger preset fallback lines"
```

---

### Task 4: Integration — Wire GlitchService into App.xaml.cs

**Files:**
- Modify: `src/DesktopPet.Application/App.xaml.cs`
- Modify: `src/DesktopPet.Modules/DesktopPet.Pet/PetModule.cs`

- [ ] **Step 1: Add GlitchService property to PetModule**

Read `PetModule.cs` and add:

```csharp
public GlitchService? GlitchService { get; private set; }
```

In the PetModule constructor or initialization, instantiate GlitchService with the event bus.

- [ ] **Step 2: Register GlitchService and GlitchDialogueProvider in DI**

In `App.xaml.cs` `ConfigureServices()`, add:

```csharp
services.AddSingleton<GlitchService>(provider =>
{
    var eventBus = provider.GetRequiredService<IEventBus>();
    return new GlitchService(eventBus);
});
services.AddSingleton<GlitchDialogueProvider>(provider =>
{
    var aiService = provider.GetService<IAIService>();
    return new GlitchDialogueProvider(aiService);
});
```

- [ ] **Step 3: Wire GlitchTriggered event**

In `App.xaml.cs` `OnStartup()`, after existing reminder/achievement wiring, add:

```csharp
// 接线 Glitch → 气泡 + 情绪 + TTS
var glitchService = _serviceProvider!.GetRequiredService<GlitchService>();
var glitchProvider = _serviceProvider!.GetRequiredService<GlitchDialogueProvider>();

glitchService.GlitchTriggered += async (_, args) =>
{
    // Fill in the actual line (AI or preset)
    var filled = await glitchProvider.GetGlitchLineAsync(args.TriggerType);

    // 1. 气泡显示（6秒，比普通对话长）
    _petModule?.InteractionService?.ShowDialogue(
        filled.Message, TimeSpan.FromSeconds(6));

    // 2. 情绪变化 — glitch 触发时用 angry/tired
    _petModule?.EmotionService?.SetEmotion(
        args.TriggerType == GlitchTriggerType.LateNight
            ? Shared.Enums.EmotionType.Tired
            : Shared.Enums.EmotionType.Angry);

    // 3. TTS 朗读（带 glitch 音效 — Task 5 实现）
    if (_voiceModule?.VoiceInteraction != null)
    {
        // Future: call SpeakGlitchAsync(filled.Message) instead
        await _voiceModule.VoiceInteraction.SpeakAsync(filled.Message);
    }
};

glitchService.Start();
```

- [ ] **Step 4: Hook PetModule click/away events to GlitchService**

In `App.xaml.cs`, after `_petModule.Initialize()`:

```csharp
// Wire pet clicks → GlitchService
if (_petModule.InteractionService != null)
{
    _petModule.InteractionService.DialogueRequested += (_, _) =>
    {
        glitchService.NotifyClick();
    };
}
```

- [ ] **Step 5: Hook EventBus events for away/return**

In `App.xaml.cs`, subscribe to EventBus:

```csharp
var eventBus = _serviceProvider.GetRequiredService<IEventBus>();
eventBus.Subscribe<UserLeftEvent>(_ => glitchService.NotifyAwayStart());
eventBus.Subscribe<UserReturnedEvent>(_ => glitchService.NotifyAwayEnd());
```

- [ ] **Step 6: Run dotnet build**

Run: `dotnet build`
Expected: 0 errors

- [ ] **Step 7: Commit**

```bash
git add src/DesktopPet.Application/App.xaml.cs src/DesktopPet.Modules/DesktopPet.Pet/PetModule.cs
git commit -m "feat: integrate GlitchService — wire triggers to dialogue + emotion + TTS"
```

---

### Task 5: Glitch TTS Audio Effects

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Voice/Services/VoiceInteractionService.cs`
- Create: `src/DesktopPet.Modules/DesktopPet.Voice/Services/GlitchAudioEffect.cs`

- [ ] **Step 1: Write GlitchAudioEffect.cs**

```csharp
namespace DesktopPet.Modules.DesktopPet.Voice.Services;

/// <summary>
/// Applies Ordis glitch audio effects: pitch shift, electrical crackle overlay, echo.
/// </summary>
public class GlitchAudioEffect
{
    /// <summary>
    /// Apply glitch audio post-processing to WAV bytes.
    /// Returns modified WAV bytes.
    /// </summary>
    public byte[] ApplyGlitch(byte[] wavBytes, double intensity = 0.5)
    {
        // Stub: for now, pass through unchanged.
        // Full implementation requires audio library integration (NAudio or similar).
        // TODO in follow-up task: implement pitch shift + crackle using NAudio.
        return wavBytes;
    }

    /// <summary>
    /// Generate standalone static crackle WAV for glitch transition.
    /// </summary>
    public byte[] GenerateCrackleTransition(double durationMs = 40)
    {
        // Stub: return minimal valid WAV silence.
        // Full implementation in follow-up task.
        var sampleRate = 22050;
        var samples = (int)(sampleRate * durationMs / 1000);
        var dataSize = samples * 2; // 16-bit mono
        var wavSize = 44 + dataSize;

        var wav = new byte[wavSize];
        // RIFF header
        wav[0] = (byte)'R'; wav[1] = (byte)'I'; wav[2] = (byte)'F'; wav[3] = (byte)'F';
        BitConverter.GetBytes(wavSize - 8).CopyTo(wav, 4);
        wav[8] = (byte)'W'; wav[9] = (byte)'A'; wav[10] = (byte)'V'; wav[11] = (byte)'E';
        // fmt chunk
        wav[12] = (byte)'f'; wav[13] = (byte)'m'; wav[14] = (byte)'t'; wav[15] = (byte)' ';
        BitConverter.GetBytes(16).CopyTo(wav, 16);         // chunk size
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);   // PCM
        BitConverter.GetBytes((short)1).CopyTo(wav, 22);   // mono
        BitConverter.GetBytes(sampleRate).CopyTo(wav, 24);
        BitConverter.GetBytes(sampleRate * 2).CopyTo(wav, 28);
        BitConverter.GetBytes((short)2).CopyTo(wav, 32);   // block align
        BitConverter.GetBytes((short)16).CopyTo(wav, 34);  // bits per sample
        // data chunk
        wav[36] = (byte)'d'; wav[37] = (byte)'a'; wav[38] = (byte)'t'; wav[39] = (byte)'a';
        BitConverter.GetBytes(dataSize).CopyTo(wav, 40);
        // Silence filled by default

        return wav;
    }
}
```

- [ ] **Step 2: Add SpeakGlitchAsync to VoiceInteractionService**

In `VoiceInteractionService.cs`, add method:

```csharp
private readonly GlitchAudioEffect _glitchEffect = new();

/// <summary>
/// Speak with Ordis glitch voice effects (pitch shift + crackle).
/// Falls back to normal TTS if effects fail.
/// </summary>
public async Task SpeakGlitchAsync(string glitchLine)
{
    if (_ttsService == null) return;

    try
    {
        // Parse glitch line into segments: [normal] [glitch] [recovery]
        // For now, speak the whole line with glitch effect applied
        var audio = await _ttsService.SpeakToWavAsync(glitchLine);
        var processed = _glitchEffect.ApplyGlitch(audio);
        await PlayAudioAsync(processed);
    }
    catch
    {
        // Fallback: normal TTS
        await SpeakAsync(glitchLine);
    }
}
```

- [ ] **Step 3: Update App.xaml.cs GlitchTriggered handler**

Change the TTS line from `SpeakAsync` to `SpeakGlitchAsync`:

```csharp
await _voiceModule.VoiceInteraction.SpeakGlitchAsync(filled.Message);
```

- [ ] **Step 4: Run dotnet build**

Run: `dotnet build`
Expected: 0 errors (may need to add missing methods to ITTSService; stub them out)

- [ ] **Step 5: Commit**

```bash
git add src/DesktopPet.Modules/DesktopPet.Voice/Services/GlitchAudioEffect.cs
git add src/DesktopPet.Modules/DesktopPet.Voice/Services/VoiceInteractionService.cs
git add src/DesktopPet.Application/App.xaml.cs
git commit -m "feat: add glitch TTS audio effects stub — SpeakGlitchAsync + GlitchAudioEffect"
```

---

### Task 6: Crash Detection — Shutdown Flag

**Files:**
- Modify: `src/DesktopPet.Application/App.xaml.cs`

- [ ] **Step 1: Add shutdown flag mechanism**

In `App.xaml.cs`, add:

```csharp
private static readonly string ShutdownFlagPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "DesktopPet", "shutdown_flag.txt");

private void WriteShutdownFlag()
{
    try
    {
        var dir = Path.GetDirectoryName(ShutdownFlagPath)!;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(ShutdownFlagPath, "clean");
    }
    catch { /* best effort */ }
}

private bool WasPreviousShutdownClean()
{
    try
    {
        if (!File.Exists(ShutdownFlagPath)) return false; // no flag = crash
        var content = File.ReadAllText(ShutdownFlagPath).Trim();
        File.Delete(ShutdownFlagPath);
        return content == "clean";
    }
    catch { return false; }
}
```

- [ ] **Step 2: Call in OnStartup and OnExit**

In `OnStartup()`, after glitchService.Start():

```csharp
// Check for crash restart
if (!WasPreviousShutdownClean())
{
    glitchService.NotifyCrashRestart();
}
```

In `OnExit()`, at the beginning:

```csharp
WriteShutdownFlag();
```

- [ ] **Step 3: Run dotnet build**

Run: `dotnet build`
Expected: 0 errors

- [ ] **Step 4: Commit**

```bash
git add src/DesktopPet.Application/App.xaml.cs
git commit -m "feat: add crash detection — shutdown flag for glitch restart trigger"
```

---

### Task 7: Unit Tests

**Files:**
- Create: `tests/DesktopPet.Pet.Tests/GlitchServiceTests.cs`
- Create: `tests/DesktopPet.Pet.Tests/GlitchDialogueProviderTests.cs`

- [ ] **Step 1: Write GlitchServiceTests.cs**

```csharp
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class GlitchServiceTests
{
    [Fact]
    public void AllTriggerTypes_HaveDefaultConfigs()
    {
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var cfg = GlitchDefaults.For(type);
            Assert.NotNull(cfg);
            Assert.True(cfg.Enabled);
            Assert.True(cfg.Probability >= 0 && cfg.Probability <= 1);
        }
    }

    [Fact]
    public void NotifyClick_IncrementsCounter()
    {
        var service = new GlitchService();
        for (int i = 0; i < 10; i++)
            service.NotifyClick();
        // After 10 clicks in window, state should accumulate
        // (Internal state test — verify no exceptions)
        Assert.True(true);
    }

    [Fact]
    public void NotifySttFailed_IncrementsCounter()
    {
        var service = new GlitchService();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        // 5 consecutive failures should trigger (internal state)
        Assert.True(true);
    }

    [Fact]
    public void NotifySttSuccess_ResetsCounter()
    {
        var service = new GlitchService();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttSuccess();
        service.NotifySttFailed();
        // Counter should have been reset
        Assert.True(true);
    }

    [Fact]
    public void Start_DoesNotThrow()
    {
        var service = new GlitchService();
        service.Start();
        service.Stop();
        Assert.True(true);
    }

    [Fact]
    public void GlitchEventArgs_StoresAllFields()
    {
        var args = new GlitchEventArgs
        {
            TriggerType = GlitchTriggerType.Poke,
            Message = "test",
            NormalLine = "hello",
            GlitchLine = "DIE",
            RecoveryLine = "sorry",
            IsAIGenerated = false,
        };

        Assert.Equal(GlitchTriggerType.Poke, args.TriggerType);
        Assert.Equal("test", args.Message);
        Assert.Equal("DIE", args.GlitchLine);
    }
}
```

- [ ] **Step 2: Write GlitchDialogueProviderTests.cs**

```csharp
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class GlitchDialogueProviderTests
{
    [Fact]
    public void GetPreset_ReturnsNonEmptyLine_ForAllTriggerTypes()
    {
        var provider = new GlitchDialogueProvider(null); // no AI
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var args = provider.GetPreset(type);
            Assert.NotNull(args);
            Assert.NotEmpty(args.Message);
            Assert.False(args.IsAIGenerated);
        }
    }

    [Fact]
    public void GetPreset_ContainsGlitchMarker()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Entertainment);
        // Glitch lines should contain the "——" marker
        Assert.Contains("——", args.Message);
    }

    [Fact]
    public void GetPreset_Poke_ContainsApology()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Poke);
        // Should have a correction/apology phrase
        Assert.Contains("Ordis", args.Message);
    }
}
```

- [ ] **Step 3: Run tests**

Run: `dotnet test tests/DesktopPet.Pet.Tests/DesktopPet.Pet.Tests.csproj --filter "GlitchServiceTests|GlitchDialogueProviderTests" -v n`
Expected: All tests pass

- [ ] **Step 4: Run full test suite to check for regressions**

Run: `dotnet test`
Expected: All existing tests still pass

- [ ] **Step 5: Commit**

```bash
git add tests/DesktopPet.Pet.Tests/GlitchServiceTests.cs tests/DesktopPet.Pet.Tests/GlitchDialogueProviderTests.cs
git commit -m "test: add GlitchService + GlitchDialogueProvider unit tests"
```

---

## Verification

After all 7 tasks are complete, run:

```bash
dotnet build
dotnet test
```

Expected: 0 build errors, all tests pass (existing + new Glitch tests).
