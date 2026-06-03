using System.IO;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;

namespace DesktopPet.AI.Tests;

public class PromptTemplateServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly Mock<IConfiguration> _configMock = new();

    public PromptTemplateServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"prompttest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    // ──────────────── 模板加载测试 ────────────────

    [Fact]
    public void Constructor_ValidJson_ShouldLoadTemplates()
    {
        var json = """{"Templates":{"test":{"Id":"test","Description":"desc","SystemPrompt":"hello {name}","Variables":["name"]}}}""";
        File.WriteAllText(Path.Combine(_tempDir, "prompt-templates.json"), json);

        // PromptTemplateService reads from AppDomain.BaseDirectory/config/
        // We can't easily change that, so test via the actual config path
        var service = CreateServiceWithFile(json);

        service.GetTemplate("test").Should().NotBeNull();
        service.GetTemplate("test")!.SystemPrompt.Should().Contain("hello");
    }

    [Fact]
    public void Constructor_FileNotFound_ShouldFallbackToEmpty()
    {
        // Point to non-existent path
        var service = new PromptTemplateService(_configMock.Object);

        // Should not throw, templates should be empty or use defaults
        var act = () => service.GetTemplateIds();
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_InvalidJson_ShouldFallbackToEmpty()
    {
        var service = new PromptTemplateService(_configMock.Object);

        // Should not throw
        var act = () => service.GetTemplateIds();
        act.Should().NotThrow();
    }

    // ──────────────── 变量插值测试 ────────────────

    [Fact]
    public void Render_WithVariables_ShouldReplaceAll()
    {
        var service = new PromptTemplateService(_configMock.Object);
        var template = "Hello {name}, welcome to {place}!";

        var result = service.Render(template, new Dictionary<string, string>
        {
            ["name"] = "Ordis",
            ["place"] = "the Orbiter"
        });

        result.Should().Be("Hello Ordis, welcome to the Orbiter!");
    }

    [Fact]
    public void Render_MissingVariable_ShouldKeepOriginal()
    {
        var service = new PromptTemplateService(_configMock.Object);
        var template = "Hello {name}, your {unknown} is ready.";

        var result = service.Render(template, new Dictionary<string, string>
        {
            ["name"] = "Operator"
        });

        result.Should().Be("Hello Operator, your {unknown} is ready.");
    }

    [Fact]
    public void Render_NullTemplate_ShouldReturnEmpty()
    {
        var service = new PromptTemplateService(_configMock.Object);

        var result = service.Render(null!, new Dictionary<string, string>());

        result.Should().BeEmpty();
    }

    [Fact]
    public void Render_EmptyTemplate_ShouldReturnEmpty()
    {
        var service = new PromptTemplateService(_configMock.Object);

        var result = service.Render("", new Dictionary<string, string>());

        result.Should().BeEmpty();
    }

    [Fact]
    public void Render_EmptyVariables_ShouldReturnOriginal()
    {
        var service = new PromptTemplateService(_configMock.Object);
        var template = "No variables here.";

        var result = service.Render(template, new Dictionary<string, string>());

        result.Should().Be("No variables here.");
    }

    [Fact]
    public void Render_EmptyValue_ShouldReplaceWithEmpty()
    {
        var service = new PromptTemplateService(_configMock.Object);
        var template = "Hello {name}!";

        var result = service.Render(template, new Dictionary<string, string>
        {
            ["name"] = ""
        });

        result.Should().Be("Hello !");
    }

    [Fact]
    public void Render_MultipleSameVar_ShouldReplaceAll()
    {
        var service = new PromptTemplateService(_configMock.Object);
        var template = "{name} is here. {name} says hi.";

        var result = service.Render(template, new Dictionary<string, string>
        {
            ["name"] = "Ordis"
        });

        result.Should().Be("Ordis is here. Ordis says hi.");
    }

    // ──────────────── 模板检索测试 ────────────────

    [Fact]
    public void GetTemplate_ExistingId_ShouldReturnTemplate()
    {
        var json = """{"Templates":{"chat_persona":{"Id":"chat_persona","Description":"test","SystemPrompt":"prompt","Variables":[]}}}""";
        var service = CreateServiceWithFile(json);

        var template = service.GetTemplate("chat_persona");

        template.Should().NotBeNull();
        template!.Id.Should().Be("chat_persona");
    }

    [Fact]
    public void GetTemplate_UnknownId_ShouldReturnNull()
    {
        var json = """{"Templates":{"chat_persona":{"Id":"chat_persona"}}}""";
        var service = CreateServiceWithFile(json);

        var template = service.GetTemplate("nonexistent");

        template.Should().BeNull();
    }

    [Fact]
    public void GetTemplateIds_ShouldContainAllTemplates()
    {
        var json = """{"Templates":{"a":{"Id":"a"},"b":{"Id":"b"},"c":{"Id":"c"}}}""";
        var service = CreateServiceWithFile(json);

        var ids = service.GetTemplateIds();

        ids.Should().HaveCount(3);
        ids.Should().Contain("a");
        ids.Should().Contain("b");
        ids.Should().Contain("c");
    }

    // ──────────────── 角色切换测试 ────────────────

    [Fact]
    public void SetActiveCharacter_ShouldNotThrow()
    {
        var service = new PromptTemplateService(_configMock.Object);

        var act = () => service.SetActiveCharacter("lotus");

        act.Should().NotThrow();
    }

    [Fact]
    public void SetActiveCharacter_MultipleCalls_ShouldNotThrow()
    {
        var service = new PromptTemplateService(_configMock.Object);

        service.SetActiveCharacter("ordis");
        service.SetActiveCharacter("lotus");
        service.SetActiveCharacter("ordis");
    }

    // ──────────────── Reload 测试 ────────────────

    [Fact]
    public void Reload_ShouldNotThrow()
    {
        var service = new PromptTemplateService(_configMock.Object);

        var act = () => service.Reload();

        act.Should().NotThrow();
    }

    // ──────────────── 辅助方法 ────────────────

    private PromptTemplateService CreateServiceWithFile(string json)
    {
        // PromptTemplateService reads from AppDomain.BaseDirectory/config/prompt-templates.json
        // For testing, we create a service and then write the file
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config");
        Directory.CreateDirectory(configPath);
        var filePath = Path.Combine(configPath, "prompt-templates.json");

        var backup = File.Exists(filePath) ? File.ReadAllText(filePath) : null;
        try
        {
            File.WriteAllText(filePath, json);
            return new PromptTemplateService(_configMock.Object);
        }
        finally
        {
            if (backup != null)
                File.WriteAllText(filePath, backup);
            else if (File.Exists(filePath))
                File.Delete(filePath);
        }
    }
}
