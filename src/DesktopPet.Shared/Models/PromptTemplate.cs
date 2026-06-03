namespace DesktopPet.Shared.Models;

/// <summary>
/// Prompt 模板，包含 System 和/或 User prompt 模式。
/// 变量以 {variableName} 形式嵌入，运行时替换为实际值。
/// </summary>
public sealed class PromptTemplate
{
    public string Id { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }
    public string? UserPrompt { get; set; }
    public List<string> Variables { get; set; } = [];
}

/// <summary>
/// Prompt 模板配置根对象，包含所有模板的字典映射。
/// </summary>
public sealed class PromptTemplateConfig
{
    public Dictionary<string, PromptTemplate> Templates { get; set; } = [];
}
