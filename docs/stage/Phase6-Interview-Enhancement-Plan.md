# Phase 6：DesktopPet 项目面试增强计划

> **目标**：针对「智慧云脑 AI工程师」岗位（8-12K），对 DesktopPet 项目进行定向增强，使其成为面试中的核心加分项。
>
> **岗位核心需求**：发现公司痛点 → 用 AI 快速出方案 → 落地跑通 → 复制推广
>
> **核心原则**：所有改进必须增强"宠物陪伴感"，而不是把宠物变成生产力仪表盘。AI 是宠物性格的一部分，不是外挂的功能模块。
>
> **制定日期**：2026-06-03

---

## 设计理念

DesktopPet 的核心体验是：**一个有 AI 能力的桌面宠物陪伴你工作**。

所有改进围绕一个问题展开：**如果这个宠物真的有智能，它会做什么？**

- 它会**主动关心你**（而不是等你点它）→ P0-A：AI 主动对话
- 它会**用自己的口吻跟你汇报**（而不是给你发 PDF）→ P0-B：人格化日报
- 它会**有自己的说话风格**（而不是念模板）→ P1-A：人格与台词体系
- 它会让**别人也能轻松养它** → P1-B：一键部署
- 它会**有自己的日常作息**（而不是被动响应）→ P2：日常行为链

---

## 阶段总览

| 阶段 | 名称 | 优先级 | 预估耗时 | 面试加分 | 底层技术 | 状态 |
|------|------|--------|----------|----------|----------|------|
| P0-A | AI 主动对话 | 🔴 最高 | 2-3 天 | ⭐⭐⭐⭐⭐ | RAG 检索增强 | ⬜ |
| P0-B | 人格化日报 | 🔴 最高 | 1-2 天 | ⭐⭐⭐⭐ | Prompt 工程 | ⬜ |
| P1-A | 人格与台词体系 | 🟠 高 | 2-3 天 | ⭐⭐⭐⭐ | Prompt 模板化 | ⬜ |
| P1-B | 一键部署 | 🟠 高 | 半天 | ⭐⭐⭐ | — | ⬜ |
| P2 | 宠物日常行为链 | 🟡 中 | 3-5 天 | ⭐⭐⭐⭐⭐ | 工作流编排 | ⬜ |

---

## P0-A：AI 主动对话（RAG 检索增强）

### 为什么最重要

现在宠物的对话全是被动的——你点它、触发 glitch、发消息，它才回应。一个"有智能"的宠物应该**主动找你聊天**。

这个改进同时展示了 RAG 能力：检索用户行为数据 → 注入上下文 → AI 生成个性化回复。面试时能讲出完整的"检索增强生成"链路，而且是一个**自然的产品功能**，不是硬塞的仪表盘。

### 目标

宠物能根据你的实时行为数据，主动发起有上下文的对话。

### 触发场景设计

| 触发条件 | 宠物行为 | 示例台词 |
|----------|----------|----------|
| 连续工作 ≥ 2h | 冒泡提醒休息 | "你已经盯着 VSCode 两小时了，Operator。站起来走走？" |
| 切到娱乐应用 | 轻度提醒（可配置开关） | "又摸鱼？你今天的 deadline 是什么来着？" |
| 下班时间仍在工作 | 关心式提醒 | "都 8 点了，今天的工作可以明天再做。" |
| 长时间无输入（away） | 回来时问候 | "欢迎回来，Operator。需要我帮你回顾刚才的工作吗？" |
| 高频切换应用 | 检测到注意力分散 | "你 10 分钟切了 8 个窗口，要不要先列个清单？" |
| 连续多天未休息 | 周期性关心 | "你已经连续工作 5 天了，周末考虑休息一下？" |

### 技术实现

核心链路：**行为数据检索 → 上下文构造 → AI 生成 → 宠物冒泡**

```
MonitorModule (已有)          ContextRetrievalService (新增)
  ├─ AppMonitor ──────────►  ┌─────────────────────────┐
  ├─ InputMonitor ────────►  │ 检索近 N 小时行为数据     │
  ├─ AwayDetector ────────►  │ 构造上下文摘要            │
  └─ WebsiteMonitor ──────►  └───────────┬─────────────┘
                                         ▼
                              MiMoAIService (已有)
                              构造 prompt = 人格 + 上下文 + 指令
                                         ▼
                              PetViewModel (已有)
                              冒泡显示 AI 生成的台词
```

### 功能清单

- [ ] 新增 `ProactiveDialogueService.cs` — 主动对话核心服务
  - 定时轮询（每 30s 或 1min）检查触发条件
  - 管理冷却时间（同一触发器 30min 内不重复）
  - 管理优先级（多个触发同时满足时选最高优先级）
- [ ] 新增 `ContextRetrievalService.cs` — 行为数据检索
  - 从 AppUsage 检索最近 N 小时的应用使用情况
  - 从 InputMonitor 获取输入活跃度
  - 从 AwayDetector 获取离开/回来记录
  - 构造结构化上下文摘要（控制在 500 token 以内）
- [ ] 新增 `ProactiveTriggerConfig.json` — 触发器配置
  - 每个触发器：条件、阈值、冷却时间、启用状态、优先级
  - 运行时可热加载，不用改代码就能调整触发策略
- [ ] 修改 `PetViewModel` — 接收主动对话消息并显示冒泡
- [ ] 修改 `App.xaml.cs` — 注册新服务到 DI

### 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Modules.AI/Services/ProactiveDialogueService.cs` |
| 新增 | `src/DesktopPet.Modules.AI/Services/ContextRetrievalService.cs` |
| 新增 | `config/proactive-triggers.json` |
| 修改 | `src/DesktopPet.Modules.AI/AIModule.cs` — 注册服务、启动轮询 |
| 修改 | `src/DesktopPet.Modules.Pet/ViewModels/PetViewModel.cs` — 接收主动消息 |
| 修改 | `src/DesktopPet.Application/App.xaml.cs` — DI 注册 |
| 测试新增 | `tests/DesktopPet.AI.Tests/ProactiveDialogueServiceTests.cs` |
| 测试新增 | `tests/DesktopPet.AI.Tests/ContextRetrievalServiceTests.cs` |

### 面试话术

> "我让宠物能基于用户行为数据主动发起对话。比如检测到你连续工作 2 小时，它会主动冒泡提醒你休息。底层是 RAG 思路：先从行为数据库检索用户的实时状态，构造上下文摘要，再用 AI 生成个性化的关心语。**AI 不是外挂的功能，而是宠物'性格'的一部分——它会主动关心你，而不是等你来问。**"
>
> "如果面试官问 RAG 细节，可以说：'我现在是结构化检索，因为数据就在 SQLite 里，不需要向量检索。但如果要做自然语言查询（比如用户问上个月哪天加班最多），我会加向量数据库做语义检索。现有架构已经预留了扩展点。'"

---

## P0-B：人格化日报（Prompt 工程）

### 为什么重要

你已经有 `DailyReportService` 生成日报了，但输出是给**人**看的格式化报告。一个有性格的宠物应该**用自己的口吻给你写日报**。

这个改进展示了 Prompt 工程能力：同一份数据，用不同人格 prompt 生成不同风格的输出。面试时能讲"模板化 prompt 管理"，但产品上是"宠物性格"。

### 目标

日报由宠物用它自己的口吻生成，而不是一份冷冰冰的数据报告。

### 对比示例

**现在的日报（没有人格）：**
```
今日屏幕时间：8.2h
工作时间：6.1h
娱乐时间：1.5h
Top 应用：VSCode (4.2h), Chrome (1.8h)
建议：注意适当休息
```

**改进后的日报（Ordis 人格）：**
```
Operator，今日战报。

你在 VSCode 里消耗了 4.2 小时，Chrome 1.8 小时——
其中至少有 30 分钟是在 Stack Overflow 上看别人怎么写代码。
我不做评价。

屏幕总时间 8.2 小时，娱乐 1.5 小时。
考虑到你昨天说"今天一定早睡"，我建议你把这句话从
你的每日承诺列表里删除，因为它已经连续 7 天没有兑现了。

明天的建议：先修那个 P0 的 bug，别再拖了。
```

### 技术实现

```
DailyReportService.GenerateReportAsync() (已有)
  ├─ ManicTimeReportReader (已有) → 原始数据
  ├─ MiMoAIService (已有) → AI 生成
  │
  └─ 改造点：在构造 prompt 时注入人格指令
     ┌────────────────────────────────────┐
     │ System Prompt = 人格描述 + 风格指令  │
     │ User Prompt   = 原始数据 + 输出格式  │
     └────────────────────────────────────┘
```

### 功能清单

- [ ] 新增 `DailyReportPromptBuilder.cs` — 日报 prompt 构造器
  - 从 `CharacterManager` 获取当前角色的人格描述
  - 构造 system prompt：人格 + 风格 + 语气指令
  - 构造 user prompt：原始数据 + 输出格式要求
  - 支持不同角色的不同日报风格
- [ ] 修改 `DailyReportService.GenerateReportAsync()`
  - 替换现有 prompt 构造逻辑为 `DailyReportPromptBuilder`
  - 保留原始数据获取逻辑不变
- [ ] 日报展示：在 `DailyReportWindow` 中区分"宠物说"和"数据摘要"

### 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Modules.AI/Services/DailyReportPromptBuilder.cs` |
| 修改 | `src/DesktopPet.Modules.AI/Services/DailyReportService.cs` — 使用新 prompt 构造器 |
| 修改 | `src/DesktopPet.Modules.AI/Views/DailyReportWindow.xaml` — 展示风格调整 |
| 测试新增 | `tests/DesktopPet.AI.Tests/DailyReportPromptBuilderTests.cs` |

### 面试话术

> "我让宠物用自己的口吻写日报。比如 Ordis 是一个赛博管家，它的日报不是'屏幕时间 8 小时'，而是'Operator，你在 VSCode 里消耗了 4.2 小时，其中至少 30 分钟是在 Stack Overflow 上看别人怎么写代码，我不做评价'。**同一份数据，不同人格的宠物生成不同风格的输出——这就是 Prompt 工程在产品层面的应用。**"

---

## P1-A：人格与台词体系（Prompt 模板化）

### 为什么重要

现在项目里的 prompt 分散在各个 Service 里，硬编码在 C# 代码中。改 prompt 就要改代码、重新编译。

这个改进把所有 prompt 抽成可配置的模板，展示**系统化的 Prompt 管理能力**——直接对应 JD 里的"形成可复用模板"。

### 目标

所有 AI 生成内容的 prompt 统一管理，存为 JSON 配置文件，运行时可热加载。

### 模板类型

| 模板名 | 用途 | 当前位置 |
|--------|------|----------|
| `chat_persona` | 对话人格指令 | `MiMoAIService` 内硬编码 |
| `daily_report` | 日报生成 prompt | `DailyReportService` 内硬编码 |
| `proactive_*` | 主动对话各场景 prompt | P0-A 新增 |
| `glitch_dialogue` | Glitch 台词生成 | `GlitchDialogueProvider` 内硬编码 |
| `reminder_*` | 各类提醒文案 | `ReminderService` 内硬编码 |
| `achievement_*` | 成就解锁文案 | `AchievementService` 内硬编码 |

### 功能清单

- [ ] 新增 `PromptTemplateService.cs` — 模板管理核心
  - 加载 JSON 模板文件
  - 变量插值：`{date}`, `{appName}`, `{duration}`, `{emotion}`, `{behaviorData}`
  - 运行时热加载（文件变更自动刷新）
- [ ] 新增 `prompt-templates.json` — 模板配置文件
  - 每个模板包含：`name`, `systemPrompt`, `userPromptTemplate`, `variables`
  - 支持多角色模板（Ordis 和其他角色用不同风格）
- [ ] 重构现有 Service 使用模板：
  - `MiMoAIService` → 使用 `chat_persona` 模板
  - `DailyReportService` → 使用 `daily_report` 模板（与 P0-B 衔接）
  - `GlitchDialogueProvider` → 使用 `glitch_dialogue` 模板
  - `ReminderService` → 使用 `reminder_*` 模板

### 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Modules.AI/Services/PromptTemplateService.cs` |
| 新增 | `src/DesktopPet.Shared/Models/PromptTemplate.cs` — 数据模型 |
| 新增 | `config/prompt-templates.json` |
| 修改 | `src/DesktopPet.Modules.AI/MiMoAIService.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules.AI/Services/DailyReportService.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules.Pet/Services/GlitchDialogueProvider.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules.AI/Services/ReminderService.cs` — 使用模板 |
| 测试新增 | `tests/DesktopPet.AI.Tests/PromptTemplateServiceTests.cs` |

### 面试话术

> "我把所有 AI prompt 从代码里抽出来，统一存成 JSON 配置文件。比如 Ordis 的对话人格、日报风格、Glitch 台词，都是模板，不用改代码就能调整 prompt 策略。**这跟贵公司说的'形成可复用模板'是一样的思路——模板化之后，换个角色只需要加一套新模板，不用写新代码。**"

---

## P1-B：一键部署

### 为什么重要

JD 说"落地、跑通、复制给全公司"。如果别人连环境都搭不起来，就谈不上复制。

### 目标

3 步内把项目跑起来。

### 功能清单

- [ ] `setup.bat` — Windows 一键启动脚本
  - 检查 .NET 8 SDK 是否安装（未安装则提示下载链接）
  - 自动 `dotnet restore`
  - 自动 `dotnet build`
  - 初始化 SQLite 数据库
  - 启动应用
- [ ] `docs/QUICKSTART.md` — 快速启动文档
  - 前置条件（.NET 8、Windows 10+）
  - 3 步安装指南
  - 首次启动说明
  - 常见问题 FAQ
- [ ] 更新 `README.md` — 补充项目截图、功能亮点

### 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `setup.bat` |
| 新增 | `docs/QUICKSTART.md` |
| 修改 | `README.md` |

### 面试话术

> "我做了完整的一键启动脚本和快速文档。JD 说'落地、跑通、复制给全公司'——如果别人连环境都搭不起来，怎么复制？**交付不只是代码能跑，还要别人能跑。**"

---

## P2：宠物日常行为链（工作流编排）

### 为什么放在最后

加分最高但耗时最长。时间紧张时优先做 P0 + P1，P2 可以只讲设计思路不实现。

### 目标

把宠物的散点 AI 功能串成一条"日常作息"——像一个真正的宠物一样，有规律地陪伴你。

### 行为链示例

```
早上 9:00  ─ 宠物醒来，问候："早，Operator。昨天的日报要看看吗？"
             └─ 生成昨日日报（P0-B）

上午 10:30 ─ 检测到连续工作 1.5h
             └─ 主动提醒休息（P0-A）

中午 12:00 ─ 午间提醒："该吃饭了，别忘了。"

下午 14:00 ─ 检测到高频切窗口
             └─ "你 10 分钟切了 8 个窗口，要不要先列个清单？"

下午 17:30 ─ 检测到娱乐应用启动
             └─ "快下班了，今天还有什么没做完的？"

晚上 20:00 ─ 如果还在工作
             └─ "都 8 点了，今天的工作可以明天再做。"

晚上 23:00 ─ 晚安提醒："早点休息，Operator。明天见。"
```

### 技术实现

```
DailyRoutineEngine (新增，核心)
  ├─ 读取 daily-routine.json（时间表 + 行为配置）
  ├─ 每分钟检查当前时间 → 匹配应触发的行为
  ├─ 调用 ProactiveDialogueService（P0-A）执行对话
  └─ 调用 DailyReportService（P0-B）执行日报

daily-routine.json
  ├─ morning_greeting: { time: "09:00", action: "daily_report" }
  ├─ work_check: { interval: "90min", action: "proactive_chat" }
  ├─ lunch_reminder: { time: "12:00", action: "reminder" }
  ├─ evening_check: { time: "20:00", action: "proactive_chat" }
  └─ goodnight: { time: "23:00", action: "proactive_chat" }
```

### 功能清单

- [ ] 新增 `IWorkflowStep` 接口 — 行为步骤抽象
- [ ] 新增 `DailyRoutineEngine.cs` — 日常作息引擎
- [ ] 新增 `config/daily-routine.json` — 作息时间表配置
- [ ] 各行为步骤复用 P0-A / P0-B 的服务
- [ ] 支持用户自定义作息时间（通过配置文件或 UI）

### 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Shared/Interfaces/IWorkflowStep.cs` |
| 新增 | `src/DesktopPet.Core/Services/DailyRoutineEngine.cs` |
| 新增 | `config/daily-routine.json` |
| 修改 | `src/DesktopPet.Modules.AI/AIModule.cs` — 注册并启动引擎 |
| 测试新增 | `tests/DesktopPet.Core.Tests/DailyRoutineEngineTests.cs` |

### 面试话术

> "我给宠物设计了一套日常作息。早上 9 点它会主动问候并生成昨日日报，工作 1.5 小时提醒休息，中午提醒吃饭，晚上 8 点关心你该下班了。**这不是定时任务，而是 AI 驱动的行为链——每个时间点的对话内容是根据你的实际行为数据实时生成的，不是念模板。**这跟贵公司说的'形成可复用模板'是一样的思路——模板化的行为链，换个场景就能复用。"

---

## 实施建议

### 时间分配（假设面试在 1 周后）

| 天数 | 任务 | 产出 |
|------|------|------|
| Day 1-2 | P0-A 主动对话 | 宠物能根据行为数据主动聊天 |
| Day 3 | P0-B 人格化日报 | Ordis 风格的日报生成 |
| Day 4 | P1-A Prompt 模板化 | JSON 模板 + 热加载 |
| Day 5 | P1-B 一键部署 | setup.bat + QUICKSTART.md |
| Day 6-7 | 整理 + 演练 | 面试话术 + 演示准备 |

### 如果时间只有 3 天

只做 **P0-A + P0-B**，这两个最能讲故事，且底层技术（RAG + Prompt 工程）正好命中 JD。

### 如果时间只有 1 天

只做 **P0-A 的简化版**：去掉多触发器配置，只做"连续工作 2h 提醒休息"一个场景，但把 RAG 链路做完整。一个讲得深的场景比五个浅的场景更有说服力。

### 面试演示准备

- [ ] 手机里备好项目截图（宠物主动对话截图、人格化日报截图、架构图）
- [ ] 准备 2 分钟的项目演示视频（屏幕录制）
- [ ] 能现场跑项目演示效果（如果面试允许带电脑）
- [ ] 准备一张架构图，标注 RAG 链路和 Prompt 模板位置

---

## 测试要求

每个阶段新增的功能都需要配套测试：

| 阶段 | 测试类型 | 最低覆盖率 |
|------|----------|-----------|
| P0-A | 单元测试（触发条件判断、上下文构造、冷却时间） | 80% |
| P0-B | 单元测试（prompt 构造、人格注入） | 80% |
| P1-A | 单元测试（模板加载、变量插值、热加载） | 80% |
| P1-B | 手动测试（脚本在干净环境跑通） | — |
| P2 | 单元测试 + 集成测试 | 80% |
