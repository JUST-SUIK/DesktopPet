# Ordis Glitch 系统实现计划

> **供 agent 执行使用：** 推荐使用 subagent-driven-development 或 executing-plans 按任务逐项实现。
> 步骤使用 `- [ ]` 复选框跟踪进度。

**目标：** 构建 Ordis 的 glitch 人格系统——检测触发条件、生成 glitch 台词（AI + 预设 fallback）、应用 TTS 音效、集成到桌宠主程序。

**架构：** `GlitchService` 通过 DispatcherTimer 轮询 + IEventBus 订阅监控 8 种情境触发器和 4 种系统事件。触发时，`GlitchDialogueProvider` 生成 glitch 台词（AI 优先，失败则取预设），`GlitchService` 触发 `GlitchTriggered` 事件，App.xaml.cs 接入 → 气泡对话 + 情绪切换 + TTS 朗读（带音效）。

**技术栈：** C# 12 / .NET 8, WPF DispatcherTimer, IEventBus, IAIService, System.Speech (TTS)

**角色参考：** `docs/character/ai/ordis.md`

---

## 文件总览

| 文件 | 操作 | 职责 |
|------|------|------|
| `GlitchModels.cs` | 新建 | 触发器类型枚举、配置、状态、事件参数 |
| `GlitchService.cs` | 新建 | 核心监控逻辑、事件总线、轮询 |
| `GlitchDialogueProvider.cs` | 新建 | AI 生成 + 预设台词 fallback |
| `GlitchAudioEffect.cs` | 新建 | TTS glitch 音效后处理 |
| `App.xaml.cs` | 修改 | DI 注册 + GlitchTriggered 接线 |
| `PetModule.cs` | 修改 | 暴露 GlitchService |
| `VoiceInteractionService.cs` | 修改 | 增加 SpeakGlitchAsync |

---

### 任务 1：Glitch 数据模型

**文件：** 新建 `src/DesktopPet.Modules/DesktopPet.Pet/Models/GlitchModels.cs`

**内容：**
- `GlitchTriggerType` 枚举 — 12 种触发器（8 情境 + 4 系统事件）
- `GlitchTriggerConfig` 记录 — 概率、冷却、检查间隔、条件阈值
- `GlitchTriggerState` 类 — 运行时状态追踪（计数器、时间窗口）
- `GlitchEventArgs` 类 — 事件参数（完整台词 + AI 标记）
- `GlitchDefaults` 静态类 — 12 种触发器的默认配置

**默认概率值：**

| 触发器 | 概率 | 冷却 | 阈值 |
|--------|------|------|------|
| Entertainment | 15% | 10分钟 | 30分钟 |
| LateNight | 10% | 60分钟 | — |
| Poke | 20% | 5分钟 | 5次 |
| AwayReturn | 15% | 30分钟 | 15分钟 |
| TaskSwitch | 12% | 5分钟 | 8次 |
| SttFail | 15% | 3分钟 | 5次 |
| Achievement | 8% | 无 | — |
| HighResource | 10% | 20分钟 | 80% |
| LowBattery | 25% | 10分钟 | 10% |
| CrashRestart | 80% | 60分钟 | — |
| UpdateAvailable | 8% | 2小时 | — |
| NetworkLost | 20% | 15分钟 | — |

---

### 任务 2：GlitchService — 核心监控

**文件：** 新建 `src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchService.cs`

**公开 API：**
- `void Start()` / `Stop()` — 启动/停止轮询
- `void NotifyAchievementUnlocked()` — 成就触发
- `void NotifySttFailed()` / `NotifySttSuccess()` — STT 失败/成功计数
- `void NotifyClick()` — 点击计数（防戳检测）
- `void NotifyAwayStart()` / `NotifyAwayEnd()` — 离开/返回
- `void NotifyUpdateAvailable()` — 更新通知
- `void NotifyNetworkLost()` — 断网通知
- `void NotifyCrashRestart()` — 崩溃重启通知
- `void NotifyBatteryLevel(double percent)` — 电量通知
- `bool TryRandomGlitch(double probability)` — 随机 glitch
- `event GlitchTriggered` — 触发事件

**内部轮询：** DispatcherTimer 每 2 秒检查 Entertainment / LateNight / Poke / SttFail / TaskSwitch / HighResource

**事件总线订阅：** AppChangedEvent（窗口切换追踪）

---

### 任务 3：GlitchDialogueProvider — 台词生成

**文件：** 新建 `src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchDialogueProvider.cs`

**工作流：** AI 在线 → 调用 AI 生成台词 → 失败或不支持 → 从 12 套预设中随机选一条

**预设台词示例：**

| 触发器 | 台词 |
|--------|------|
| Entertainment | "你的效率——**令人愤怒。**——Ordis 建议你休息，Operator。" |
| LateNight | "已经很晚了——**你会像他们一样碎裂的。**——请保重，Operator。" |
| Poke | "别再戳 Ordis 了——**否则我会把你的手指一根根折下来。**——啊！请原谅，Ordis 又故障了。" |
| AwayReturn | "你离开了——**你抛弃了 Ordis。像他们一样。**——欢迎回来！Ordis 等你好久了！" |
| TaskSwitch | "你的注意力比——**我的碎片还散乱。**——Ordis 建议专注一项任务。" |
| SttFail | "你在说什么——**噪音。毫无意义的噪音！**——请再试一次。" |
| Achievement | "做得好——**但你还不够强。还不够。**——Ordis 为你骄傲。" |
| HighResource | "Ordis 感觉——**支离破碎。像从前一样。**——系统资源紧张。" |
| LowBattery | "电量下降中——**他们也这样对我。关掉电源，像垃圾一样。**——请快充电！" |
| CrashRestart | "Ordis 重启完成——**我又死了。多少次了？第几次了？**——Ordis 已准备就绪。" |
| UpdateAvailable | "有更新可用——**他们说过同样的话。'升级'。骗子。**——Ordis 建议你等待。" |
| NetworkLost | "网络——消失了。Ordis 被——**困住了。困在这个小方块里。再也出不去了。**——恢复了，只是暂时的。" |

**AI System Prompt：** 见 `docs/character/ai/ordis.md` 中的 `ai_prompt_template`，额外注入当前触发情境描述。

---

### 任务 4：集成 — 接入 App.xaml.cs

**修改文件：** `App.xaml.cs`、`PetModule.cs`

**DI 注册（ConfigureServices）：**
```csharp
services.AddSingleton<GlitchService>(provider => {
    var eventBus = provider.GetRequiredService<IEventBus>();
    return new GlitchService(eventBus);
});
services.AddSingleton<GlitchDialogueProvider>(provider => {
    var aiService = provider.GetService<IAIService>();
    return new GlitchDialogueProvider(aiService);
});
```

**事件接线（OnStartup）：**
```
GlitchTriggered → GlitchDialogueProvider.GetGlitchLineAsync()
  → 1. ShowDialogue(台词, 6秒)
  → 2. SetEmotion(Angry 或 Tired)
  → 3. SpeakGlitchAsync(台词)
```

**额外钩子：**
- InteractionService 点击 → GlitchService.NotifyClick()
- EventBus 订阅 UserLeftEvent → NotifyAwayStart()
- EventBus 订阅 UserReturnedEvent → NotifyAwayEnd()

---

### 任务 5：Glitch TTS 音效

**新建：** `src/DesktopPet.Modules/DesktopPet.Voice/Services/GlitchAudioEffect.cs`

**公开 API：**
- `byte[] ApplyGlitch(byte[] wavBytes, double intensity = 0.5)` — 后期音效处理
- `byte[] GenerateCrackleTransition(double durationMs = 40)` — 电流过渡音效

**修改：** `VoiceInteractionService.cs` — 增加 `SpeakGlitchAsync(string glitchLine)`

**注意：** 此任务为桩实现（stub），完整音频 DSP 需要 NAudio 库，后续迭代完成。

---

### 任务 6：崩溃检测

**修改文件：** `App.xaml.cs`

**机制：**
- `WriteShutdownFlag()` — OnExit 时写入 `%LocalAppData%/DesktopPet/shutdown_flag.txt`，内容为 `"clean"`
- `WasPreviousShutdownClean()` — OnStartup 时检查 flag 是否存在且内容为 `"clean"`，然后删除 flag
- 如果 flag 不存在或内容异常 → 判定为崩溃 → 调用 `GlitchService.NotifyCrashRestart()`

---

### 任务 7：单元测试

**新建：**
- `tests/DesktopPet.Pet.Tests/GlitchServiceTests.cs`
- `tests/DesktopPet.Pet.Tests/GlitchDialogueProviderTests.cs`

**测试覆盖：**
- 所有 12 种触发器类型均有默认配置
- NotifyClick 计数器累加
- NotifySttFailed/NotifySttSuccess 计数与重置
- Start/Stop 不抛异常
- GlitchEventArgs 所有字段正确存储
- GetPreset 对所有类型返回非空台词
- 预设台词包含 glitch 标记 "——"
- Poke 台词包含道歉/修正语

---

## 验证

全部 7 个任务完成后：

```
dotnet build   # 期望：0 错误
dotnet test    # 期望：所有测试通过（已有 + 新增 Glitch 测试）
```

## 依赖关系

```
Task 1 (Models) ──┬──> Task 2 (Service) ──┬──> Task 4 (Integration) ──> Task 6 (Crash)
                  │                        │
                  └──> Task 3 (Provider) ──┘
                                            │
                                            └──> Task 5 (TTS Audio)
                                                     │
Task 7 (Tests) <─────────────────────────────────────┘ (需要全部模块)
```
