# 成就系统设计文档

**创建日期**: 2026-05-13  
**状态**: 待实现  
**优先级**: 第五阶段（语音交互与提醒增强之后）

---

## 1. 概述

桌宠成就是一种游戏化机制，用于激励健康的电脑使用习惯并增加与桌宠交互的趣味性。用户通过日常使用、健康行为、与桌宠互动等行为自动解锁成就，获得桌宠的正面反馈（气泡、情绪、TTS、通知弹窗）。

### 设计目标

- **激励健康习惯** — 鼓励用户定时休息、规律作息
- **增加粘性** — 用户有动力持续与桌宠互动、探索功能
- **低打扰** — 成就通知不干扰正常工作流
- **易扩展** — 新增成就只需编辑 JSON，新增条件类型只需写一个 handler

---

## 2. 成就分类

| 分类 | 说明 | 示例 |
|------|------|------|
| **首次** (first) | 初次完成某操作的里程碑 | 初次对话、初次换装、初次被拖拽 |
| **里程碑** (milestone) | 累计使用量达阈值 | 累计工作 100 小时、对话 1000 次 |
| **交互** (interaction) | 与桌宠互动相关 | 点击 100 次、拖拽 50 次、连续 7 天互动 |
| **健康** (health) | 听从健康提醒的行为 | 首次起身休息、连续 3 天按时午休、响应 10 次久坐提醒 |
| **隐藏** (hidden) | 特殊条件触发的彩蛋 | 凌晨 3 点还在用、1 分钟内疯狂点击 50 次 |

---

## 3. 架构

### 3.1 模块结构

```
DesktopPet.Achievement/
├── Models/
│   └── AchievementConfig.cs          # JSON 反序列化模型
├── Services/
│   ├── ConditionHandlers/
│   │   ├── IConditionHandler.cs      # 条件处理器接口
│   │   ├── EventCountHandler.cs      # 事件计数型
│   │   ├── CumulativeHandler.cs      # 累计值型
│   │   └── StreakHandler.cs          # 连续达标型
│   ├── AchievementService.cs         # 核心服务：事件监听 + 条件匹配 + 解锁
│   └── AchievementManager.cs         # DB 层：CRUD + 进度更新
├── Views/
│   ├── AchievementPopup.xaml         # 解锁弹窗（左上角，3秒消失）
│   ├── AchievementPopup.xaml.cs
│   ├── AchievementWindow.xaml        # 成就总览列表
│   └── AchievementWindow.xaml.cs
├── ViewModels/
│   └── AchievementViewModel.cs       # 列表窗口绑定
├── achievements.json                 # 成就定义配置文件
├── AchievementModule.cs              # IModule 入口
└── DesktopPet.Achievement.csproj     # net8.0-windows + UseWPF
```

### 3.2 模块关系

```
┌─────────────────┐     EventBus      ┌──────────────────────┐
│  MonitorModule   │ ──── events ───→  │                      │
│  PetModule       │ ──── events ───→  │  AchievementService  │
│  VoiceModule     │ ──── events ───→  │  (条件检查 + 解锁)   │
│  AIModule        │ ──── events ───→  │                      │
└─────────────────┘                    └──────────┬───────────┘
                                                   │
                                    AchievementUnlockedEvent
                                                   │
                    ┌──────────────────────────────┼──────────────────┐
                    │                              │                  │
                    ▼                              ▼                  ▼
          AchievementPopup            PetModule(气泡+情绪)    VoiceModule(TTS)
         (左上角弹窗 3秒)                                               │
                    │                                                   │
                    └────────────── 成就总览窗口 ──────────────────────────┘
                        (右键菜单 → "成就" 打开)
```

### 3.3 依赖关系

- `DesktopPet.Achievement` → `DesktopPet.Shared`（事件、模型、接口）
- `DesktopPet.Achievement` → `DesktopPet.Core`（数据库、仓储）
- 无循环引用：Achievement 不依赖 Pet/Voice/AI 模块，通过 EventBus 发布 `AchievementUnlockedEvent`，由 `App.xaml.cs` 统一接线

---

## 4. 核心组件

### 4.1 配置模型 (AchievementConfig.cs)

```csharp
public class AchievementDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;  // first|milestone|interaction|health|hidden
    public bool Hidden { get; set; }
    public string Icon { get; set; } = "🏆";
    public ConditionDef Condition { get; set; } = new();
}

public class ConditionDef
{
    public string Type { get; set; } = string.Empty;      // event_count|cumulative|streak
    public string Event { get; set; } = string.Empty;     // 事件名或指标名
    public double Threshold { get; set; }
}

public class AchievementConfig
{
    public List<AchievementDefinition> Achievements { get; set; } = new();
}
```

### 4.2 条件处理器接口 (IConditionHandler.cs)

```csharp
public interface IConditionHandler
{
    string ConditionType { get; }  // 对应 condition.type
    Task<bool> CheckAsync(
        AchievementDefinition def,
        Achievement? existing,
        AchievementManager manager);
}
```

每个 handler 只处理一种 condition type。

### 4.3 条件处理器实现

#### EventCountHandler

监听特定事件，统计累计触发次数。

```
事件名 → 每次发生 +1 → 达到 threshold 解锁
```

适用场景：`chat_sent`、`pet_click`、`character_switch` 等一次性或计数型成就。

#### CumulativeHandler

从数据库聚合累计值，与 threshold 比较。

```
指标名 → 查 AppUsage/其他表 SUM(duration) → 是否 >= threshold
```

适用场景：`work_hours`、`screen_hours` 等需要聚合计算的成就。

#### StreakHandler

检查是否连续 N 天完成某行为。

```
行为名 → 查过去 N 天每天是否有记录 → 是否连续达标
```

适用场景：`health_streak`（连续健康行为）、`daily_login`（连续登录）。

### 4.4 核心服务 (AchievementService.cs)

**职责**:

1. **启动时** — 从 `appsettings.json` 读取成就配置路径，加载并解析 `achievements.json`
2. **运行时** — 订阅 EventBus 事件，每次事件到来时匹配相关成就
3. **检测到解锁** — 调用 `AchievementManager.UnlockAsync()` → 发布 `AchievementUnlockedEvent`
4. **注册 handler** — 启动时实例化所有 `IConditionHandler`，按 `ConditionType` 建立映射

```csharp
public class AchievementService
{
    private readonly AchievementManager _manager;
    private readonly Dictionary<string, IConditionHandler> _handlers;
    private List<AchievementDefinition> _definitions;

    public void Start()
    {
        _definitions = LoadConfig();
        SubscribeEvents();
    }

    private async void OnEvent(IEvent evt)
    {
        foreach (var def in _definitions.Where(d => Matches(d, evt)))
        {
            var existing = await _manager.GetAsync(def.Id);
            if (existing?.UnlockedAt != null) continue;

            var handler = _handlers[def.Condition.Type];
            if (await handler.CheckAsync(def, existing, _manager))
            {
                await _manager.UnlockAsync(def);
                _eventBus.Publish(new AchievementUnlockedEvent(/*...*/));
            }
        }
    }
}
```

### 4.5 数据库层 (AchievementManager.cs)

包装 `IRepository<Achievement>`，提供：

- `GetAsync(string achievementId)` — 查单个成就状态
- `UnlockAsync(AchievementDefinition def)` — 标记已解锁，写 `UnlockedAt`
- `UpdateProgressAsync(string id, double progress)` — 更新进度
- `GetAllAsync()` — 获取所有成就状态（用于总览窗口）

已有 `Achievement` 模型字段：`Id`, `AchievementId`, `Name`, `Description`, `UnlockedAt`, `Progress`, `CreatedAt`。DB 中已有 `Achievements` 表。

### 4.6 新增事件

在 `src/DesktopPet.Shared/Models/Events.cs` 中新增：

```csharp
public record ChatSentEvent(string Message) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

public record PetInteractionEvent(string Type) : IEvent  // "click"|"double_click"|"drag"
{
    public DateTime Timestamp => DateTime.Now;
}

public record HealthActionEvent(string Action) : IEvent  // "break_taken"|"eye_rest"|"lunch_taken"
{
    public DateTime Timestamp => DateTime.Now;
}
```

---

## 5. UI 设计

### 5.1 解锁弹窗 (AchievementPopup)

- **位置**: 屏幕左上角，距顶部 20px、左边 20px
- **布局**: 图标 + 成就名称 + "解锁成就" 标签
- **显示时长**: 3 秒后自动淡出消失
- **风格**: 半透明背景、圆角、无边框窗口
- **频控**: 10 秒内不重复弹出（防止批量解锁刷屏）

```
┌──────────────────────────────────┐
│  🏆  解锁成就！                    │
│      初次对话                      │
└──────────────────────────────────┘
```

### 5.2 成就总览窗口 (AchievementWindow)

- **打开方式**: 右键菜单 → "成就"
- **窗口大小**: 400 x 500，可调整
- **布局**: 分类 Tab 或平铺列表，每组成就显示：

```
┌─────────────────────────────────────┐
│  🏆 我的成就                1/12    │
├─────────────────────────────────────┤
│ ✅ 初次对话                         │
│    2026-05-13 20:30                 │
├─────────────────────────────────────┤
│ ⏳ 工作狂       ████░░░░ 40%       │
│    累计工作 100 小时                │
├─────────────────────────────────────┤
│ ❓ 深夜达人                         │
│    凌晨还在使用的秘密成就           │
└─────────────────────────────────────┘
```

- 已解锁：绿色 ✅ + 解锁时间
- 进行中：进度条 + 百分比
- 未解锁（非隐藏）：❓ + 描述可见
- 未解锁（隐藏）：完全显示 ❓❓❓，描述不展示

### 5.3 桌宠反馈

`App.xaml.cs` 中接线：

```csharp
_eventBus.Subscribe<AchievementUnlockedEvent>(async e =>
{
    // 1. 显示成就弹窗
    _achievementModule?.ShowPopup(e.Achievement);

    // 2. 桌宠气泡
    _petModule?.InteractionService?.ShowDialogue(
        $"🎉 解锁成就：{e.Achievement.Name}！", TimeSpan.FromSeconds(4));

    // 3. 情绪变化
    _petModule?.EmotionService?.SetEmotion(EmotionType.Happy);

    // 4. TTS 播报
    if (_voiceModule?.VoiceInteraction != null)
        await _voiceModule.VoiceInteraction.SpeakAsync($"解锁成就：{e.Achievement.Name}");
});
```

---

## 6. 初始成就列表

### 首次类

| ID | 名称 | 条件 | 隐藏 |
|----|------|------|------|
| first_chat | 初次对话 | chat_sent >= 1 | 否 |
| first_switch | 换装达人 | character_switch >= 1 | 否 |
| first_interaction | 初次触摸 | pet_click >= 1 | 否 |

### 里程碑类

| ID | 名称 | 条件 | 隐藏 |
|----|------|------|------|
| work_50h | 半个工作狂 | work_hours >= 50 | 否 |
| work_100h | 工作狂 | work_hours >= 100 | 否 |
| chat_100 | 话匣子 | chat_sent >= 100 | 否 |
| click_1000 | 点点点 | pet_click >= 1000 | 否 |

### 交互类

| ID | 名称 | 条件 | 隐藏 |
|----|------|------|------|
| drag_50 | 拖家带口 | pet_drag >= 50 | 否 |
| chat_7d | 每日一聊 | chat_streak >= 7 | 否 |

### 健康类

| ID | 名称 | 条件 | 隐藏 |
|----|------|------|------|
| first_break | 初次休息 | break_taken >= 1 | 否 |
| health_3d | 健康三日 | health_streak >= 3 | 否 |
| health_7d | 健康一周 | health_streak >= 7 | 否 |
| lunch_5 | 按时吃饭 | lunch_taken >= 5 | 否 |

### 隐藏类

| ID | 名称 | 条件 | 隐藏 |
|----|------|------|------|
| night_owl | 夜猫子 | work_hour >= 2 && now.Hour < 6 | 是 |
| click_spam | 连击王 | clicks_in_1min >= 50 | 是 |
| overtime_king | 加班皇帝 | overtime_hours >= 5 in one day | 是 |

---

## 7. 错误处理

| 场景 | 处理方式 |
|------|----------|
| achievements.json 不存在 | 启动时警告日志，使用空列表 |
| JSON 格式错误 | 捕获异常，警告日志，使用空列表 |
| 未知 condition.type | 跳过该成就，警告日志 |
| DB 写入失败 | 捕获异常，不中断当前流程 |
| 批量解锁 | 10 秒频控，弹窗队列显示 |

---

## 8. 测试策略

| 层级 | 测试内容 | 框架 |
|------|----------|------|
| 单元测试 | EventCountHandler 阈值判断逻辑 | xUnit + Moq |
| 单元测试 | CumulativeHandler 聚合逻辑 | xUnit + Moq |
| 单元测试 | AchievementService 事件匹配逻辑 | xUnit + Moq |
| 单元测试 | AchievementManager CRUD | xUnit + SQLite InMemory |
| 集成测试 | EventBus → AchievementService → 解锁 | xUnit |
| UI 测试 | 弹窗显示/自动隐藏/成就列表 | 手动验证 |

---

## 9. 边界情况

- **重复解锁**: 已解锁成就跳过所有检查
- **进度溢出**: Progress 上限为 threshold，解锁后不再更新
- **应用重启**: 成就进度存 DB，重启后正确恢复
- **成就新增**: 新增 JSON 条目后，已有进度继续累积（而非重置）
- **隐藏成就**: 解锁前完全不可见（不显示在总览列表中）
- **冷启动首次**: 首次运行时有历史数据（如已用 200 小时的用户），启动时扫描一次全量成就

---

## 10. 开放问题

1. 成就弹窗是否需要动画（淡入/淡出）？
2. 是否支持成就分享（截图/文字复制）？
3. 连续类成就是否需要"断掉"机制（中断后从头开始）？

---

**文档版本**: 1.0  
**更新日期**: 2026-05-13
