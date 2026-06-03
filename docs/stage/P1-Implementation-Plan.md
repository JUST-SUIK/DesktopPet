# P1 阶段实施文档

> **前置条件**：P1-Technical-Details.md 已批准，P0 阶段全部完成
>
> **编写日期**：2026-06-03

---

## 实施总览

| 步骤 | 内容 | 预估耗时 | 依赖 |
|------|------|----------|------|
| Step 1 | 数据模型 + JSON 模板文件 | 0.5 天 | 无 |
| Step 2 | PromptTemplateService（核心） | 1 天 | Step 1 |
| Step 3 | 重构现有 Service 使用模板 | 1 天 | Step 2 |
| Step 4 | 多角色切换 UI (P1-C) | 0.5 天 | Step 2 |
| Step 5 | Prompt 调试窗口 (P1-D) | 0.5 天 | Step 2 |
| Step 6 | 一键部署 (P1-B) | 0.5 天 | Step 3 |
| Step 7 | 单元测试 + 边界测试 | 0.5 天 | Step 2, 3 |
| Step 8 | 集成测试 + 手动验证 | 0.5 天 | Step 4, 5, 6 |

**总计**：约 5 天

---

## Step 1：数据模型 + JSON 模板文件

### 1.1 新增数据模型

**文件**：`src/DesktopPet.Shared/Models/PromptTemplate.cs`

```csharp
namespace DesktopPet.Shared.Models;

/// <summary>
/// 单个 Prompt 模板
/// </summary>
public class PromptTemplate
{
    /// <summary>模板 ID（如 "chat_persona"）</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>模板描述（仅文档用途）</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>System Prompt 模板（支持 {变量名} 插值）</summary>
    public string? SystemPrompt { get; set; }

    /// <summary>User Prompt 模板（支持 {变量名} 插值）</summary>
    public string? UserPrompt { get; set; }

    /// <summary>模板中使用的变量名列表（仅文档用途）</summary>
    public List<string> Variables { get; set; } = new();
}

/// <summary>
/// Prompt 模板配置文件结构
/// </summary>
public class PromptTemplateConfig
{
    public Dictionary<string, PromptTemplate> Templates { get; set; } = new();
}
```

### 1.2 新增 JSON 模板文件

**文件**：`config/prompt-templates.json`

从以下 4 个位置提取现有硬编码 prompt：

| 来源文件 | 提取方法 | 模板 ID |
|----------|----------|---------|
| `MiMoAIService.cs:138` | `GetSystemPrompt()` | `chat_persona` |
| `DailyReportPromptBuilder.cs:17` | `BuildSystemPrompt()` | `daily_report_system` |
| `DailyReportPromptBuilder.cs:46` | `BuildUserPrompt()` | `daily_report_user` |
| `ProactiveDialogueService.cs:288` | `BuildSystemPrompt()` | `proactive_system` |
| `ProactiveDialogueService.cs:321` | `BuildUserPrompt()` | `proactive_user` |
| `GlitchDialogueProvider.cs:137` | `BuildSystemPrompt()` | `glitch_dialogue` |

将硬编码文本中的动态部分替换为 `{变量名}` 占位符。

### 1.3 验证标准

- [ ] `dotnet build` 通过
- [ ] JSON 文件格式正确，可被 `JsonSerializer.Deserialize` 解析
- [ ] 所有 6 个模板 ID 都存在于 JSON 中

---

## Step 2：PromptTemplateService（核心）

### 2.1 新增文件

**文件**：`src/DesktopPet.Modules/DesktopPet.AI/Services/PromptTemplateService.cs`

```csharp
namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// Prompt 模板管理服务 — 加载 JSON 模板、变量插值、多角色支持
/// </summary>
public class PromptTemplateService
{
    private readonly IConfiguration _config;
    private PromptTemplateConfig _templateConfig = new();
    private string _activeCharacterId = "ordis";
    private readonly Dictionary<string, Dictionary<string, PromptTemplate>> _characterOverrides = new();

    public PromptTemplateService(IConfiguration config)
    {
        _config = config;
        LoadTemplates();
    }

    /// <summary>
    /// 获取模板（优先使用当前角色的覆盖模板）
    /// </summary>
    public PromptTemplate? GetTemplate(string templateId)
    {
        // 1. 尝试角色覆盖
        if (_characterOverrides.TryGetValue(_activeCharacterId, out var overrides)
            && overrides.TryGetValue(templateId, out var overrideTemplate))
        {
            return overrideTemplate;
        }

        // 2. 使用默认模板
        return _templateConfig.Templates.GetValueOrDefault(templateId);
    }

    /// <summary>
    /// 渲染模板（变量插值）
    /// </summary>
    public string Render(string? template, Dictionary<string, string> variables)
    {
        if (string.IsNullOrEmpty(template)) return string.Empty;

        var result = template;
        foreach (var (key, value) in variables)
        {
            result = result.Replace($"{{{key}}}", value ?? string.Empty);
        }
        return result;
    }

    /// <summary>
    /// 切换活跃角色
    /// </summary>
    public void SetActiveCharacter(string characterId)
    {
        _activeCharacterId = characterId;
    }

    /// <summary>
    /// 获取所有模板 ID
    /// </summary>
    public IEnumerable<string> GetTemplateIds()
    {
        return _templateConfig.Templates.Keys;
    }

    /// <summary>
    /// 重新加载模板（调试用）
    /// </summary>
    public void Reload()
    {
        LoadTemplates();
    }

    private void LoadTemplates()
    {
        try
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", "prompt-templates.json");
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                _templateConfig = JsonSerializer.Deserialize<PromptTemplateConfig>(json) ?? new();
                Console.WriteLine($"[PromptTemplate] Loaded {_templateConfig.Templates.Count} templates");
            }
            else
            {
                Console.WriteLine($"[PromptTemplate] File not found: {path}, using defaults");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PromptTemplate] Failed to load: {ex.Message}, using defaults");
        }
    }
}
```

### 2.2 验证标准

- [ ] `dotnet build` 通过
- [ ] 单元测试覆盖：加载、插值、fallback、角色切换

---

## Step 3：重构现有 Service 使用模板

### 3.1 修改文件清单

| 文件 | 改动 |
|------|------|
| `MiMoAIService.cs` | `GetSystemPrompt()` → 从模板加载，保留硬编码 fallback |
| `DailyReportPromptBuilder.cs` | `BuildSystemPrompt()` + `BuildUserPrompt()` → 从模板加载 |
| `ProactiveDialogueService.cs` | `BuildSystemPrompt()` + `BuildUserPrompt()` → 从模板加载 |
| `GlitchDialogueProvider.cs` | `BuildSystemPrompt()` → 从模板加载 |

### 3.2 改造模式（统一）

每个改造点遵循相同模式：

```csharp
// 改造前：
private string GetSystemPrompt()
{
    return @"你是 Ordis，一个破损的 Series-2 Cephalon...";
}

// 改造后：
private string GetSystemPrompt()
{
    var template = _promptTemplateService.GetTemplate("chat_persona");
    if (template?.SystemPrompt == null)
    {
        // Fallback: 硬编码默认值
        return @"你是 Ordis，一个破损的 Series-2 Cephalon...";
    }

    return _promptTemplateService.Render(template.SystemPrompt, new Dictionary<string, string>
    {
        ["characterName"] = "Ordis",
        ["characterDescription"] = "一个破损的 Series-2 Cephalon AI 助手"
    });
}
```

### 3.3 DI 注册

在 `App.xaml.cs` 中注册 `PromptTemplateService`：

```csharp
services.AddSingleton<PromptTemplateService>();
```

### 3.4 验证标准

- [ ] `dotnet build` 通过
- [ ] 所有现有测试仍然通过（行为不变）
- [ ] 手动验证：AI 对话、日报、主动对话、Glitch 台词功能正常

---

## Step 4：多角色切换 UI (P1-C)

### 4.1 修改文件

**文件**：`src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml.cs`

在右键菜单的"角色切换"子菜单中，切换角色时通知 `PromptTemplateService`：

```csharp
menuItem.Click += (s, e) =>
{
    _viewModel.SwitchCharacter(character.Id);
    UpdateCharacterMenu();
    // 新增：通知模板服务切换角色
    _promptTemplateService?.SetActiveCharacter(character.Id);
};
```

### 4.2 注入 PromptTemplateService

`PetWindow` 需要接收 `PromptTemplateService` 引用。通过 `PetModule` 传递。

### 4.3 验证标准

- [ ] 右键菜单角色切换正常工作
- [ ] 切换角色后 AI 对话使用新角色的模板
- [ ] 切换回原角色恢复原模板

---

## Step 5：Prompt 调试窗口 (P1-D)

### 5.1 新增文件

**文件**：`src/DesktopPet.Modules/DesktopPet.AI/Views/PromptDebugWindow.xaml`

WPF 窗口，包含：
- 模板选择下拉框
- System Prompt 文本框（只读）
- User Prompt 文本框（只读）
- 变量列表
- 刷新/复制按钮

**文件**：`src/DesktopPet.Modules/DesktopPet.AI/ViewModels/PromptDebugViewModel.cs`

ViewModel 绑定：
- `SelectedTemplateId` — 下拉框选中的模板 ID
- `SystemPromptText` — 渲染后的 System Prompt
- `UserPromptText` — 渲染后的 User Prompt
- `Variables` — 变量列表
- `RefreshCommand` — 刷新命令
- `CopyCommand` — 复制命令

### 5.2 入口

在 `PetWindow` 右键菜单中添加"查看 Prompt"菜单项：

```csharp
private void ViewPrompt_Click(object sender, RoutedEventArgs e)
{
    var debugWindow = new PromptDebugWindow(_promptTemplateService);
    debugWindow.Show();
}
```

### 5.3 验证标准

- [ ] 窗口正常打开
- [ ] 下拉框显示所有模板 ID
- [ ] 选择模板后显示渲染后的 prompt
- [ ] 刷新按钮重新加载 JSON
- [ ] 复制按钮将 prompt 复制到剪贴板

---

## Step 6：一键部署 (P1-B)

### 6.1 发布脚本

**文件**：`publish.bat`

```batch
@echo off
echo === DesktopPet 发布脚本 ===
echo.

echo [1/3] 检查 .NET SDK...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo 错误: 未安装 .NET 8 SDK
    echo 下载地址: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo [2/3] 发布 self-contained 版本...
dotnet publish src/DesktopPet.Application/DesktopPet.Application.csproj ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -o publish/

echo [3/3] 复制配置文件...
xcopy /E /Y config publish\config\
xcopy /E /Y Assets publish\Assets\ 2>nul

echo.
echo === 发布完成 ===
echo 输出目录: publish\
echo 运行方式: 双击 DesktopPet.Application.exe
pause
```

### 6.2 QUICKSTART.md

**文件**：`docs/QUICKSTART.md`

内容：
- 前置条件（Windows 10+）
- 3 步指南：下载 → 解压 → 双击 exe
- 首次启动说明（API Key 配置）
- 常见问题 FAQ

### 6.3 README.md 更新

补充：
- 项目截图（桌宠主动对话、日报、调试窗口）
- 功能亮点列表
- 安装说明（链接到 QUICKSTART.md）

### 6.4 验证标准

- [ ] `publish.bat` 执行成功
- [ ] `publish/` 目录下 exe 可直接运行
- [ ] QUICKSTART.md 内容准确
- [ ] README.md 更新完成

---

## Step 7：单元测试 + 边界测试

### 7.1 新增测试文件

**文件**：`tests/DesktopPet.AI.Tests/PromptTemplateServiceTests.cs`

```csharp
public class PromptTemplateServiceTests
{
    // 模板加载测试
    [Fact] LoadTemplates_ValidFile_ShouldLoadAllTemplates
    [Fact] LoadTemplates_FileNotFound_ShouldFallbackToEmpty
    [Fact] LoadTemplates_InvalidJson_ShouldFallbackToEmpty

    // 变量插值测试
    [Fact] Render_WithVariables_ShouldReplaceAll
    [Fact] Render_MissingVariable_ShouldKeepOriginal
    [Fact] Render_NullTemplate_ShouldReturnEmpty
    [Fact] Render_EmptyVariables_ShouldReturnOriginal

    // 多角色测试
    [Fact] GetTemplate_DefaultCharacter_ShouldReturnDefaultTemplate
    [Fact] SetActiveCharacter_SwitchCharacter_ShouldUseOverride
    [Fact] GetTemplate_UnknownCharacter_ShouldFallbackToDefault

    // 模板完整性测试
    [Fact] GetTemplateIds_ShouldContainAll6Templates
}
```

### 7.2 验证标准

- [ ] 所有新增测试通过
- [ ] 测试覆盖率 ≥ 80%
- [ ] `dotnet test` 全量通过（含原有 223 个测试）

---

## Step 8：集成测试 + 手动验证

### 8.1 手动验证清单

| # | 验证项 | 操作 | 预期结果 | 通过 |
|---|--------|------|----------|------|
| 1 | 模板加载 | 启动软件 | 控制台显示 "Loaded 6 templates" | ⬜ |
| 2 | AI 对话 | 双击桌宠聊天 | 回复为 Ordis 风格 | ⬜ |
| 3 | 日报生成 | 右键 → 今日报告 | 输出为 Ordis 口吻 | ⬜ |
| 4 | 主动对话 | 等待 30s 轮询 | 控制台显示触发日志 | ⬜ |
| 5 | Glitch 台词 | 快速点击桌宠 | Glitch 格式台词正常 | ⬜ |
| 6 | 模板修改 | 改 JSON 中一句台词 → 重启 | AI 使用新台词 | ⬜ |
| 7 | Fallback | 删除 JSON 文件 → 重启 | 使用硬编码默认值 | ⬜ |
| 8 | 角色切换 | 右键切换角色 | 切换后 AI 风格变化 | ⬜ |
| 9 | 调试窗口 | 右键 → 查看 Prompt | 显示当前模板内容 | ⬜ |
| 10 | 一键部署 | 运行 publish.bat → 双击 exe | 正常启动 | ⬜ |
| 11 | UI 不卡顿 | 所有操作中 | 鼠标正常移动 | ⬜ |

### 8.2 验证标准

- [ ] 所有手动验证项通过
- [ ] `dotnet test` 全量通过
- [ ] 发布包在干净环境可运行

---

## 实施检查清单

- [ ] Step 1: 数据模型 + JSON 模板文件完成
- [ ] Step 2: PromptTemplateService 完成
- [ ] Step 3: 重构现有 Service 使用模板完成
- [ ] Step 4: 多角色切换 UI 完成
- [ ] Step 5: Prompt 调试窗口完成
- [ ] Step 6: 一键部署完成
- [ ] Step 7: 单元测试全部通过
- [ ] Step 8: 集成测试 + 手动验证通过
- [ ] `dotnet test` 全量通过
- [ ] 代码审查通过
