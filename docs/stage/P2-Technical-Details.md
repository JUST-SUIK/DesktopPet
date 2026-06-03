# P2 阶段技术细节文档

> **阶段目标**：给宠物一套"日常作息"和"状态机"，让散点 AI 功能串成有规律的行为链，展示工作流编排和状态管理能力。
>
> **编写日期**：2026-06-03

---

## 一、P2-A：宠物状态机（PetStateMachine）

### 1.1 功能定义

宠物有 5 种状态，状态转换由用户行为事件驱动，不同状态有不同的行为模式和对话风格。

### 1.2 五种状态

| 状态 | 含义 | 进入条件 | 情绪 |
|------|------|----------|------|
| `Sleeping` | 睡觉 | 时间 ≥ 23:00 或 < 09:00 | Sleeping |
| `Idle` | 空闲（默认） | 无用户活动 | Idle |
| `Working` | 陪伴工作 | 用户使用工作应用 | Thinking |
| `Entertaining` | 陪伴娱乐 | 用户使用娱乐应用 | Happy |
| `Away` | 用户离开 | 检测到无输入 ≥ 5 分钟 | Sleeping |

### 1.3 状态转换图

```
                    ┌──────────┐
         时间≥23:00 │ Sleeping │ 时间<09:00
        ┌──────────►│          │◄──────────┐
        │           └────┬─────┘           │
        │                │ 时间≥09:00      │
        │                ▼                 │
        │           ┌──────────┐           │
        │           │   Idle   │           │
        │           └──┬───┬───┘           │
        │     工作应用 │   │ 娱乐应用      │
        │              ▼   ▼               │
        │      ┌────────┐ ┌─────────────┐  │
        │      │Working │ │Entertaining │  │
        │      └───┬────┘ └──────┬──────┘  │
        │          │             │         │
        │          └──────┬──────┘         │
        │                 ▼                │
        │           ┌──────────┐           │
        │           │  Away    │───────────┘
        │           └──────────┘  用户回来
        │                ▲
        │                │ 无输入≥5min
        └────────────────┘
```

### 1.4 状态转换行为

| 转换 | 台词来源 | 示例 |
|------|----------|------|
| `Sleeping` → `Idle` | AI 生成 | "早，Operator。昨晚睡得怎样？" |
| `Idle` → `Working` | 预设 | "开始工作了，Operator。" |
| `Idle` → `Entertaining` | 预设 | "摸鱼时间到！" |
| `Working` → `Entertaining` | AI 生成 | "终于休息了？你已经工作很久了。" |
| `Entertaining` → `Working` | 预设 | "回来工作了？加油，Operator。" |
| 任意 → `Away` | 无台词 | （安静等待） |
| `Away` → 任意 | AI 生成 | "欢迎回来，Operator。Ordis 等你好久了。" |
| 任意 → `Sleeping` | AI 生成 | "晚安，Operator。明天见。" |

### 1.5 技术架构

```
App.xaml.cs
  ├─ 订阅 AppChangedEvent → PetStateMachine.OnAppChanged(appName)
  ├─ 订阅 UserLeftEvent → PetStateMachine.OnUserLeft()
  └─ 订阅 UserReturnedEvent → PetStateMachine.OnUserReturned()

PetStateMachine
  ├─ CurrentState (enum)
  ├─ OnAppChanged(appName) → 判断是否工作/娱乐 → 状态转换
  ├─ OnUserLeft() → 转到 Away
  ├─ OnUserReturned() → 从 Away 恢复
  ├─ CheckTimeBasedState() → 每分钟检查，Sleeping/Idle 按时间切换
  └─ StateChanged event → 通知外部执行行为

执行层（App.xaml.cs 订阅 StateChanged）
  ├─ 情绪变化：EmotionService.SetEmotion()
  ├─ AI 台词：IAIService.ChatWithPromptAsync()（重要转换）
  └─ 预设台词：GetRandomDialogue()（普通转换）
```

### 1.6 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Shared/Models/PetStateMachine.cs` |
| 新增 | `src/DesktopPet.Shared/Enums/PetState.cs` |
| 修改 | `src/DesktopPet.Application/App.xaml.cs` — 订阅状态变化事件 |

---

## 二、P2-B：日常作息引擎（DailyRoutineEngine）

### 2.1 功能定义

按配置文件的时间表，在固定时间触发行为（早安/午饭/晚安等），不依赖用户行为数据。

### 2.2 与 P0-A 的分工

| 组件 | 触发方式 | 触发条件 |
|------|----------|----------|
| **P0-A ProactiveDialogueService** | 行为触发 | 检测到工作过久/娱乐超时/窗口切换等 |
| **P2-B DailyRoutineEngine** | 时间触发 | 到达固定时间点（09:00/12:00/23:00 等） |

两者独立运行，互不干扰。

### 2.3 配置文件结构

**文件**：`config/daily-routine.json`

```json
{
  "DailyRoutine": {
    "Enabled": true,
    "CheckIntervalSeconds": 60,
    "Schedule": [
      {
        "Id": "morning_greeting",
        "Time": "09:00",
        "Action": "greeting",
        "Enabled": true,
        "Instruction": "早安问候，询问昨晚睡得怎样，语气温暖"
      },
      {
        "Id": "morning_report",
        "Time": "09:05",
        "Action": "daily_report",
        "Enabled": true
      },
      {
        "Id": "lunch_reminder",
        "Time": "12:00",
        "Action": "reminder",
        "Enabled": true,
        "Instruction": "提醒吃午饭，语气关心"
      },
      {
        "Id": "evening_check",
        "Time": "20:00",
        "Action": "proactive_chat",
        "Enabled": true,
        "Instruction": "如果还在工作，关心提醒下班休息"
      },
      {
        "Id": "goodnight",
        "Time": "23:00",
        "Action": "goodnight",
        "Enabled": true,
        "Instruction": "晚安提醒，语气温柔"
      }
    ]
  }
}
```

### 2.4 Action 类型

| Action | 执行逻辑 | 调用的服务 |
|--------|----------|-----------|
| `greeting` | AI 生成问候台词 + 显示气泡 + TTS | IAIService + IInteractionService |
| `daily_report` | 生成昨日/今日日报 | DailyReportService |
| `reminder` | AI 生成提醒台词 + 显示气泡 + TTS | IAIService + IInteractionService |
| `proactive_chat` | AI 生成关心台词 + 显示气泡 + TTS | IAIService + IInteractionService |
| `goodnight` | AI 生成晚安台词 + 显示气泡 + TTS | IAIService + IInteractionService |

### 2.5 技术架构

```
DailyRoutineEngine
  ├─ 读取 config/daily-routine.json
  ├─ DispatcherTimer 每 60s 检查
  ├─ 比较当前时间 vs Schedule[].Time
  ├─ 匹配且未触发 → 执行 Action
  ├─ 记录今日已触发的条目（避免重复）
  └─ 每天 00:00 重置已触发记录

执行 Action:
  ├─ greeting/proactive_chat/goodnight/reminder
  │   → IAIService.ChatWithPromptAsync(systemPrompt, instruction)
  │   → IInteractionService.ShowDialogue(response)
  │   → VoiceInteractionService.SpeakAsync(response)
  └─ daily_report
      → DailyReportService.GenerateTodayReportAsync()
      → 显示日报窗口
```

### 2.6 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Modules/DesktopPet.AI/Services/DailyRoutineEngine.cs` |
| 新增 | `config/daily-routine.json` |
| 修改 | `src/DesktopPet.Application/App.xaml.cs` — 注册并启动引擎 |

---

## 三、Prompt 模板

P2 新增的 AI 台词使用 P1 的 PromptTemplateService，新增以下模板：

| 模板 ID | 用途 |
|---------|------|
| `routine_greeting` | 早安问候 |
| `routine_evening` | 晚间关心 |
| `routine_goodnight` | 晚安 |
| `routine_reminder` | 定时提醒 |
| `state_return` | 用户回来问候 |

模板内容存入 `config/prompt-templates.json`，支持变量插值。

---

## 四、测试策略

### 4.1 单元测试

| 测试类 | 测试内容 | 关键用例 |
|--------|----------|----------|
| `PetStateMachineTests` | 状态转换 | 5 种状态的正确转换、非法转换拒绝 |
| `DailyRoutineEngineTests` | 时间匹配 | 当前时间匹配、已触发不重复、每天重置 |

### 4.2 边界测试

```
状态机：
- 快速连续状态变化（工作→娱乐→工作）
- 从 Away 回来时已经是 Sleeping 时间
- 状态机未初始化时收到事件

引擎：
- Schedule 为空 → 不触发任何行为
- 同一分钟内多次检查 → 只触发一次
- 跨天（23:59 → 00:00）→ 重置已触发记录
- Enabled=false 的条目 → 不触发
```

---

## 五、面试话术

### P2-A（状态机）

> "我给宠物设计了一套状态机。它有 5 种状态：睡觉、空闲、工作、娱乐、离开。用户切换应用时，宠物自动切换状态——打开 VSCode 它变成'陪伴工作'模式，打开 B 站它变成'陪伴娱乐'模式。不同状态有不同的对话风格和情绪。**这不是简单的 if-else，而是状态机模式——状态转换有明确的条件和行为，可扩展、可测试。**"

### P2-B（日常作息）

> "我给宠物设计了一套日常作息。早上 9 点它会主动问候并生成昨日日报，中午提醒吃饭，晚上 8 点关心你该下班了，11 点说晚安。**这不是定时任务，而是 AI 驱动的行为链——每个时间点的对话内容是根据你的实际行为数据实时生成的，不是念模板。**状态机和作息引擎独立运行，互不干扰——状态机负责'宠物在什么状态'，作息引擎负责'宠物在固定时间做什么'。"
