using System.Windows;
using DesktopPet.Modules.DesktopPet.AI.Services;

namespace DesktopPet.Modules.DesktopPet.AI.Views;

public partial class PromptDebugWindow : Window
{
    private readonly PromptTemplateService _templateService;

    /// <summary>
    /// 用于模板渲染的示例变量集，覆盖所有已注册模板使用的变量。
    /// </summary>
    private static readonly Dictionary<string, string> SampleVariables = new()
    {
        ["characterName"] = "Ordis",
        ["characterDescription"] = "破损的Cephalon",
        ["glitchChance"] = "10%",
        ["triggerType"] = "WorkTooLong",
        ["recentApps"] = "VSCode(2h)",
        ["todayScreenTime"] = "4.5h",
        ["currentTime"] = "14:30",
        ["consecutiveDays"] = "3",
        ["instruction"] = "提醒休息",
        ["screenTime"] = "8.2h",
        ["workTime"] = "6.1h",
        ["entertainmentTime"] = "1.5h",
        ["topApps"] = "VSCode 4.2h",
        ["triggerContext"] = "连续工作"
    };

    public PromptDebugWindow(PromptTemplateService templateService)
    {
        InitializeComponent();
        _templateService = templateService;
        LoadTemplateList();
    }

    /// <summary>
    /// 加载模板 ID 列表到 ComboBox 并默认选中第一项。
    /// </summary>
    private void LoadTemplateList()
    {
        TemplateComboBox.Items.Clear();

        var ids = _templateService.GetTemplateIds();
        foreach (var id in ids)
        {
            TemplateComboBox.Items.Add(id);
        }

        if (TemplateComboBox.Items.Count > 0)
        {
            TemplateComboBox.SelectedIndex = 0;
        }
    }

    /// <summary>
    /// 当模板选择变化时，渲染对应的模板内容。
    /// </summary>
    private void TemplateComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        RenderSelectedTemplate();
    }

    /// <summary>
    /// 渲染当前选中的模板，使用示例变量进行替换。
    /// </summary>
    private void RenderSelectedTemplate()
    {
        var templateId = TemplateComboBox.SelectedItem as string;
        if (string.IsNullOrEmpty(templateId))
        {
            SystemPromptBox.Text = string.Empty;
            UserPromptBox.Text = string.Empty;
            DescriptionText.Text = string.Empty;
            VariablesText.Text = string.Empty;
            return;
        }

        var template = _templateService.GetTemplate(templateId);
        if (template is null)
        {
            SystemPromptBox.Text = "(模板未找到)";
            UserPromptBox.Text = string.Empty;
            DescriptionText.Text = string.Empty;
            VariablesText.Text = string.Empty;
            return;
        }

        DescriptionText.Text = template.Description;

        SystemPromptBox.Text = string.IsNullOrEmpty(template.SystemPrompt)
            ? "(无)"
            : _templateService.Render(template.SystemPrompt, SampleVariables);

        UserPromptBox.Text = string.IsNullOrEmpty(template.UserPrompt)
            ? "(无)"
            : _templateService.Render(template.UserPrompt, SampleVariables);

        VariablesText.Text = $"变量 ({template.Variables.Count}): {string.Join(", ", template.Variables)}";
    }

    /// <summary>
    /// 热重载模板文件并刷新显示。
    /// </summary>
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        _templateService.Reload();
        LoadTemplateList();
    }

    /// <summary>
    /// 将 System Prompt 和 User Prompt 合并后复制到剪贴板。
    /// </summary>
    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        var system = SystemPromptBox.Text;
        var user = UserPromptBox.Text;

        var combined = $"--- System Prompt ---\n{system}\n\n--- User Prompt ---\n{user}";

        Clipboard.SetText(combined);
    }
}
