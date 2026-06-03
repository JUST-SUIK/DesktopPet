using System.IO;
using System.Text.Json;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Services;

/// <summary>
/// Prompt 模板服务 — 从 config/prompt-templates.json 加载模板，
/// 支持变量替换、热重载和角色切换。
/// </summary>
public sealed class PromptTemplateService : IPromptTemplateService
{
    private readonly string _templatePath;
    private PromptTemplateConfig _templateConfig = new();
    private string _activeCharacterId = "Ordis";

    public PromptTemplateService(IConfiguration config)
    {
        _templatePath = FindTemplateFile();
        LoadTemplates();
    }

    /// <summary>
    /// 查找模板文件，按优先级搜索多个位置。
    /// </summary>
    private static string FindTemplateFile()
    {
        // 1. 输出目录 config/（部署时）
        var outputDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", "prompt-templates.json");
        Console.WriteLine($"[PromptTemplateService] Checking: {outputDir} exists={File.Exists(outputDir)}");
        if (File.Exists(outputDir)) return outputDir;

        // 2. 解决方案根目录 config/（开发时，向上查找最多 8 层）
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            baseDir = Path.GetDirectoryName(baseDir)!;
            if (baseDir == null) break;
            var candidate = Path.Combine(baseDir, "config", "prompt-templates.json");
            Console.WriteLine($"[PromptTemplateService] Checking: {candidate} exists={File.Exists(candidate)}");
            if (File.Exists(candidate)) return candidate;
        }

        // 3. 回退到输出目录（即使不存在，后续 LoadTemplates 会处理）
        return outputDir;
    }

    /// <summary>
    /// 根据模板 ID 获取模板。
    /// </summary>
    public PromptTemplate? GetTemplate(string templateId)
    {
        if (string.IsNullOrEmpty(templateId)) return null;
        return _templateConfig.Templates.TryGetValue(templateId, out var template) ? template : null;
    }

    /// <summary>
    /// 将模板字符串中的 {key} 替换为 variables 中对应的值。
    /// </summary>
    public string Render(string template, Dictionary<string, string> variables)
    {
        if (string.IsNullOrEmpty(template)) return string.Empty;

        var result = template;
        foreach (var (key, value) in variables)
        {
            result = result.Replace($"{{{key}}}", value);
        }
        return result;
    }

    /// <summary>
    /// 设置当前活跃角色 ID（用于后续模板选择）。
    /// </summary>
    public void SetActiveCharacter(string characterId)
    {
        _activeCharacterId = characterId;
    }

    /// <summary>
    /// 返回所有已注册模板的 ID 列表。
    /// </summary>
    public IReadOnlyCollection<string> GetTemplateIds()
    {
        return _templateConfig.Templates.Keys.ToList().AsReadOnly();
    }

    /// <summary>
    /// 热重载模板文件。
    /// </summary>
    public void Reload()
    {
        LoadTemplates();
    }

    /// <summary>
    /// 从 JSON 文件加载模板配置，失败时使用空配置并记录警告。
    /// </summary>
    private void LoadTemplates()
    {
        try
        {
            if (!File.Exists(_templatePath))
            {
                Console.WriteLine($"[PromptTemplateService] WARNING: Template file not found: {_templatePath}");
                _templateConfig = new PromptTemplateConfig();
                return;
            }

            var json = File.ReadAllText(_templatePath);
            _templateConfig = JsonSerializer.Deserialize<PromptTemplateConfig>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new PromptTemplateConfig();

            Console.WriteLine($"[PromptTemplateService] Loaded {_templateConfig.Templates.Count} templates from {_templatePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PromptTemplateService] WARNING: Failed to load templates: {ex.Message}");
            _templateConfig = new PromptTemplateConfig();
        }
    }
}
