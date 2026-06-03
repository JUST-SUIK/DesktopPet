using System.IO;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// P1 边界测试：PromptTemplateService 极端情况
/// </summary>
public class PromptTemplateBoundaryTests : IDisposable
{
    private readonly string _configDir;
    private readonly string _templatePath;

    public PromptTemplateBoundaryTests()
    {
        _configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config");
        _templatePath = Path.Combine(_configDir, "prompt-templates.json");
        Directory.CreateDirectory(_configDir);
    }

    public void Dispose()
    {
        // Cleanup handled by test isolation
    }

    // ──────────────── 文件边界 ────────────────

    [Fact]
    public void EmptyJsonFile_ShouldLoadEmptyConfig()
    {
        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, "{}");
            var service = new PromptTemplateService(configMock.Object);

            service.GetTemplateIds().Should().BeEmpty();
            service.GetTemplate("anything").Should().BeNull();
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    [Fact]
    public void EmptyTemplatesArray_ShouldLoadEmptyConfig()
    {
        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, """{"Templates":{}}""");
            var service = new PromptTemplateService(configMock.Object);

            service.GetTemplateIds().Should().BeEmpty();
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    [Fact]
    public void InvalidJson_ShouldFallbackToEmpty()
    {
        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, "this is not json {{{");
            var service = new PromptTemplateService(configMock.Object);

            service.GetTemplateIds().Should().BeEmpty();
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    [Fact]
    public void MissingFile_ShouldStillWorkIfFoundElsewhere()
    {
        // FindTemplateFile searches up the directory tree,
        // so it may find config/ in the solution root even if output dir doesn't have it.
        // This test verifies the service doesn't crash when searching.
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        // Should not throw - either finds the file or uses empty config
        var act = () => service.GetTemplateIds();
        act.Should().NotThrow();
    }

    // ──────────────── 变量插值边界 ────────────────

    [Fact]
    public void Render_NoVariables_ShouldReturnOriginal()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var result = service.Render("Hello World", new Dictionary<string, string>());

        result.Should().Be("Hello World");
    }

    [Fact]
    public void Render_OnlyBraces_ShouldReturnAsIs()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var result = service.Render("{}", new Dictionary<string, string> { ["key"] = "val" });

        result.Should().Be("{}"); // {} is not {key}
    }

    [Fact]
    public void Render_NestedBraces_ShouldNotCrash()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var result = service.Render("text {outer {inner}} end", new Dictionary<string, string>
        {
            ["outer"] = "A",
            ["inner"] = "B"
        });

        // {outer {inner}} won't match either key exactly
        result.Should().Contain("text");
        result.Should().Contain("end");
    }

    [Fact]
    public void Render_VeryLongTemplate_ShouldWork()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var longTemplate = new string('A', 10000) + "{name}" + new string('B', 10000);
        var result = service.Render(longTemplate, new Dictionary<string, string> { ["name"] = "X" });

        result.Should().StartWith(new string('A', 10000));
        result.Should().EndWith(new string('B', 10000));
        result.Should().Contain("X");
        result.Length.Should().Be(20001);
    }

    [Fact]
    public void Render_SpecialCharacters_ShouldPreserve()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var template = "你好 {name}！🎉 これは日本語です。";
        var result = service.Render(template, new Dictionary<string, string> { ["name"] = "Operator" });

        result.Should().Be("你好 Operator！🎉 これは日本語です。");
    }

    [Fact]
    public void Render_SameVarMultipleTimes_ShouldReplaceAll()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var template = "{a} and {a} and {a}";
        var result = service.Render(template, new Dictionary<string, string> { ["a"] = "X" });

        result.Should().Be("X and X and X");
    }

    [Fact]
    public void Render_DifferentVars_ShouldReplaceIndependently()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        var template = "{x}{y}{x}";
        var result = service.Render(template, new Dictionary<string, string>
        {
            ["x"] = "A",
            ["y"] = "B"
        });

        result.Should().Be("ABA");
    }

    // ──────────────── 模板检索边界 ────────────────

    [Fact]
    public void GetTemplate_EmptyStringId_ShouldReturnNull()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        service.GetTemplate("").Should().BeNull();
    }

    [Fact]
    public void GetTemplate_NullId_ShouldReturnNull()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        service.GetTemplate(null!).Should().BeNull();
    }

    [Fact]
    public void GetTemplate_CaseSensitive_ShouldNotMatch()
    {
        var json = """{"Templates":{"Chat_Persona":{"Id":"Chat_Persona","SystemPrompt":"test","Variables":[]}}}""";
        var configMock = new Mock<IConfiguration>();
        var backup = File.Exists(_templatePath) ? File.ReadAllText(_templatePath) : null;
        try
        {
            File.WriteAllText(_templatePath, json);
            var service = new PromptTemplateService(configMock.Object);

            service.GetTemplate("Chat_Persona").Should().NotBeNull();
            service.GetTemplate("chat_persona").Should().BeNull(); // Case sensitive
        }
        finally
        {
            if (backup != null) File.WriteAllText(_templatePath, backup);
            else if (File.Exists(_templatePath)) File.Delete(_templatePath);
        }
    }

    // ──────────────── Reload 边界 ────────────────

    [Fact]
    public void Reload_CalledMultipleTimes_ShouldNotThrow()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        service.Reload();
        service.Reload();
        service.Reload();
    }

    // ──────────────── SetActiveCharacter 边界 ────────────────

    [Fact]
    public void SetActiveCharacter_EmptyString_ShouldNotThrow()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        service.SetActiveCharacter("");
    }

    [Fact]
    public void SetActiveCharacter_Null_ShouldNotThrow()
    {
        var configMock = new Mock<IConfiguration>();
        var service = new PromptTemplateService(configMock.Object);

        service.SetActiveCharacter(null!);
    }
}
