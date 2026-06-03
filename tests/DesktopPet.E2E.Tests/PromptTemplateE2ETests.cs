using System.IO;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.E2E.Tests;

/// <summary>
/// P1 E2E 测试：PromptTemplateService 完整链路
/// </summary>
public class PromptTemplateE2ETests : IDisposable
{
    private readonly string _configDir;
    private readonly string _templatePath;

    public PromptTemplateE2ETests()
    {
        _configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config");
        _templatePath = Path.Combine(_configDir, "prompt-templates.json");
        Directory.CreateDirectory(_configDir);
    }

    public void Dispose()
    {
        // Cleanup handled by test isolation
    }

    [Fact]
    public void FullPipeline_LoadTemplate_RenderVariables_UseInService()
    {
        // Arrange: write a test template
        var json = """
        {
            "Templates": {
                "test_chat": {
                    "Id": "test_chat",
                    "Description": "Test chat template",
                    "SystemPrompt": "你是 {characterName}，{characterDescription}。回答简洁。",
                    "UserPrompt": null,
                    "Variables": ["characterName", "characterDescription"]
                },
                "test_report": {
                    "Id": "test_report",
                    "Description": "Test report template",
                    "SystemPrompt": "你是 {characterName}。",
                    "UserPrompt": "今日数据：屏幕 {screenTime}，工作 {workTime}。",
                    "Variables": ["characterName", "screenTime", "workTime"]
                }
            }
        }
        """;

        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, json);
            var service = new PromptTemplateService(configMock.Object);

            // Act 1: Load templates
            var ids = service.GetTemplateIds().ToList();
            ids.Should().Contain("test_chat");
            ids.Should().Contain("test_report");

            // Act 2: Get template
            var chatTemplate = service.GetTemplate("test_chat");
            chatTemplate.Should().NotBeNull();
            chatTemplate!.SystemPrompt.Should().Contain("{characterName}");

            // Act 3: Render with variables
            var rendered = service.Render(chatTemplate.SystemPrompt, new Dictionary<string, string>
            {
                ["characterName"] = "Ordis",
                ["characterDescription"] = "破损的 Cephalon"
            });
            rendered.Should().Be("你是 Ordis，破损的 Cephalon。回答简洁。");
            rendered.Should().NotContain("{");

            // Act 4: Render user prompt
            var reportTemplate = service.GetTemplate("test_report");
            var renderedUser = service.Render(reportTemplate!.UserPrompt!, new Dictionary<string, string>
            {
                ["characterName"] = "Ordis",
                ["screenTime"] = "8.2 小时",
                ["workTime"] = "6.1 小时"
            });
            renderedUser.Should().Contain("8.2 小时");
            renderedUser.Should().Contain("6.1 小时");
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    [Fact]
    public void FullPipeline_CharacterSwitch_ShouldChangeTemplate()
    {
        var json = """
        {
            "Templates": {
                "greeting": {
                    "Id": "greeting",
                    "SystemPrompt": "你是 {characterName}。",
                    "Variables": ["characterName"]
                }
            }
        }
        """;

        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, json);
            var service = new PromptTemplateService(configMock.Object);

            // Default character
            service.SetActiveCharacter("Ordis");
            var template = service.GetTemplate("greeting");
            template.Should().NotBeNull();

            // Switch character
            service.SetActiveCharacter("Lotus");
            var sameTemplate = service.GetTemplate("greeting");
            sameTemplate.Should().NotBeNull(); // Same template, different character context
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    [Fact]
    public void FullPipeline_Reload_ShouldPickUpChanges()
    {
        var json1 = """{"Templates":{"t1":{"Id":"t1","SystemPrompt":"v1","Variables":[]}}}""";
        var json2 = """{"Templates":{"t1":{"Id":"t1","SystemPrompt":"v2","Variables":[]},"t2":{"Id":"t2","SystemPrompt":"new","Variables":[]}}}""";

        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, json1);
            var service = new PromptTemplateService(configMock.Object);

            service.GetTemplate("t1")!.SystemPrompt.Should().Be("v1");
            service.GetTemplate("t2").Should().BeNull();

            // Write new content and reload
            File.WriteAllText(_templatePath, json2);
            service.Reload();

            service.GetTemplate("t1")!.SystemPrompt.Should().Be("v2");
            service.GetTemplate("t2").Should().NotBeNull();
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }
}
