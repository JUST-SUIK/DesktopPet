using DesktopPet.Core.Data;
using DesktopPet.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DesktopPet.Core.Tests;

public class RepositoryTests : IDisposable
{
    private readonly DatabaseContext _context;
    private readonly Repository<AppUsage> _repository;
    private readonly string _dbPath;

    public RepositoryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.db");
        _context = new DatabaseContext($"Data Source={_dbPath}");
        _context.Database.EnsureCreated();
        _repository = new Repository<AppUsage>(_context);
    }

    [Fact]
    public async Task AddAsync_ShouldAddEntity()
    {
        // Arrange
        var appUsage = new AppUsage
        {
            AppName = "TestApp",
            StartTime = DateTime.Now,
            Category = Shared.Enums.AppCategory.Work
        };

        // Act
        var result = await _repository.AddAsync(appUsage);

        // Assert
        Assert.NotEqual(0, result.Id);
        Assert.Equal("TestApp", result.AppName);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingEntity_ShouldReturn()
    {
        // Arrange
        var appUsage = new AppUsage
        {
            AppName = "TestApp",
            StartTime = DateTime.Now,
            Category = Shared.Enums.AppCategory.Work
        };
        await _repository.AddAsync(appUsage);

        // Act
        var result = await _repository.GetByIdAsync(appUsage.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("TestApp", result.AppName);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingEntity_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllEntities()
    {
        // Arrange
        await _repository.AddAsync(new AppUsage { AppName = "App1", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Work });
        await _repository.AddAsync(new AppUsage { AppName = "App2", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Entertainment });

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task FindAsync_WithPredicate_ShouldReturnMatchingEntities()
    {
        // Arrange
        await _repository.AddAsync(new AppUsage { AppName = "WorkApp", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Work });
        await _repository.AddAsync(new AppUsage { AppName = "GameApp", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Entertainment });

        // Act
        var result = await _repository.FindAsync(a => a.Category == Shared.Enums.AppCategory.Work);

        // Assert
        Assert.Single(result);
        Assert.Equal("WorkApp", result.First().AppName);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateEntity()
    {
        // Arrange
        var appUsage = new AppUsage
        {
            AppName = "OriginalName",
            StartTime = DateTime.Now,
            Category = Shared.Enums.AppCategory.Work
        };
        await _repository.AddAsync(appUsage);

        // Act
        appUsage.AppName = "UpdatedName";
        await _repository.UpdateAsync(appUsage);
        var result = await _repository.GetByIdAsync(appUsage.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("UpdatedName", result.AppName);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveEntity()
    {
        // Arrange
        var appUsage = new AppUsage
        {
            AppName = "ToDelete",
            StartTime = DateTime.Now,
            Category = Shared.Enums.AppCategory.Work
        };
        await _repository.AddAsync(appUsage);

        // Act
        await _repository.DeleteAsync(appUsage.Id);
        var result = await _repository.GetByIdAsync(appUsage.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_NonExistingEntity_ShouldNotThrow()
    {
        // Act & Assert
        var exception = await Record.ExceptionAsync(() => _repository.DeleteAsync(999));
        Assert.Null(exception);
    }

    [Fact]
    public async Task AddAsync_MultipleEntities_ShouldIncrementId()
    {
        // Arrange
        var entity1 = new AppUsage { AppName = "App1", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Work };
        var entity2 = new AppUsage { AppName = "App2", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Work };

        // Act
        var result1 = await _repository.AddAsync(entity1);
        var result2 = await _repository.AddAsync(entity2);

        // Assert
        Assert.True(result2.Id > result1.Id);
    }

    [Fact]
    public async Task FindAsync_NoMatch_ShouldReturnEmpty()
    {
        // Arrange
        await _repository.AddAsync(new AppUsage { AppName = "App", StartTime = DateTime.Now, Category = Shared.Enums.AppCategory.Work });

        // Act
        var result = await _repository.FindAsync(a => a.AppName == "NonExisting");

        // Assert
        Assert.Empty(result);
    }

    public void Dispose()
    {
        _context.Dispose();
        try
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
        catch (IOException)
        {
            // 文件可能仍被占用，忽略
        }
    }
}
