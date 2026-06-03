using DesktopPet.Shared.Models;

namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// Prompt 模板服务接口 — 支持跨模块注入（Pet 模块无法直接引用 AI 模块的 PromptTemplateService）。
/// </summary>
public interface IPromptTemplateService
{
    /// <summary>
    /// 根据模板 ID 获取模板。
    /// </summary>
    PromptTemplate? GetTemplate(string templateId);

    /// <summary>
    /// 将模板字符串中的 {key} 替换为 variables 中对应的值。
    /// </summary>
    string Render(string template, Dictionary<string, string> variables);

    /// <summary>
    /// 设置当前活跃角色 ID（用于后续模板选择）。
    /// </summary>
    void SetActiveCharacter(string characterId);

    /// <summary>
    /// 返回所有已注册模板的 ID 列表。
    /// </summary>
    IReadOnlyCollection<string> GetTemplateIds();

    /// <summary>
    /// 热重载模板文件。
    /// </summary>
    void Reload();
}
