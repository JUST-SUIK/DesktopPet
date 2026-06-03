using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// P2 边界测试：DailyRoutineEngine 极端情况
/// </summary>
public class DailyRoutineBoundaryTests
{
    // ──────────────── RoutineEntry 边界 ────────────────

    [Fact]
    public void RoutineEntry_DefaultValues_ShouldBeValid()
    {
        var entry = new RoutineEntry();

        entry.Id.Should().BeEmpty();
        entry.Time.Should().BeEmpty();
        entry.Action.Should().BeEmpty();
        entry.Enabled.Should().BeTrue();
        entry.Instruction.Should().BeNull();
    }

    [Fact]
    public void RoutineEntry_NullInstruction_ShouldBeValid()
    {
        var entry = new RoutineEntry
        {
            Id = "test",
            Time = "12:00",
            Action = "reminder",
            Instruction = null
        };

        entry.Instruction.Should().BeNull();
    }

    [Fact]
    public void RoutineEntry_EmptyInstruction_ShouldBeValid()
    {
        var entry = new RoutineEntry
        {
            Id = "test",
            Time = "12:00",
            Action = "reminder",
            Instruction = ""
        };

        entry.Instruction.Should().BeEmpty();
    }

    [Fact]
    public void RoutineEntry_VeryLongInstruction_ShouldBeValid()
    {
        var entry = new RoutineEntry
        {
            Id = "test",
            Time = "12:00",
            Action = "reminder",
            Instruction = new string('A', 10000)
        };

        entry.Instruction.Length.Should().Be(10000);
    }

    // ──────────────── DailyRoutineConfig 边界 ────────────────

    [Fact]
    public void DailyRoutineConfig_DefaultValues_ShouldBeValid()
    {
        var config = new DailyRoutineConfig();

        config.Enabled.Should().BeTrue();
        config.CheckIntervalSeconds.Should().Be(60);
        config.Schedule.Should().BeEmpty();
    }

    [Fact]
    public void DailyRoutineConfig_ZeroInterval_ShouldBeValid()
    {
        var config = new DailyRoutineConfig { CheckIntervalSeconds = 0 };
        config.CheckIntervalSeconds.Should().Be(0);
    }

    [Fact]
    public void DailyRoutineConfig_NegativeInterval_ShouldBeValid()
    {
        var config = new DailyRoutineConfig { CheckIntervalSeconds = -1 };
        config.CheckIntervalSeconds.Should().Be(-1);
    }

    [Fact]
    public void DailyRoutineConfig_VeryLargeSchedule_ShouldBeValid()
    {
        var config = new DailyRoutineConfig();
        for (int i = 0; i < 1000; i++)
        {
            config.Schedule.Add(new RoutineEntry
            {
                Id = $"entry_{i}",
                Time = $"{i / 60:D2}:{i % 60:D2}",
                Action = "reminder"
            });
        }

        config.Schedule.Count.Should().Be(1000);
    }

    // ──────────────── JSON 反序列化边界 ────────────────

    [Fact]
    public void Deserialize_EmptyJson_ShouldReturnDefault()
    {
        var config = System.Text.Json.JsonSerializer.Deserialize<DailyRoutineConfig>("{}");
        config.Should().NotBeNull();
        config!.Enabled.Should().BeTrue();
        config.Schedule.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_EmptySchedule_ShouldReturnEmpty()
    {
        var json = """{"Enabled":true,"CheckIntervalSeconds":60,"Schedule":[]}""";
        var config = System.Text.Json.JsonSerializer.Deserialize<DailyRoutineConfig>(json);
        config.Should().NotBeNull();
        config!.Schedule.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_InvalidJson_ShouldThrow()
    {
        var act = () => System.Text.Json.JsonSerializer.Deserialize<DailyRoutineConfig>("not json");
        act.Should().Throw<System.Text.Json.JsonException>();
    }

    [Fact]
    public void Deserialize_UnicodeInstruction_ShouldPreserve()
    {
        var json = """{"Schedule":[{"Id":"u","Time":"09:00","Action":"greeting","Enabled":true,"Instruction":"早安！🎉 今天也要加油哦～"}]}""";
        var config = System.Text.Json.JsonSerializer.Deserialize<DailyRoutineConfig>(json);
        config!.Schedule[0].Instruction.Should().Be("早安！🎉 今天也要加油哦～");
    }

    // ──────────────── Engine 构造边界 ────────────────

    [Fact]
    public void Constructor_WithNullPromptTemplates_ShouldNotThrow()
    {
        var aiMock = new Mock<IAIService>();
        var interactionMock = new Mock<IInteractionService>();
        var configMock = new Mock<IConfiguration>();

        var act = () => new DailyRoutineEngine(
            aiMock.Object,
            interactionMock.Object,
            null!, // DailyReportService can be null
            configMock.Object,
            null); // IPromptTemplateService is optional

        act.Should().NotThrow();
    }

    [Fact]
    public void Start_MultipleTimes_ShouldNotThrow()
    {
        var aiMock = new Mock<IAIService>();
        var interactionMock = new Mock<IInteractionService>();
        var configMock = new Mock<IConfiguration>();

        var engine = new DailyRoutineEngine(
            aiMock.Object, interactionMock.Object, null!, configMock.Object, null);

        engine.Start();
        engine.Start(); // Double start
        engine.Stop();
    }

    [Fact]
    public void Stop_WithoutStart_ShouldNotThrow()
    {
        var aiMock = new Mock<IAIService>();
        var interactionMock = new Mock<IInteractionService>();
        var configMock = new Mock<IConfiguration>();

        var engine = new DailyRoutineEngine(
            aiMock.Object, interactionMock.Object, null!, configMock.Object, null);

        var act = () => engine.Stop();
        act.Should().NotThrow();
    }

    [Fact]
    public void Reload_ShouldNotThrow()
    {
        var aiMock = new Mock<IAIService>();
        var interactionMock = new Mock<IInteractionService>();
        var configMock = new Mock<IConfiguration>();

        var engine = new DailyRoutineEngine(
            aiMock.Object, interactionMock.Object, null!, configMock.Object, null);

        engine.Reload();
        engine.Reload(); // Double reload
    }
}
