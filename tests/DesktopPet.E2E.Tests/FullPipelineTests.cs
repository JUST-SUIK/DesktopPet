using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Core.Events;
using DesktopPet.Core.Data;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DesktopPet.E2E.Tests;

public class FullPipelineTests : IDisposable
{
    private readonly EventBus _eventBus;
    private readonly DatabaseContext _context;

    public FullPipelineTests()
    {
        _eventBus = new EventBus();
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        _context = new DatabaseContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }

    [Fact]
    public void EventBus_ShouldDeliverEventsToSubscribers()
    {
        string? received = null;
        _eventBus.Subscribe<ChatSentEvent>(e => received = e.Message);
        _eventBus.Publish(new ChatSentEvent("Hello Ordis!"));
        Assert.Equal("Hello Ordis!", received);
    }

    [Fact]
    public void EventBus_MultipleSubscribers_ShouldAllReceive()
    {
        int count = 0;
        _eventBus.Subscribe<ChatSentEvent>(_ => count++);
        _eventBus.Subscribe<ChatSentEvent>(_ => count++);
        _eventBus.Subscribe<ChatSentEvent>(_ => count++);
        _eventBus.Publish(new ChatSentEvent("test"));
        Assert.Equal(3, count);
    }

    [Fact]
    public void EventBus_DifferentEventTypes_ShouldNotCross()
    {
        string? chatMsg = null;
        string? healthAction = null;
        _eventBus.Subscribe<ChatSentEvent>(e => chatMsg = e.Message);
        _eventBus.Subscribe<HealthActionEvent>(e => healthAction = e.Action);
        _eventBus.Publish(new ChatSentEvent("chat only"));
        Assert.Equal("chat only", chatMsg);
        Assert.Null(healthAction);
    }

    [Fact]
    public void AchievementConfig_ShouldDeserializeFromJson()
    {
        var json = """{"achievements":[{"id":"t","name":"T","description":"D","category":"first","hidden":false,"icon":"🏆","condition":{"type":"event_count","event":"chat_sent","threshold":1}}]}""";
        var config = System.Text.Json.JsonSerializer.Deserialize<AchievementConfig>(json);
        Assert.NotNull(config);
        Assert.Single(config.Achievements);
        Assert.Equal("t", config.Achievements[0].Id);
    }

    [Fact]
    public async Task AchievementManager_UnlockAndRetrieve_ShouldWork()
    {
        var repo = new Repository<Achievement>(_context);
        var manager = new AchievementManager(repo);
        var def = new AchievementDefinition { Id = "e2e_1", Name = "E2E", Description = "Test" };
        await manager.UnlockAsync(def);
        var result = await manager.GetAsync("e2e_1");
        Assert.NotNull(result);
        Assert.Equal("e2e_1", result.AchievementId);
        Assert.NotNull(result.UnlockedAt);
    }

    [Fact]
    public async Task AchievementManager_DuplicateUnlock_ShouldBeIdempotent()
    {
        var repo = new Repository<Achievement>(_context);
        var manager = new AchievementManager(repo);
        var def = new AchievementDefinition { Id = "dup", Name = "Dup", Description = "" };
        await manager.UnlockAsync(def);
        await manager.UnlockAsync(def);
        var all = await manager.GetAllAsync();
        Assert.Single(all.Where(a => a.AchievementId == "dup"));
    }

    [Fact]
    public void ConditionHandlers_AllThreeTypes_ShouldExist()
    {
        Assert.Equal("event_count", new EventCountHandler().ConditionType);
        Assert.Equal("cumulative", new CumulativeHandler().ConditionType);
        Assert.Equal("streak", new StreakHandler().ConditionType);
    }

    [Fact]
    public async Task EventCountHandler_AtThreshold_ShouldUnlock()
    {
        var handler = new EventCountHandler();
        var def = new AchievementDefinition { Id = "t", Condition = new ConditionDef { Type = "event_count", Threshold = 5 } };
        var existing = new Achievement { AchievementId = "t", Progress = 5 };
        var result = await handler.CheckAsync(def, existing, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.True(result.Unlocked);
    }

    [Fact]
    public async Task CumulativeHandler_BelowThreshold_ShouldNotUnlock()
    {
        var handler = new CumulativeHandler();
        var def = new AchievementDefinition { Id = "t", Condition = new ConditionDef { Type = "cumulative", Threshold = 50 } };
        var existing = new Achievement { AchievementId = "t", Progress = 30 };
        var result = await handler.CheckAsync(def, existing, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.False(result.Unlocked);
    }

    [Fact]
    public async Task StreakHandler_AtThreshold_ShouldUnlock()
    {
        var handler = new StreakHandler();
        var def = new AchievementDefinition { Id = "t", Condition = new ConditionDef { Type = "streak", Threshold = 7 } };
        var existing = new Achievement { AchievementId = "t", Progress = 7 };
        var result = await handler.CheckAsync(def, existing, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.True(result.Unlocked);
    }

    [Fact]
    public void VoiceConfig_DefaultValues_ShouldBeCorrect()
    {
        var config = new VoiceConfig();
        Assert.True(config.TtsEnabled);
        Assert.True(config.MimoTtsEnabled);
        Assert.Equal(15, config.MimoTtsTimeoutSeconds);
    }

    [Fact]
    public void OrdisVoiceMode_AllModes_ShouldExist()
    {
        Assert.Equal(3, Enum.GetValues<OrdisVoiceMode>().Length);
    }

    [Fact]
    public void AchievementViewModel_Hidden_ShouldMaskName()
    {
        var vm = new AchievementViewModel { Hidden = true, IsUnlocked = false, Name = "夜猫子" };
        Assert.Equal("???", vm.DisplayName);
        Assert.Equal("未发现的成就", vm.DisplayDescription);
    }

    [Fact]
    public void AchievementViewModel_Unlocked_ShouldShowRealName()
    {
        var vm = new AchievementViewModel { Hidden = false, IsUnlocked = true, Name = "初次对话", Description = "和桌宠第一次聊天" };
        Assert.Equal("初次对话", vm.DisplayName);
    }
}
