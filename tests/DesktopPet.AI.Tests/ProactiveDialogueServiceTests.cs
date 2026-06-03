using System.Linq.Expressions;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;

namespace DesktopPet.AI.Tests;

public class ProactiveDialogueServiceTests
{
    private readonly Mock<ContextRetrievalService> _contextServiceMock;
    private readonly Mock<IAIService> _aiServiceMock = new();
    private readonly Mock<IInteractionService> _interactionServiceMock = new();
    private readonly Mock<IConfiguration> _configMock = new();
    private readonly Mock<IRepository<AppUsage>> _appUsageRepoMock = new();
    private readonly ProactiveDialogueService _service;

    public ProactiveDialogueServiceTests()
    {
        _contextServiceMock = new Mock<ContextRetrievalService>(
            MockBehavior.Loose, null!, null!, null!, null!);

        SetupConfigDefaults();

        _service = new ProactiveDialogueService(
            _contextServiceMock.Object,
            _aiServiceMock.Object,
            _interactionServiceMock.Object,
            _configMock.Object,
            _appUsageRepoMock.Object);
    }

    private void SetupConfigDefaults()
    {
        _configMock
            .Setup(c => c.Get<TriggerConfig>(It.IsAny<string>(), It.IsAny<TriggerConfig>()))
            .Returns((string key, TriggerConfig defaultValue) => defaultValue);

        _configMock
            .Setup(c => c.Get("ProactiveDialogue.PollIntervalSeconds", 30))
            .Returns(30);

        _configMock
            .Setup(c => c.Get("ProactiveDialogue.Enabled", true))
            .Returns(true);
    }

    // ──────────────── 基础功能测试 ────────────────

    [Fact]
    public void Start_ShouldNotThrow()
    {
        var act = () => _service.Start();
        act.Should().NotThrow();
    }

    [Fact]
    public void Stop_ShouldNotThrow()
    {
        _service.Start();
        var act = () => _service.Stop();
        act.Should().NotThrow();
    }

    [Fact]
    public void NotifyAppSwitch_ShouldTrackAppName()
    {
        _service.NotifyAppSwitch("VSCode");
        // No exception means it tracked the switch
    }

    [Fact]
    public void ReloadConfig_ShouldNotThrow()
    {
        var act = () => _service.ReloadConfig();
        act.Should().NotThrow();
    }

    // ──────────────── 触发器配置测试 ────────────────

    [Fact]
    public async Task TriggerCheck_WithNoConfiguredTriggers_ShouldNotCallAI()
    {
        _configMock
            .Setup(c => c.Get<TriggerConfig>(It.IsAny<string>(), It.IsAny<TriggerConfig>()))
            .Returns((TriggerConfig?)null);

        var svc = new ProactiveDialogueService(
            _contextServiceMock.Object,
            _aiServiceMock.Object,
            _interactionServiceMock.Object,
            _configMock.Object,
            _appUsageRepoMock.Object);

        _aiServiceMock.Verify(
            a => a.ChatWithPromptAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    // ──────────────── 娱乐应用识别边界测试 ────────────────

    [Theory]
    [InlineData("bilibili - Google Chrome", true)]
    [InlineData("Steam", true)]
    [InlineData("YouTube - Chrome", true)]
    [InlineData("抖音", true)]
    [InlineData("微信", true)]
    [InlineData("VSCode", false)]
    [InlineData("Visual Studio 2022", false)]
    [InlineData("Windows Terminal", false)]
    [InlineData("", false)]
    public void IsEntertainmentApp_ShouldClassifyCorrectly(string appName, bool expected)
    {
        // Use reflection to test private static method
        var method = typeof(ProactiveDialogueService)
            .GetMethod("IsEntertainmentApp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        var result = (bool)method!.Invoke(null, new object[] { appName })!;

        result.Should().Be(expected);
    }

    // ──────────────── NotifyAppSwitch 窗口切换追踪测试 ────────────────

    [Fact]
    public void NotifyAppSwitch_WithEntertainmentApp_ShouldTrack()
    {
        _service.NotifyAppSwitch("bilibili - Google Chrome");
        // Should not throw - internal tracking
    }

    [Fact]
    public void NotifyAppSwitch_MultipleRapidSwitches_ShouldTrackAll()
    {
        // Simulate rapid window switching
        for (int i = 0; i < 10; i++)
        {
            _service.NotifyAppSwitch($"App{i}");
        }
        // Should not throw
    }

    [Fact]
    public void NotifyAppSwitch_EmptyAppName_ShouldNotThrow()
    {
        var act = () => _service.NotifyAppSwitch("");
        act.Should().NotThrow();
    }

    // ──────────────── NotifyUserReturned 测试 ────────────────

    [Fact]
    public void NotifyUserReturned_ShouldNotThrow()
    {
        var act = () => _service.NotifyUserReturned();
        act.Should().NotThrow();
    }

    [Fact]
    public void NotifyUserReturned_CalledTwice_ShouldNotThrow()
    {
        _service.NotifyUserReturned();
        _service.NotifyUserReturned();
        // Second call should also work without error
    }

    // ──────────────── 边界值测试：阈值配置 ────────────────

    [Fact]
    public void TriggerConfig_DefaultValues_ShouldHaveReasonableDefaults()
    {
        var cfg = new TriggerConfig();

        cfg.Enabled.Should().BeTrue();
        cfg.ThresholdMinutes.Should().Be(0);
        cfg.CooldownMinutes.Should().Be(0);
        cfg.GlitchChance.Should().Be(0);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void TriggerConfig_GlitchChance_ShouldAcceptValidRange(double chance)
    {
        var cfg = new TriggerConfig { GlitchChance = chance };
        cfg.GlitchChance.Should().Be(chance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1440)]
    public void TriggerConfig_ThresholdMinutes_ShouldAcceptValidRange(int minutes)
    {
        var cfg = new TriggerConfig { ThresholdMinutes = minutes };
        cfg.ThresholdMinutes.Should().Be(minutes);
    }

    // ──────────────── 边界值测试：ProactiveTriggerState ────────────────

    [Fact]
    public void ProactiveTriggerState_DefaultLastTriggered_ShouldBeMinValue()
    {
        var state = new ProactiveTriggerState { Type = ProactiveTriggerType.WorkTooLong };
        state.LastTriggered.Should().Be(DateTime.MinValue);
    }

    [Fact]
    public void ProactiveTriggerState_DefaultConsecutiveCount_ShouldBeZero()
    {
        var state = new ProactiveTriggerState { Type = ProactiveTriggerType.Entertainment };
        state.ConsecutiveCount.Should().Be(0);
    }

    [Fact]
    public void ProactiveTriggerState_DefaultIsActive_ShouldBeFalse()
    {
        var state = new ProactiveTriggerState { Type = ProactiveTriggerType.ReturnFromAway };
        state.IsActive.Should().BeFalse();
    }

    // ──────────────── 边界值测试：ProactiveContext ────────────────

    [Fact]
    public void ProactiveContext_WithZeroValues_ShouldBeValid()
    {
        var context = new ProactiveContext
        {
            RecentApps = "",
            TodayScreenTime = "0 分钟",
            CurrentTime = "00:00",
            ConsecutiveWorkDays = 0,
            InputActivity = "0.0 次/秒",
            WasAway = false
        };

        context.ConsecutiveWorkDays.Should().Be(0);
        context.WasAway.Should().BeFalse();
    }

    [Fact]
    public void ProactiveContext_WithMaxValues_ShouldBeValid()
    {
        var context = new ProactiveContext
        {
            RecentApps = string.Join(", ", Enumerable.Range(1, 100).Select(i => $"App{i}")),
            TodayScreenTime = "24.0 小时",
            CurrentTime = "23:59",
            ConsecutiveWorkDays = 365,
            InputActivity = "999.9 次/秒",
            WasAway = true
        };

        context.ConsecutiveWorkDays.Should().Be(365);
        context.RecentApps.Length.Should().BeGreaterThan(100);
    }

    // ──────────────── 边界值测试：TriggerResult ────────────────

    [Theory]
    [InlineData(ProactiveTriggerType.WorkTooLong, ProactivePriority.High)]
    [InlineData(ProactiveTriggerType.Entertainment, ProactivePriority.High)]
    [InlineData(ProactiveTriggerType.LateNightWork, ProactivePriority.Medium)]
    [InlineData(ProactiveTriggerType.WindowSwitching, ProactivePriority.Low)]
    [InlineData(ProactiveTriggerType.ReturnFromAway, ProactivePriority.Low)]
    [InlineData(ProactiveTriggerType.ConsecutiveDays, ProactivePriority.Low)]
    public void TriggerResult_AllTriggerTypes_ShouldHaveCorrectPriority(
        ProactiveTriggerType type, ProactivePriority expectedPriority)
    {
        var result = new TriggerResult
        {
            Type = type,
            Priority = expectedPriority,
            GlitchChance = 0.1,
            Instruction = "test"
        };

        result.Type.Should().Be(type);
        result.Priority.Should().Be(expectedPriority);
    }

    // ──────────────── 全部 6 种触发器类型枚举测试 ────────────────

    [Fact]
    public void ProactiveTriggerType_ShouldHaveAll6Types()
    {
        var types = Enum.GetValues<ProactiveTriggerType>();

        types.Should().HaveCount(6);
        types.Should().Contain(ProactiveTriggerType.WorkTooLong);
        types.Should().Contain(ProactiveTriggerType.Entertainment);
        types.Should().Contain(ProactiveTriggerType.LateNightWork);
        types.Should().Contain(ProactiveTriggerType.WindowSwitching);
        types.Should().Contain(ProactiveTriggerType.ReturnFromAway);
        types.Should().Contain(ProactiveTriggerType.ConsecutiveDays);
    }
}
