using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Core.Data;
using DesktopPet.Shared.Interfaces;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DesktopPet.Achievement.Tests;

public class AchievementManagerTests : IDisposable
{
    private readonly DatabaseContext _context;
    private readonly AchievementManager _manager;

    public AchievementManagerTests()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        _context = new DatabaseContext(options: options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();

        var repo = new Repository<AchievementEntity>(_context);
        _manager = new AchievementManager(repo);
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }

    [Fact]
    public async Task GetAsync_NonExistent_ShouldReturnNull()
    {
        var result = await _manager.GetAsync("nonexistent");
        Assert.Null(result);
    }

    [Fact]
    public async Task UnlockAsync_ShouldSetUnlockedAt()
    {
        var def = new AchievementDefinition { Id = "test_1", Name = "Test", Description = "" };
        await _manager.UnlockAsync(def);

        var saved = await _manager.GetAsync("test_1");
        Assert.NotNull(saved);
        Assert.Equal("test_1", saved.AchievementId);
        Assert.NotNull(saved.UnlockedAt);
    }

    [Fact]
    public async Task UnlockAsync_Duplicate_ShouldNotThrow()
    {
        var def = new AchievementDefinition { Id = "test_2", Name = "Test", Description = "" };
        await _manager.UnlockAsync(def);
        await _manager.UnlockAsync(def);

        var all = await _manager.GetAllAsync();
        Assert.Single(all);
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldUpdateProgress()
    {
        var def = new AchievementDefinition { Id = "test_3", Name = "Test", Description = "" };
        await _manager.UnlockAsync(def);
        await _manager.UpdateProgressAsync("test_3", 50);

        var saved = await _manager.GetAsync("test_3");
        Assert.Equal(50, saved!.Progress);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAll()
    {
        var def1 = new AchievementDefinition { Id = "a1", Name = "A1", Description = "" };
        var def2 = new AchievementDefinition { Id = "a2", Name = "A2", Description = "" };
        await _manager.UnlockAsync(def1);
        await _manager.UnlockAsync(def2);

        var all = await _manager.GetAllAsync();
        Assert.Equal(2, all.Count());
    }
}
