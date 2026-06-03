# P1 阶段技术细节文档

> **阶段目标**：Prompt 系统化管理 + 一键部署 + 多角色支持 + 调试工具，展示模板化 Prompt 工程和产品交付能力。
>
> **编写日期**：2026-06-03

---

## 一、P1-A：Prompt 模板化系统

### 1.1 功能定义

将所有硬编码在 C# 代码中的 AI prompt 抽取为 JSON 配置文件，支持变量插值，启动时统一加载。

### 1.2 当前 Prompt 分布（硬编码）

| 位置 | 内容 | 模板 ID |
|------|------|---------|
| `MiMoAIService.GetSystemPrompt()` | 对话人格 | `chat_persona` |
| `DailyReportPromptBuilder.BuildSystemPrompt()` | 日报 System | `daily_report_system` |
| `DailyReportPromptBuilder.BuildUserPrompt()` | 日报 User | `daily_report_user` |
| `ProactiveDialogueService.BuildSystemPrompt()` | 主动对话 System | `proactive_system` |
| `ProactiveDialogueService.BuildUserPrompt()` | 主动对话 User | `proactive_user` |
| `GlitchDialogueProvider.BuildSystemPrompt()` | Glitch 台词 | `glitch_dialogue` |

### 1.3 JSON 模板结构

```json
{
  "templates": {
    "chat_persona": {
      "description": "对话人格 System Prompt",
      "systemPrompt": "你是 {characterName}，{characterDescription}...\n\n## 说话规则\n1. 用第三人称自称 \"{characterName}\"——绝对不能说\"我\"\n...",
      "variables": ["characterName", "characterDescription"]
    },
    "daily_report_system": {
      "description": "日报 System Prompt",
      "systemPrompt": "你是 {characterName}，{characterDescription}...\n\n## 说话规则\n...",
      "variables": ["characterName", "characterDescription"]
    },
    "daily_report_user": {
      "description": "日报 User Prompt",
      "userPrompt": "{characterName} 今日数据：\n- 屏幕时间：{screenTime}\n- 工作时间：{workTime}\n- 娱乐时间：{entertainmentTime}\n- Top 应用：{topApps}\n请用 {characterName} 的口吻写今日战报。",
      "variables": ["characterName", "screenTime", "workTime", "entertainmentTime", "topApps"]
    },
    "proactive_system": {
      "description": "主动对话 System Prompt",
      "systemPrompt": "你是 {characterName}，{characterDescription}...\n\n## Glitch 概率\n当前场景的 glitch 概率为 {glitchChance}。",
      "variables": ["characterName", "characterDescription", "glitchChance"]
    },
    "proactive_user": {
      "description": "主动对话 User Prompt",
      "userPrompt": "当前场景：{triggerType}\n用户数据：\n- 最近使用了：{recentApps}\n- 今天屏幕时间：{todayScreenTime}\n- 当前时间：{currentTime}\n- 连续工作天数：{consecutiveDays} 天\n\n{instruction}\n\n请用 {characterName} 的口吻生成一句主动提醒。",
      "variables": ["triggerType", "recentApps", "todayScreenTime", "currentTime", "consecutiveDays", "instruction", "characterName"]
    },
    "glitch_dialogue": {
      "description": "Glitch 台词生成 Prompt",
      "systemPrompt": "你是 {characterName}，{characterDescription}...\n\n## 当前触发情境\n{triggerContext}\n\n## 输出要求\n只输出一行台词，不要任何解释。台词长度 1-3 句。包含一个 glitch 插入。",
      "variables": ["characterName", "characterDescription", "triggerContext"]
    }
  }
}
```

### 1.4 变量插值语法

使用 `{变量名}` 语法，与 C# string interpolation 一致：

```
输入：你是 {characterName}，一个破损的 {characterType}。
变量：{ "characterName": "Ordis", "characterType": "Cephalon" }
输出：你是 Ordis，一个破损的 Cephalon。
```

实现方式：简单的 `string.Replace("{key}", value)` 循环。

### 1.5 加载策略

**启动时加载一次，不热加载。**

理由：
- 模板变更极少（只在调试阶段）
- 丢失变更无影响（用旧版本继续工作）
- 调试时重启软件即可（几秒）

Fallback 机制：
- JSON 加载失败 → 使用 C# 中的硬编码默认值
- 模板中缺少变量 → 保留原始 `{key}` 不替换，记录警告日志

### 1.6 多角色支持

模板文件按角色组织：

```
config/
  prompt-templates.json        ← 默认模板（Ordis）
  characters/
    ordis.json                  ← Ordis 角色配置
    lotus.json                  ← Lotus 角色配置（示例）
```

每个角色配置包含：
```json
{
  "id": "ordis",
  "name": "Ordis",
  "templateOverrides": {
    "chat_persona": "ordis_chat_persona",
    "daily_report_system": "ordis_daily_report"
  }
}
```

切换角色时，`PromptTemplateService` 优先使用角色覆盖的模板，fallback 到默认模板。

### 1.7 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Shared/Models/PromptTemplate.cs` |
| 新增 | `src/DesktopPet.Modules/DesktopPet.AI/Services/PromptTemplateService.cs` |
| 新增 | `config/prompt-templates.json` |
| 修改 | `src/DesktopPet.Modules/DesktopPet.AI/Services/MiMoAIService.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules/DesktopPet.AI/Services/DailyReportPromptBuilder.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules/DesktopPet.AI/Services/ProactiveDialogueService.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Modules/DesktopPet.Pet/Services/GlitchDialogueProvider.cs` — 使用模板 |
| 修改 | `src/DesktopPet.Application/App.xaml.cs` — 注册 PromptTemplateService |
| 测试新增 | `tests/DesktopPet.AI.Tests/PromptTemplateServiceTests.cs` |

---

## 二、P1-B：一键部署

### 2.1 功能定义

生成 self-contained 发布包，普通用户无需安装 .NET SDK，双击 exe 即可运行。

### 2.2 发布命令

```bash
dotnet publish src/DesktopPet.Application/DesktopPet.Application.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/
```

### 2.3 发布包结构

```
publish/
  DesktopPet.Application.exe    ← 主程序（self-contained）
  appsettings.json              ← 配置文件
  config/                       ← 模板配置
    prompt-templates.json
    proactive-triggers.json
  Assets/                       ← 桌宠资源
    Characters/
  Models/                       ← Whisper STT 模型
    whisper/
  voice-presets.json            ← 语音预设
  characters.json               ← 角色配置
```

### 2.4 文档清单

| 文件 | 内容 |
|------|------|
| `docs/QUICKSTART.md` | 3 步启动指南、前置条件、FAQ |
| `README.md` | 更新项目截图、功能亮点、安装说明 |

### 2.5 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `publish.bat` — 发布脚本 |
| 新增 | `docs/QUICKSTART.md` |
| 修改 | `README.md` |

---

## 三、P1-C：多角色切换 UI

### 3.1 功能定义

在右键菜单中增加角色切换选项，不同角色使用不同的 prompt 模板。

### 3.2 现有角色系统

当前 `CharacterManager` 已支持多角色（`characters.json`），但只有 Ordis 一个角色。切换角色时：
- 渲染器切换（GIF / WPF Shape）
- 对话内容切换（`_dialogues` 字典）
- 情绪动画切换

### 3.3 新增：Prompt 模板切换

切换角色时，`PromptTemplateService` 加载该角色对应的模板：

```
用户右键 → 切换到 "Lotus"
  → CharacterManager.SwitchCharacter("lotus")
  → PromptTemplateService.SetActiveCharacter("lotus")
  → 后续 AI 调用使用 Lotus 的模板
```

### 3.4 UI 变化

右键菜单现有结构：
```
角色切换 ►  (子菜单)
  Ordis ✓
情绪状态：Happy
置顶窗口
退出
```

新增：
```
角色切换 ►  (子菜单)
  Ordis ✓
  Lotus
  ...
情绪状态：Happy
置顶窗口
查看 Prompt   ← 新增
退出
```

### 3.5 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 修改 | `src/DesktopPet.Modules/DesktopPet.Pet/Services/CharacterManager.cs` — 支持角色切换回调 |
| 修改 | `src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml.cs` — 菜单项 |
| 修改 | `src/DesktopPet.Application/App.xaml.cs` — 角色切换时通知 PromptTemplateService |
| 修改 | `config/characters.json` — 添加模板覆盖配置 |

---

## 四、P1-D：Prompt 调试窗口

### 4.1 功能定义

一个 WPF 窗口，实时显示当前角色使用的 prompt 模板内容，方便调试。

### 4.2 窗口设计

```
┌─────────────────────────────────────────────────┐
│  Prompt 调试器 — Ordis                           │
├─────────────────────────────────────────────────┤
│  模板选择：[chat_persona ▼]                      │
│                                                   │
│  System Prompt:                                   │
│  ┌─────────────────────────────────────────────┐ │
│  │ 你是 Ordis，一个破损的 Series-2 Cephalon... │ │
│  │ ...                                         │ │
│  └─────────────────────────────────────────────┘ │
│                                                   │
│  已解析变量：                                     │
│  • characterName = "Ordis"                        │
│  • characterDescription = "破损的 Series-2..."    │
│                                                   │
│  [刷新] [复制到剪贴板]                            │
└─────────────────────────────────────────────────┘
```

### 4.3 功能清单

- 下拉框选择模板（chat_persona / daily_report / proactive / glitch）
- 显示 System Prompt 和 User Prompt 的完整内容
- 显示变量解析结果
- 刷新按钮（重新加载 JSON）
- 复制到剪贴板

### 4.4 涉及文件

| 操作 | 文件路径 |
|------|----------|
| 新增 | `src/DesktopPet.Modules/DesktopPet.AI/Views/PromptDebugWindow.xaml` |
| 新增 | `src/DesktopPet.Modules/DesktopPet.AI/Views/PromptDebugWindow.xaml.cs` |
| 新增 | `src/DesktopPet.Modules/DesktopPet.AI/ViewModels/PromptDebugViewModel.cs` |
| 修改 | `src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml.cs` — 右键菜单添加入口 |

---

## 五、数据模型

### 5.1 PromptTemplate

```csharp
public class PromptTemplate
{
    public string Id { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }
    public string? UserPrompt { get; set; }
    public List<string> Variables { get; set; } = new();
}
```

### 5.2 PromptTemplateConfig

```csharp
public class PromptTemplateConfig
{
    public Dictionary<string, PromptTemplate> Templates { get; set; } = new();
}
```

### 5.3 CharacterTemplateOverride

```csharp
public class CharacterTemplateOverride
{
    public string CharacterId { get; set; } = string.Empty;
    public Dictionary<string, string> TemplateMappings { get; set; } = new();
    // Key: default template ID, Value: character-specific template ID
}
```

---

## 六、测试策略

### 6.1 单元测试

| 测试类 | 测试内容 | 关键用例 |
|--------|----------|----------|
| `PromptTemplateServiceTests` | 模板加载 | 正常加载、文件不存在 fallback、JSON 格式错误 fallback |
| `PromptTemplateServiceTests` | 变量插值 | 正常替换、缺少变量保留原始 key、空值处理 |
| `PromptTemplateServiceTests` | 多角色切换 | 切换角色加载不同模板、fallback 到默认模板 |
| `PromptTemplateServiceTests` | 模板枚举 | 所有 6 个模板 ID 都存在 |

### 6.2 边界测试

```
- 模板文件为空 → 使用硬编码默认值
- 模板变量为 null → 替换为空字符串
- 模板中 {key} 没有对应变量 → 保留原始文本
- 角色 ID 不存在 → fallback 到默认模板
- 模板 ID 不存在 → 返回 null，调用方处理
```

---

## 七、面试话术

### P1-A（Prompt 模板化）

> "我把所有 AI prompt 从代码里抽出来，统一存成 JSON 配置文件。Ordis 的对话人格、日报风格、Glitch 台词，都是模板。切换角色只需要加一套新模板，不用写新代码。**这跟贵公司说的'形成可复用模板'是一样的思路——模板化之后，prompt 策略的调整不需要重新部署。**"

### P1-B（一键部署）

> "我做了 self-contained 发布和一键部署文档。JD 说'落地、跑通、复制给全公司'——如果别人连环境都搭不起来，怎么复制？**交付不只是代码能跑，还要别人能跑。**"

### P1-C（多角色）

> "我支持多角色切换，不同角色用不同的 prompt 模板。比如 Ordis 是赛博管家风格，Lotus 可以是温柔导师风格。**底层是同一套 AI 引擎，只是 prompt 模板不同——这就是模板化的价值。**"

### P1-D（调试工具）

> "我做了一个 Prompt 调试窗口，可以实时查看当前角色使用的 prompt 模板和变量解析结果。**开发 AI 应用，调试 prompt 是核心环节——这个工具让 prompt 调试从'看代码'变成'看界面'。**"
