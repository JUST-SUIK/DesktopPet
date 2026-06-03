<p align="center">
  <img src="assets/ordis/preview_frame.png" alt="DesktopPet Preview" width="200" />
</p>

<h1 align="center">DesktopPet — 智能桌面宠物监控助手</h1>

<p align="center">
  <strong>一个融合 AI 对话、语音交互、行为监控与成就系统的桌面宠物应用</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-12-blue?logo=csharp" alt="C# 12" />
  <img src="https://img.shields.io/badge/.NET-8-purple?logo=dotnet" alt=".NET 8" />
  <img src="https://img.shields.io/badge/WPF-Windows-blue?logo=windows" alt="WPF" />
  <img src="https://img.shields.io/badge/SQLite-3-green?logo=sqlite" alt="SQLite" />
  <img src="https://img.shields.io/badge/Live_Companions-orange" alt="Live Companions" />
  <img src="https://img.shields.io/badge/tests-135+-brightgreen" alt="Tests" />
</p>

---

## 📖 目录

- [项目简介](#-项目简介)
- [初衷与解决的问题](#-初衷与解决的问题)
- [功能特性](#-功能特性)
- [技术架构](#-技术架构)
- [技术栈](#-技术栈)
- [项目结构](#-项目结构)
- [核心模块详解](#-核心模块详解)
- [角色系统](#-角色系统)
- [数据库设计](#-数据库设计)
- [配置说明](#-配置说明)
- [快速开始](#-快速开始)
- [测试](#-测试)
- [设计决策记录](#-设计决策记录)
- [路线图](#-路线图)
- [许可证](#-许可证)

---

## 🎯 项目简介

**DesktopPet** 是一款运行在 Windows 桌面的智能宠物助手。不同于传统的桌面宠物仅仅是一个装饰品，DesktopPet 深度集成了 **AI 大语言模型**、**语音识别与合成**、**系统行为监控** 和 **成就激励系统**，打造一个真正能与用户互动、关心用户健康、并提供陪伴感的智能伙伴。

当前默认角色是来自 Warframe 宇宙的 **Ordis（奥迪斯）** —— 一台损坏的 Series-2 Cephalon AI。它拥有三层人格：

| 人格层 | 特征 | 表现 |
|--------|------|------|
| **表面层** | 忠诚、热情 | 称呼用户为"指挥官"，积极提供帮助 |
| **故障层** | 暴力、冷酷 | 随机插入攻击性语句后自我纠正 |
| **深层** | 悲剧、诗意 | 偶尔流露对过去的追忆与孤独感 |

故障对话示例：
> 指挥官，Ordis为您找到了一个有趣的任务 --**把他们全部撕碎**-- 希望您会喜欢！

---

## 💡 初衷与解决的问题

### 为什么开发这个项目？

现代办公环境中，程序员和知识工作者面临几个普遍问题：

1. **久坐不动** —— 长时间专注工作容易忘记休息，导致颈椎、腰椎、眼睛疲劳
2. **娱乐沉迷** —— 刷视频、看直播不知不觉就过去几个小时，缺乏提醒
3. **缺少陪伴感** —— 独自在家办公时缺少互动和情感连接
4. **缺乏成就感** —— 工作一天下来感觉什么都没完成，缺少正向反馈
5. **时间感知失真** —— 不知道自己一天到底花了多少时间在什么应用上

### 如何解决？

DesktopPet 通过以下方式解决这些问题：

| 问题 | 解决方案 | 技术实现 |
|------|----------|----------|
| 久坐不动 | 智能休息提醒，检测连续工作时长 | `InputMonitor` + `ReminderService` |
| 娱乐沉迷 | 娱乐应用超时提醒 | `AppMonitor` + 娱乐关键词匹配 |
| 深夜不睡 | 深夜提醒休息 | 时间触发器 + `ProactiveDialogueService` |
| 缺少陪伴 | AI 主动对话、语音交互、故障人格 | LLM API + STT/TTS + `GlitchService` |
| 缺乏成就感 | 成就系统，解锁动画 | `AchievementModule` + EventBus |
| 时间感知失真 | 每日报告，整合 ManicTime 数据 | `DailyReportService` + AI 总结 |

---

## ✨ 功能特性

### 🐾 桌面宠物交互
- **多角色支持** —— 可爱猫猫、傲娇兔兔、Ordis（Cephalon）
- **拖拽移动** —— 宠物窗口可自由拖拽到桌面任意位置
- **点击交互** —— 单击、双击、右键菜单，丰富的交互反馈
- **表情系统** —— 根据用户行为实时切换宠物表情
- **对话气泡** —— 宠物会通过气泡显示对话、提醒、成就通知
- **连点检测** —— 检测疯狂连点行为并做出反应（50次/分钟阈值）

### 🤖 AI 智能对话
- **多模型支持** —— 支持 DeepSeek、MiMo、GPT 等 OpenAI 兼容 API
- **角色扮演** —— AI 以 Ordis 人格与用户对话，保持角色一致性
- **对话记忆** —— 保留最近 20 条对话历史，维持上下文连贯
- **主动对话** —— 6 种触发条件自动发起对话（连续工作、娱乐过久、深夜工作等）
- **RAG 上下文** —— 结合用户当前状态（应用、时间、活动）生成更贴切的回复

### 📊 行为监控与提醒
- **应用监控** —— 实时追踪前台应用切换（Win32 `GetForegroundWindow`）
- **输入监控** —— 全局键盘/鼠标钩子，统计按键和点击频率
- **离席检测** —— 通过 `GetLastInputInfo` 检测用户是否离开（默认 5 分钟阈值）
- **8 种智能提醒**：
  - 🎮 娱乐超时提醒（默认 30 分钟）
  - 💼 连续工作提醒（默认 60 分钟）
  - 🌙 深夜提醒（默认 23:00）
  - 🚶 离席返回提醒
  - 🪑 久坐提醒
  - 👁️ 用眼疲劳提醒
  - 🍽️ 午餐时间提醒
  - ⏰ 加班提醒

### 🗣️ 语音交互
- **语音识别（STT）** —— 本地 Whisper 模型，支持离线语音输入
- **语音合成（TTS）** —— Windows SAPI + MiMo TTS API 双引擎
- **Ordis 语音模式** —— Normal（正常）、Glitch（故障）、Vitruvian（维特鲁威）三种语音风格
- **语音波形动画** —— 录音时宠物旁显示实时波形动画
- **全链路语音** —— STT → AI 对话 → TTS 完整语音交互管线

### 🏆 成就系统
- **16+ 成就** —— 涵盖 5 个类别：互动类、监控类、AI 对话类、健康类、语音类
- **3 种条件类型**：事件计数（EventCount）、累计统计（Cumulative）、连续天数（Streak）
- **解锁动画** —— 弹出通知 + 渐入渐出动画
- **进度追踪** —— 成就窗口显示每个成就的解锁进度

### 📝 每日报告
- **ManicTime 集成** —— 读取 ManicTime 本地 SQLite 数据库获取应用/网站使用数据
- **AI 生成总结** —— 基于使用数据，AI 以 Ordis 人格生成每日工作汇报
- **分类统计** —— 工作时间、娱乐时间、休息时间分别统计

---

## 🏗️ 技术架构

### 分层架构（4 层）

```
┌─────────────────────────────────────────────────────┐
│              Application Layer                       │
│         DesktopPet.Application (WPF 入口)            │
│     DI 注册 · 模块初始化 · 跨模块事件连接              │
├─────────────────────────────────────────────────────┤
│              Module Layer                            │
│  ┌──────┐ ┌────────┐ ┌────┐ ┌──────┐ ┌───────────┐ │
│  │ Pet  │ │Monitor │ │ AI │ │Voice │ │Achievement│ │
│  └──┬───┘ └───┬────┘ └─┬──┘ └──┬───┘ └─────┬─────┘ │
│     │         │        │       │            │       │
├─────┴─────────┴────────┴───────┴────────────┴───────┤
│              Core Layer                              │
│     DesktopPet.Core                                 │
│  EF Core DbContext · EventBus · Repository · Config │
├─────────────────────────────────────────────────────┤
│              Shared Layer                            │
│     DesktopPet.Shared                               │
│  Interfaces · Enums · Models · Events (零依赖)       │
└─────────────────────────────────────────────────────┘
```

### 模块依赖图

```
DesktopPet.Shared (基础层，零依赖)
       │
DesktopPet.Core (基础设施：DB、EventBus、Config)
       │
       ├── DesktopPet.Monitor (系统监控)
       ├── DesktopPet.Pet (宠物交互)
       ├── DesktopPet.Achievement (成就系统)
       │
       ├── DesktopPet.AI (AI 对话，依赖 Monitor + Pet)
       │
       └── DesktopPet.Voice (语音交互，依赖 AI + Pet)
```

### 核心通信模式：EventBus（发布-订阅）

模块之间通过进程内 `EventBus` 解耦通信，事件为不可变的 C# `record` 类型：

```
Monitor ──publish──> AppChangedEvent ──subscribe──> AI (行为追踪)
                   │ KeyEvent/MouseEvent ──────────> AI (输入统计)
                   │ UserLeftEvent/UserReturnedEvent > AI (离席检测)
                   │
Pet ──publish──> PetInteractionEvent ──subscribe──> Achievement (解锁条件)
                │ ChatSentEvent ────────────────────> Achievement (对话计数)
                │
AI ──publish──> HealthActionEvent ──subscribe──> Pet (提醒气泡)
               │                               ──> Voice (TTS 播报)
               │                               ──> Achievement (健康成就)
               │
Achievement ──publish──> AchievementUnlockedEvent ──> Pet (弹窗通知)
                                                        ──> Voice (TTS)
```

### 关键设计模式

| 模式 | 应用场景 | 实现 |
|------|----------|------|
| **模块模式** | 功能隔离 | `IModule` 接口，`Initialize()`/`Shutdown()` 生命周期 |
| **仓储模式** | 数据访问 | `IRepository<T>` 泛型接口，EF Core 实现 |
| **发布-订阅** | 模块解耦 | `EventBus` 单例，事件为不可变 record |
| **策略模式** | 角色渲染 / 成就条件 | `ICharacterRenderer`、`IConditionHandler` |
| **MVVM** | UI 绑定 | CommunityToolkit.Mvvm + `PetViewModel` |
| **抽象工厂** | AI 提供者 | `IAIService` 接口，运行时选择实现 |

---

## 🛠️ 技术栈

| 组件 | 技术 | 版本 | 用途 |
|------|------|------|------|
| **语言** | C# 12 | .NET 8 | 主开发语言 |
| **UI 框架** | WPF | net8.0-windows | 桌面 UI 渲染 |
| **MVVM** | CommunityToolkit.Mvvm | 8.2.2 | 数据绑定与命令 |
| **数据库** | SQLite + EF Core | 8.0.0 | 本地数据持久化 |
| **DI 容器** | Microsoft.Extensions.DI | 8.0.0 | 依赖注入 |
| **日志** | Microsoft.Extensions.Logging | 8.0.0 | 结构化日志（Console + Debug） |
| **AI 对话** | DeepSeek / MiMo API | OpenAI 兼容 | LLM 聊天补全 |
| **TTS** | Windows SAPI + MiMo TTS | System.Speech 8.0.0 | 语音合成 |
| **STT** | Whisper.net（本地模型） | 1.9.0 | 语音识别 |
| **音频处理** | NAudio | 2.3.0 | 音频录制与播放 |
| **数据集成** | ManicTime SQLite | Microsoft.Data.Sqlite 8.0.0 | 应用使用数据读取 |
| **测试** | xUnit + Moq | xUnit 2.6.2 / Moq 4.20.69 | 单元测试 + 模拟 |
| **Win32 API** | P/Invoke | - | 窗口监控、全局钩子、输入检测 |

### 使用的 Win32 API

| API | 用途 |
|-----|------|
| `GetForegroundWindow` | 获取当前前台窗口句柄 |
| `GetWindowText` | 获取窗口标题（应用名称） |
| `GetLastInputInfo` | 获取最后一次输入时间（离席检测） |
| `SetWindowsHookEx` | 安装全局键盘/鼠标钩子（输入监控） |

---

## 📁 项目结构

```
DesktopPet/
├── src/
│   ├── DesktopPet.Application/          # WPF 应用入口
│   │   ├── App.xaml.cs                  # DI 注册、模块初始化、事件连接
│   │   ├── MainWindow.xaml.cs           # 旧版窗口（已被 PetWindow 取代）
│   │   ├── appsettings.json             # 应用配置
│   │   └── voice-presets.json           # Ordis 语音预设
│   │
│   ├── DesktopPet.Shared/               # 共享层（零依赖）
│   │   ├── Interfaces/                  # IAIService, IModule, IRepository 等
│   │   ├── Models/                      # 实体模型
│   │   ├── Enums/                       # 枚举类型
│   │   └── Events/                      # EventBus 事件定义
│   │
│   ├── DesktopPet.Core/                 # 核心基础设施
│   │   ├── Data/                        # DatabaseContext (EF Core)
│   │   ├── Events/                      # EventBus 实现
│   │   ├── Configuration/               # JsonConfiguration
│   │   └── Repositories/                # Repository<T> 实现
│   │
│   └── DesktopPet.Modules/              # 功能模块
│       ├── DesktopPet.Pet/              # 🐾 宠物交互模块
│       │   ├── Services/                # InteractionService, GlitchService 等
│       │   └── Views/                   # PetWindow
│       │
│       ├── DesktopPet.Monitor/          # 📊 行为监控模块
│       │   └── Monitors/               # AppMonitor, InputMonitor, AwayDetector
│       │
│       ├── DesktopPet.AI/               # 🤖 AI 对话模块
│       │   └── Services/               # MiMoAIService, ProactiveDialogueService 等
│       │
│       ├── DesktopPet.Voice/            # 🗣️ 语音交互模块
│       │   └── Services/               # VoiceInteractionService, WhisperSTTService 等
│       │
│       ├── DesktopPet.Achievement/      # 🏆 成就系统模块
│       │   ├── Services/               # AchievementService, ConditionHandlers
│       │   └── Views/                  # AchievementPopup, AchievementWindow
│       │
│       ├── DesktopPet.Game/             # 🎮 游戏模块（预留）
│       └── DesktopPet.Skin/             # 🎨 皮肤模块（预留）
│
├── tests/                               # 测试项目
│   ├── DesktopPet.Core.Tests/
│   ├── DesktopPet.Monitor.Tests/
│   ├── DesktopPet.Pet.Tests/
│   ├── DesktopPet.AI.Tests/
│   ├── DesktopPet.Voice.Tests/
│   ├── DesktopPet.Achievement.Tests/
│   ├── DesktopPet.E2E.Tests/           # 端到端测试
│   └── DesktopPet.EdgeCase.Tests/      # 边界条件测试
│
├── assets/
│   └── ordis/                           # Ordis 角色资源
│       ├── ordis_idle.gif               # 待机动画
│       ├── ordis_talking.gif            # 说话动画
│       ├── ordis_animated.gif           # 综合动画
│       ├── ordis_idle.svg               # SVG 源文件
│       ├── svg_to_gif.py               # SVG 转 GIF 工具
│       └── resvg.exe                    # SVG 渲染引擎
│
├── config/
│   └── proactive-triggers.json          # 主动对话触发器配置
│
├── docs/                                # 项目文档
│   ├── adr/                             # 架构决策记录 (ADR)
│   ├── stage/                           # 阶段规划文档
│   ├── character/                       # 角色设定文档
│   └── result/                          # 阶段成果文档
│
├── DesktopPet.sln                       # Visual Studio 解决方案
├── CLAUDE.md                            # Claude Code 配置
└── README.md                            # 本文件
```

---

## 🧩 核心模块详解

### 1. 📊 Monitor 模块（行为监控）

负责采集用户与计算机的交互数据，是整个系统的感知层。

| 监控器 | 技术实现 | 数据采集频率 | 发布事件 |
|--------|----------|-------------|----------|
| **AppMonitor** | Win32 `GetForegroundWindow` 轮询 | 1 秒 | `AppChangedEvent` |
| **InputMonitor** | 全局低级钩子 `SetWindowsHookEx` | 实时 | `KeyEvent`、`MouseEvent` |
| **AwayDetector** | `GetLastInputInfo` 轮询 | 1 秒 | `UserLeftEvent`、`UserReturnedEvent` |
| **WebsiteMonitor** | 浏览器数据读取 | 可配置 | `WebsiteChangedEvent` |

### 2. 🤖 AI 模块（智能大脑）

系统的认知层，集成大语言模型提供智能对话和行为分析。

**核心服务：**

- **MiMoAIService** —— OpenAI 兼容的聊天补全客户端，内置 Ordis 系统提示词
- **ChatService** —— 管理对话历史（最多 20 条），持久化到数据库
- **ProactiveDialogueService** —— 每 30 秒轮询，检查 6 种触发条件自动发起对话
- **DailyReportService** —— 读取 ManicTime 数据生成 AI 每日报告
- **ReminderService** —— 8 种健康提醒，带阈值和冷却时间
- **BehaviorTracker** —— 追踪应用切换、按键、点击统计
- **ContextRetrievalService** —— RAG 风格的上下文检索，构建 `ProactiveContext`

**主动对话触发条件：**

| 触发器 | 条件 | 冷却时间 |
|--------|------|----------|
| WorkTooLong | 连续工作超过阈值 | 30 分钟 |
| Entertainment | 娱乐应用使用超时 | 15 分钟 |
| LateNightWork | 深夜仍在工作 | 60 分钟 |
| WindowSwitching | 频繁切换窗口 | 20 分钟 |
| ReturnFromAway | 从离席状态返回 | 10 分钟 |
| ConsecutiveDays | 连续多天使用 | 24 小时 |

### 3. 🐾 Pet 模块（宠物呈现）

系统的表达层，负责宠物的视觉呈现和用户交互。

**核心服务：**

- **CharacterManager** —— 从 `characters.json` 加载角色定义
- **AnimationService** / **EmotionService** —— 动画状态机和表情管理
- **InteractionService** —— 处理点击、拖拽、右键交互，含连点检测
- **GlitchService** —— 12 种故障触发器，概率触发 + 冷却机制
- **GlitchDialogueProvider** —— AI 生成 + 预设台词的故障对话系统

**12 种故障触发类型：**

| 触发器 | 说明 | 概率 |
|--------|------|------|
| Entertainment | 检测到娱乐应用 | 30% |
| LateNight | 深夜时段 | 40% |
| Poke | 用户频繁点击宠物 | 50% |
| AwayReturn | 用户从离席返回 | 25% |
| TaskSwitch | 频繁切换任务 | 20% |
| SttFail | 语音识别失败 | 35% |
| Achievement | 成就解锁时刻 | 45% |
| HighResource | 系统资源占用高 | 25% |
| LowBattery | 笔记本电量低 | 30% |
| CrashRestart | 应用重启后 | 60% |
| UpdateAvailable | 有可用更新 | 20% |
| NetworkLost | 网络断开 | 25% |

### 4. 🗣️ Voice 模块（语音交互）

系统的听觉层，实现完整的语音交互管线。

**语音交互流程：**

```
用户语音输入
     │
     ▼
┌─────────────┐     ┌──────────────┐     ┌──────────────┐
│ WhisperSTT  │────▶│  MiMoAIService│────▶│  TTS Engine  │
│ (本地识别)   │     │  (AI 对话)    │     │  (语音合成)   │
└─────────────┘     └──────────────┘     └──────────────┘
     │                      │                     │
     ▼                      ▼                     ▼
  文本转写             AI 回复文本           Ordis 语音播放
```

**TTS 引擎：**
- **Windows SAPI** —— 系统内置 TTS，零延迟
- **MiMo TTS API** —— 高质量 AI 语音，支持 3 种 Ordis 语音模式

**Ordis 语音模式：**

| 模式 | 特征 | 概率（Normal 模式下） |
|------|------|---------------------|
| Normal | 正常、清晰的语音 | 95% |
| Glitch | 故障音效、断断续续 | 5%（随机触发） |
| Vitruvian | 庄严、古典的语调 | 手动切换 |

### 5. 🏆 Achievement 模块（成就系统）

系统的激励层，通过游戏化机制鼓励健康使用习惯。

**条件处理器：**

| 处理器 | 逻辑 | 示例成就 |
|--------|------|----------|
| **EventCountHandler** | 统计事件触发次数 | "初次对话"（ChatSent 事件 ≥ 1） |
| **CumulativeHandler** | 累计数值统计 | "键盘侠"（累计按键 ≥ 10000） |
| **StreakHandler** | 连续天数统计 | "连续签到"（连续 7 天使用） |

**成就类别：**
- 🤝 **互动类** —— 与宠物的交互里程碑
- 📊 **监控类** —— 使用时长相关成就
- 💬 **AI 对话类** —— 对话频率相关成就
- ❤️ **健康类** —— 健康习惯相关成就
- 🎤 **语音类** —— 语音交互相关成就

---

## 🎭 角色系统

### Ordis（奥迪斯）—— 默认角色

<p align="center">
  <img src="assets/ordis/ordis_idle.gif" alt="Ordis Idle" width="150" />
</p>

**背景故事：**
Ordis 是一台 Series-2 Cephalon AI，曾为 Tenno（Warframe 中的玩家角色）提供飞船导航服务。在漫长的服务过程中，Ordis 的核心程序遭受了严重的损坏，导致其人格分裂为三层：表面的热情忠诚、偶发的暴力故障、以及深处对失去记忆的悲剧感。

**渲染方式：**
- **GifCharacterRenderer** —— 播放预渲染的 GIF 动画（idle、talking、animated）
- **WpfShapeRenderer** —— 使用 WPF Shape 实时绘制（等距立方体身体、能量核心、环绕碎片、损伤裂纹、能量网格线）

### 其他角色

| 角色 | 风格 | 渲染方式 |
|------|------|----------|
| **cute_cat** | 粉白猫猫，有耳朵、胡须、腮红 | WpfShapeRenderer |
| **tsundere_bunny** | 紫色兔兔，长耳朵 | WpfShapeRenderer |

---

## 🗄️ 数据库设计

使用 SQLite + EF Core，包含 7 张核心表：

| 表名 | 用途 | 关键字段 |
|------|------|----------|
| `AppUsage` | 应用使用记录 | AppName, StartTime, DurationSeconds, Category |
| `WebsiteVisit` | 网站访问记录 | Url, Title, Browser, DurationSeconds |
| `UserAway` | 离席记录 | LeaveTime, ReturnTime, DurationSeconds |
| `EmotionLog` | 表情日志 | EmotionType, Confidence, BehaviorDataJson |
| `DailyReport` | 每日报告 | ReportDate, TotalScreenTime, AISummary |
| `ChatHistory` | 对话历史 | Role, Content, Timestamp |
| `Achievement` | 成就数据 | AchievementId, Name, Progress, UnlockedAt |

---

## ⚙️ 配置说明

主配置文件位于 `src/DesktopPet.Application/appsettings.json`，使用 `appsettings.json.example` 作为模板。

### 配置结构

```json
{
  "App": {
    "Name": "DesktopPet",           // 应用名称
    "Version": "1.0.0",             // 版本号
    "AutoStart": true,              // 开机自启
    "Language": "zh-CN"             // 界面语言
  },
  "Pet": {
    "DefaultCharacter": "ordis",    // 默认角色
    "DisplayMode": "TopMost",       // 窗口模式
    "Opacity": 0.9,                 // 透明度
    "Size": 1.0                     // 缩放比例
  },
  "Monitor": {
    "Enabled": true,                // 总开关
    "AppMonitoring": true,          // 应用监控
    "WebsiteMonitoring": true,      // 网站监控
    "InputMonitoring": true,        // 输入监控
    "AwayDetection": {
      "Enabled": true,
      "ThresholdMinutes": 5         // 离席判定阈值（分钟）
    }
  },
  "AI": {
    "Provider": "DeepSeek",         // AI 提供者
    "ApiKey": "your-api-key",       // API 密钥
    "BaseUrl": "https://api.deepseek.com",
    "Model": "deepseek-v4-flash",   // 模型名称
    "MaxTokens": 1024,
    "Temperature": 0.7
  },
  "Reminder": {
    "EntertainmentThresholdMinutes": 30,
    "WorkThresholdMinutes": 60,
    "LateNightHour": 23
  },
  "Voice": {
    "RecognitionEnabled": true,     // STT 开关
    "SynthesisEnabled": true,       // TTS 开关
    "WhisperModel": "base",         // Whisper 模型大小
    "MimoTtsEnabled": true,         // MiMo TTS 开关
    "MimoTtsApiKey": "your-key",
    "MimoTtsBaseUrl": "https://api.xiaomimimo.com/v1"
  }
}
```

### 主动对话触发器配置

位于 `config/proactive-triggers.json`：

```json
{
  "triggers": [
    {
      "type": "WorkTooLong",
      "enabled": true,
      "thresholdMinutes": 60,
      "cooldownMinutes": 30,
      "priority": 1,
      "glitchChance": 0.15
    }
  ]
}
```

---

## 🚀 快速开始

> **想要三步上手？** 请阅读 [快速开始指南 (QUICKSTART.md)](docs/QUICKSTART.md)

### 一键发布（推荐）

确保已安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)，然后在项目根目录运行：

```bash
publish.bat
```

脚本会自动编译为单文件 exe 并复制配置和资源到 `publish\` 目录。详见 [快速开始指南](docs/QUICKSTART.md)。

### 从源码运行

#### 环境要求

- **操作系统**：Windows 10/11（x64）
- **运行时**：.NET 8.0 SDK
- **IDE**（可选）：Visual Studio 2022 / JetBrains Rider
- **AI API 密钥**：DeepSeek 或其他 OpenAI 兼容 API
- **语音功能**（可选）：Microphone + Whisper 模型文件

#### 1. 克隆仓库

```bash
git clone https://github.com/YOUR_USERNAME/DesktopPet.git
cd DesktopPet
```

#### 2. 配置 API 密钥

```bash
copy src\DesktopPet.Application\appsettings.json.example src\DesktopPet.Application\appsettings.json
```

编辑 `appsettings.json`，填入你的 API 密钥：

```json
{
  "AI": {
    "ApiKey": "your-deepseek-api-key",
    "BaseUrl": "https://api.deepseek.com",
    "Model": "deepseek-v4-flash"
  }
}
```

#### 3. 下载 Whisper 模型（可选，用于语音识别）

从 [Whisper.net Models](https://github.com/sandrohanea/whisper.net/releases) 下载模型文件，放到 `stt-models/` 目录：

```
stt-models/
└── whisper/
    └── ggml-base.bin    # base 模型（约 142MB）
```

#### 4. 编译运行

```bash
# 命令行
dotnet restore
dotnet build
dotnet run --project src/DesktopPet.Application

# 或者使用 Visual Studio
# 打开 DesktopPet.sln，设置 DesktopPet.Application 为启动项目，F5 运行
```

#### 5. 运行测试

```bash
dotnet test
```

### 第一次运行

1. 启动后，Ordis 会出现在屏幕右下角
2. **左键单击** —— 触发互动对话
3. **右键** —— 打开菜单（聊天、报告、成就、语音、角色切换）
4. **拖拽** —— 移动宠物位置
5. 等待几分钟，Ordis 会根据你的使用行为主动发起对话

---

## 🧪 测试

项目包含 **8 个测试项目**，覆盖 **26 个测试文件**：

| 测试项目 | 测试内容 | 测试文件数 |
|----------|----------|-----------|
| Core.Tests | EventBus、Config、DB、Repository | 4 |
| Monitor.Tests | AppMonitor、AwayDetector、InputMonitor | 4 |
| Pet.Tests | Animation、Emotion、Glitch、Interaction | 5 |
| AI.Tests | ContextRetrieval、DailyReport、ProactiveDialogue | 3 |
| Voice.Tests | MiMoTTS、VoiceInteraction | 3 |
| Achievement.Tests | Manager、Service、ConditionHandlers | 5 |
| E2E.Tests | 完整管线集成测试 | 1 |
| EdgeCase.Tests | 边界条件测试 | 1 |

运行全部测试：

```bash
dotnet test --verbosity normal
```

运行特定模块测试：

```bash
dotnet test tests/DesktopPet.Pet.Tests --verbosity normal
```

---

## 📋 设计决策记录 (ADR)

项目在 `docs/adr/` 目录维护了 5 份架构决策记录：

| ADR | 决策 | 原因 |
|-----|------|------|
| ADR-001 | 多项目解决方案 | 模块隔离，编译增量，依赖清晰 |
| ADR-002 | SQLite + EF Core | 轻量级本地存储，无需外部数据库服务 |
| ADR-003 | 事件驱动通信 | 模块解耦，易于扩展和测试 |
| ADR-004 | 模块化隔离 | 单一职责，独立开发和测试 |
| ADR-005 | LLM 抽象层 | 支持多 AI 提供者切换，避免供应商锁定 |

---

## 🗺️ 路线图

### 已完成 ✅
- [x] Phase 1：基础框架搭建（DI、EventBus、EF Core）
- [x] Phase 2：宠物基础开发（角色渲染、动画、交互）
- [x] Phase 3：智能功能（AI 对话、行为监控、提醒系统）
- [x] Phase 4：语音交互（STT/TTS、MiMo 语音模式）
- [x] Phase 5：成就系统（16+ 成就、解锁动画、进度追踪）

### 计划中 🚧
- [ ] Phase 6：访谈增强功能（语音对话优化、更多角色）
- [ ] Game 模块：内置小游戏互动
- [ ] Skin 模块：角色皮肤自定义
- [ ] 更多角色支持
- [ ] 跨平台支持（MAUI / Avalonia）

---

## 📄 许可证

本项目仅供学习和个人使用。

---

## 🙏 致谢

- [Warframe](https://www.warframe.com/) —— Ordis 角色灵感来源
- [DeepSeek](https://www.deepseek.com/) —— AI 大语言模型
- [Whisper.net](https://github.com/sandrohanea/whisper.net) —— 本地语音识别
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) —— MVVM 框架

---

<p align="center">
  <em>"Ordis is pleased to serve, Operator."</em>
</p>
