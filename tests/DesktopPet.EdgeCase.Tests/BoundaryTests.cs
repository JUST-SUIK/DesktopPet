using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using DesktopPet.Core.Data;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

public class BoundaryTests : IDisposable
{
    private readonly DatabaseContext _context;

    public BoundaryTests()
    {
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
    public async Task Manager_NonExistentId_ShouldReturnNull()
    {
        var manager = new AchievementManager(new Repository<Achievement>(_context));
        Assert.Null(await manager.GetAsync("nonexistent_12345"));
    }

    [Fact]
    public async Task Manager_EmptyStringId_ShouldNotThrow()
    {
        var manager = new AchievementManager(new Repository<Achievement>(_context));
        var def = new AchievementDefinition { Id = "", Name = "Empty", Description = "" };
        var ex = await Record.ExceptionAsync(() => manager.UnlockAsync(def));
        Assert.Null(ex);
    }

    [Fact]
    public async Task Manager_VeryLongName_ShouldWork()
    {
        var manager = new AchievementManager(new Repository<Achievement>(_context));
        var longName = new string('A', 10000);
        var def = new AchievementDefinition { Id = "long", Name = longName, Description = "" };
        await manager.UnlockAsync(def);
        var result = await manager.GetAsync("long");
        Assert.NotNull(result);
        Assert.Equal(longName, result.Name);
    }

    [Fact]
    public async Task Manager_NegativeProgress_ShouldStore()
    {
        var manager = new AchievementManager(new Repository<Achievement>(_context));
        var def = new AchievementDefinition { Id = "neg", Name = "Neg", Description = "" };
        await manager.UnlockAsync(def);
        await manager.UpdateProgressAsync("neg", -100);
        var result = await manager.GetAsync("neg");
        Assert.NotNull(result);
        Assert.Equal(-100, result.Progress);
    }

    [Fact]
    public async Task Manager_DoubleMaxProgress_ShouldStore()
    {
        var manager = new AchievementManager(new Repository<Achievement>(_context));
        var def = new AchievementDefinition { Id = "max", Name = "Max", Description = "" };
        await manager.UnlockAsync(def);
        await manager.UpdateProgressAsync("max", double.MaxValue);
        var result = await manager.GetAsync("max");
        Assert.NotNull(result);
    }

    [Fact]
    public async Task Handler_ZeroThreshold_ShouldAlwaysUnlock()
    {
        var handler = new EventCountHandler();
        var def = new AchievementDefinition { Id = "z", Condition = new ConditionDef { Threshold = 0 } };
        var result = await handler.CheckAsync(def, new Achievement { Progress = 0 }, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.True(result.Unlocked);
    }

    [Fact]
    public async Task Handler_NegativeThreshold_ShouldAlwaysUnlock()
    {
        var handler = new EventCountHandler();
        var def = new AchievementDefinition { Id = "n", Condition = new ConditionDef { Threshold = -5 } };
        var result = await handler.CheckAsync(def, new Achievement { Progress = 0 }, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.True(result.Unlocked);
    }

    [Fact]
    public async Task Handler_NullExisting_ShouldReturnZeroProgress()
    {
        var handler = new EventCountHandler();
        var def = new AchievementDefinition { Id = "t", Condition = new ConditionDef { Threshold = 10 } };
        var result = await handler.CheckAsync(def, null, new AchievementManager(new Repository<Achievement>(_context)));
        Assert.False(result.Unlocked);
        Assert.Equal(0, result.Progress);
    }

    [Fact]
    public void ViewModel_ProgressPercent_DivideByZero_ShouldReturnZero()
    {
        var vm = new AchievementViewModel { Threshold = 0, Progress = 50 };
        Assert.Equal(0, vm.ProgressPercent);
    }

    [Fact]
    public void ViewModel_ProgressPercent_OverThreshold_ShouldCapAt100()
    {
        var vm = new AchievementViewModel { Threshold = 50, Progress = 999 };
        Assert.Equal(100, vm.ProgressPercent);
    }

    [Fact]
    public void Config_EmptyJson_ShouldDeserialize()
    {
        var config = System.Text.Json.JsonSerializer.Deserialize<AchievementConfig>("{}");
        Assert.NotNull(config);
        Assert.Empty(config.Achievements);
    }

    [Fact]
    public void Config_EmptyArray_ShouldDeserialize()
    {
        var config = System.Text.Json.JsonSerializer.Deserialize<AchievementConfig>("""{"achievements":[]}""");
        Assert.NotNull(config);
        Assert.Empty(config.Achievements);
    }

    [Fact]
    public void Config_UnicodeNames_ShouldPreserve()
    {
        var json = """{"achievements":[{"id":"u","name":"🎉🎮 成就！","description":"中文+emoji","category":"first","hidden":false,"icon":"🏆","condition":{"type":"event_count","event":"t","threshold":1}}]}""";
        var config = System.Text.Json.JsonSerializer.Deserialize<AchievementConfig>(json);
        Assert.Equal("🎉🎮 成就！", config!.Achievements[0].Name);
    }

    [Fact]
    public void UnlockResult_Default_ShouldBeFalse()
    {
        var r = new UnlockResult();
        Assert.False(r.Unlocked);
        Assert.Equal(0, r.Progress);
        Assert.Equal(0, r.Threshold);
    }

    [Fact]
    public void VoiceConfig_Defaults_ShouldBeSane()
    {
        var c = new VoiceConfig();
        Assert.InRange(c.TtsRate, -10, 10);
        Assert.InRange(c.TtsVolume, 0, 100);
        Assert.True(c.MimoTtsEnabled);
    }
}
