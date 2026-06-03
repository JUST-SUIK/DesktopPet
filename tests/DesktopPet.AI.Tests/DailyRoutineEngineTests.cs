using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using FluentAssertions;
using Moq;

namespace DesktopPet.AI.Tests;

public class DailyRoutineEngineTests
{
    private readonly Mock<IAIService> _aiServiceMock = new();
    private readonly Mock<IInteractionService> _interactionServiceMock = new();
    private readonly Mock<IConfiguration> _configMock = new();
    private readonly Mock<IPromptTemplateService> _promptTemplateMock = new();
    private readonly Mock<DailyReportService> _dailyReportServiceMock;

    public DailyRoutineEngineTests()
    {
        // DailyReportService has concrete dependencies — use Loose to avoid deep mock chains
        _dailyReportServiceMock = new Mock<DailyReportService>(
            MockBehavior.Loose, null!, null!, null!, null!, null);

        SetupConfigDefaults();
    }

    private void SetupConfigDefaults()
    {
        _configMock
            .Setup(c => c.Get("DailyRoutine.Enabled", true))
            .Returns(true);

        _configMock
            .Setup(c => c.Get("DailyRoutine.CheckIntervalSeconds", 60))
            .Returns(60);

        _configMock
            .Setup(c => c.Get<List<RoutineEntry>>("DailyRoutine.Schedule"))
            .Returns((List<RoutineEntry>?)null);
    }

    private DailyRoutineEngine CreateEngine()
    {
        return new DailyRoutineEngine(
            _aiServiceMock.Object,
            _interactionServiceMock.Object,
            _dailyReportServiceMock.Object,
            _configMock.Object,
            _promptTemplateMock.Object);
    }

    // ──────────────── 基础功能测试 ────────────────

    [Fact]
    public void Constructor_ShouldNotThrow()
    {
        var act = () => CreateEngine();
        act.Should().NotThrow();
    }

    [Fact]
    public void Start_ShouldNotThrow()
    {
        var engine = CreateEngine();

        var act = () => engine.Start();
        act.Should().NotThrow();
    }

    [Fact]
    public void Stop_ShouldNotThrow()
    {
        var engine = CreateEngine();

        var act = () => engine.Stop();
        act.Should().NotThrow();
    }

    [Fact]
    public void Start_WhenDisabled_ShouldNotThrow()
    {
        _configMock
            .Setup(c => c.Get("DailyRoutine.Enabled", true))
            .Returns(false);

        var engine = CreateEngine();

        var act = () => engine.Start();
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_WithoutPromptTemplates_ShouldNotThrow()
    {
        var act = () => new DailyRoutineEngine(
            _aiServiceMock.Object,
            _interactionServiceMock.Object,
            _dailyReportServiceMock.Object,
            _configMock.Object,
            promptTemplates: null);

        act.Should().NotThrow();
    }

    // ──────────────── RoutineEntry 模型测试 ────────────────

    [Fact]
    public void RoutineEntry_DefaultValues_ShouldBeValid()
    {
        var entry = new RoutineEntry();

        entry.Id.Should().Be(string.Empty);
        entry.Time.Should().Be(string.Empty);
        entry.Action.Should().Be(string.Empty);
        entry.Enabled.Should().BeTrue();
        entry.Instruction.Should().BeNull();
    }

    // ──────────────── DailyRoutineConfig 模型测试 ────────────────

    [Fact]
    public void DailyRoutineConfig_DefaultEnabled_ShouldBeTrue()
    {
        var config = new DailyRoutineConfig();

        config.Enabled.Should().BeTrue();
    }

    [Fact]
    public void DailyRoutineConfig_DefaultSchedule_ShouldBeEmpty()
    {
        var config = new DailyRoutineConfig();

        config.Schedule.Should().BeEmpty();
    }

    [Fact]
    public void DailyRoutineConfig_DefaultCheckIntervalSeconds_ShouldBe60()
    {
        var config = new DailyRoutineConfig();

        config.CheckIntervalSeconds.Should().Be(60);
    }

    // ──────────────── Reload 测试 ────────────────

    [Fact]
    public void Reload_ShouldNotThrow()
    {
        var engine = CreateEngine();

        var act = () => engine.Reload();
        act.Should().NotThrow();
    }
}
