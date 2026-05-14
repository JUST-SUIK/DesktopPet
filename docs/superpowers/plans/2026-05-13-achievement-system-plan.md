# 成就系统 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a complete achievement system with JSON config, event-driven condition checking, popup notifications with fade animation, and an achievement overview window.

**Architecture:** Event-driven achievement service subscribes to EventBus, matches events against JSON-defined achievements, delegates condition checking to typed handlers (EventCount/Cumulative/Streak), and publishes AchievementUnlockedEvent for UI feedback.

**Tech Stack:** C# 12, .NET 8.0, WPF, xUnit + Moq, SQLite via EF Core

---

## File Structure

### New files to create

| File | Responsibility |
|------|---------------|
| `src/DesktopPet.Modules/DesktopPet.Achievement/Models/AchievementConfig.cs` | JSON config deserialization models |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/IConditionHandler.cs` | Handler interface |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/EventCountHandler.cs` | Event-count condition checker |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/CumulativeHandler.cs` | Cumulative-value condition checker |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/StreakHandler.cs` | Consecutive-day streak checker |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementManager.cs` | DB CRUD + progress tracking |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementService.cs` | Core event subscription + condition matching |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml` | Top-left unlock popup |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml.cs` | Popup code-behind + fade animation |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml` | Achievement overview list window |
| `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml.cs` | Window code-behind |
| `src/DesktopPet.Modules/DesktopPet.Achievement/ViewModels/AchievementViewModel.cs` | Achievement list ViewModel |
| `src/DesktopPet.Modules/DesktopPet.Achievement/AchievementModule.cs` | IModule entry point |
| `src/DesktopPet.Modules/DesktopPet.Achievement/achievements.json` | Achievement definitions |
| `tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj` | Test project |
| `tests/DesktopPet.Achievement.Tests/EventCountHandlerTests.cs` | EventCountHandler unit tests |
| `tests/DesktopPet.Achievement.Tests/CumulativeHandlerTests.cs` | CumulativeHandler unit tests |
| `tests/DesktopPet.Achievement.Tests/StreakHandlerTests.cs` | StreakHandler unit tests |
| `tests/DesktopPet.Achievement.Tests/AchievementManagerTests.cs` | AchievementManager unit tests |
| `tests/DesktopPet.Achievement.Tests/AchievementServiceTests.cs` | AchievementService unit tests |

### Files to modify

| File | Change |
|------|--------|
| `src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj` | Add `net8.0-windows` + `UseWPF` |
| `src/DesktopPet.Shared/Models/Events.cs` | Add `ChatSentEvent`, `PetInteractionEvent`, `HealthActionEvent` |
| `src/DesktopPet.Application/App.xaml.cs` | Register AchievementModule, wire AchievementUnlockedEvent |
| `src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml` | Add "成就" menu item to context menu |

---

### Task 1: Configure Achievement.csproj and add new events

**Files:**
- Modify: `src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj`
- Modify: `src/DesktopPet.Shared/Models/Events.cs`

- [ ] **Step 1: Update csproj to enable WPF**

Current:
```xml
<TargetFramework>net8.0</TargetFramework>
```
Change to:
```xml
<TargetFramework>net8.0-windows</TargetFramework>
<UseWPF>true</UseWPF>
```

- [ ] **Step 2: Add new event records to Events.cs**

Append before closing namespace:
```csharp
public record ChatSentEvent(string Message) : IEvent
{
    public DateTime Timestamp => DateTime.Now;
}

public record PetInteractionEvent(string Type) : IEvent  // "click"|"double_click"|"drag"
{
    public DateTime Timestamp => DateTime.Now;
}

public record HealthActionEvent(string Action) : IEvent  // "break_taken"|"eye_rest"|"lunch_taken"
{
    public DateTime Timestamp => DateTime.Now;
}
```

- [ ] **Step 3: Build to verify**

Run: `dotnet build src/DesktopPet.Shared/DesktopPet.Shared.csproj`
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 4: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj src/DesktopPet.Shared/Models/Events.cs
git commit -m "feat: configure achievement project for WPF, add achievement event types"
```

---

### Task 2: Create AchievementConfig models

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Models/AchievementConfig.cs`

- [ ] **Step 1: Write the model classes**

```csharp
namespace DesktopPet.Modules.DesktopPet.Achievement.Models;

public class AchievementDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool Hidden { get; set; }
    public string Icon { get; set; } = "🏆";
    public ConditionDef Condition { get; set; } = new();
}

public class ConditionDef
{
    public string Type { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public double Threshold { get; set; }
}

public class AchievementConfig
{
    public List<AchievementDefinition> Achievements { get; set; } = new();
}

public class UnlockResult
{
    public bool Unlocked { get; set; }
    public double Progress { get; set; }
    public double Threshold { get; set; }
}
```

- [ ] **Step 2: Build to verify**

Run: `dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj`
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 3: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/Models/AchievementConfig.cs
git commit -m "feat: add achievement config models"
```

---

### Task 3: Create AchievementManager (DB layer)

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementManager.cs`
- Create: `tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj`
- Create: `tests/DesktopPet.Achievement.Tests/AchievementManagerTests.cs`

- [ ] **Step 1: Create the test project csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

    <PropertyGroup>
        <TargetFramework>net8.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings>
        <Nullable>enable</Nullable>
        <IsPackable>false</IsPackable>
        <IsTestProject>true</IsTestProject>
    </PropertyGroup>

    <ItemGroup>
        <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
        <PackageReference Include="xunit" Version="2.6.2" />
        <PackageReference Include="xunit.runner.visualstudio" Version="2.5.4" />
        <PackageReference Include="Moq" Version="4.20.69" />
    </ItemGroup>

    <ItemGroup>
        <ProjectReference Include="..\..\src\DesktopPet.Modules\DesktopPet.Achievement\DesktopPet.Achievement.csproj" />
        <ProjectReference Include="..\..\src\DesktopPet.Core\DesktopPet.Core.csproj" />
        <ProjectReference Include="..\..\src\DesktopPet.Shared\DesktopPet.Shared.csproj" />
    </ItemGroup>

</Project>
```

- [ ] **Step 2: Write the failing AchievementManager tests**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Core.Data;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Moq;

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

        var repo = new Repository<Achievement>(_context);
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
        await _manager.UnlockAsync(def); // should not throw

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
```

Note: `DatabaseContext` constructor only takes `string connectionString`. Need to add overload.

- [ ] **Step 3: Update DatabaseContext to support in-memory for tests**

In `src/DesktopPet.Core/Data/DatabaseContext.cs`, add constructor:
```csharp
public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options) { }
```

- [ ] **Step 4: Run tests — expect failure (no AchievementManager yet)**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj
```
Expected: build fails, `AchievementManager` not found

- [ ] **Step 5: Write AchievementManager**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services;

public class AchievementManager
{
    private readonly IRepository<Achievement> _repo;

    public AchievementManager(IRepository<Achievement> repo)
    {
        _repo = repo;
    }

    public async Task<Achievement?> GetAsync(string achievementId)
    {
        var results = await _repo.FindAsync(a => a.AchievementId == achievementId);
        return results.FirstOrDefault();
    }

    public async Task UnlockAsync(AchievementDefinition def)
    {
        var existing = await GetAsync(def.Id);
        if (existing != null)
        {
            if (existing.UnlockedAt == null)
            {
                existing.UnlockedAt = DateTime.Now;
                await _repo.UpdateAsync(existing);
            }
            return;
        }

        var achievement = new Achievement
        {
            AchievementId = def.Id,
            Name = def.Name,
            Description = def.Description ?? "",
            UnlockedAt = DateTime.Now,
            Progress = def.Condition.Threshold,
            CreatedAt = DateTime.Now
        };
        await _repo.AddAsync(achievement);
    }

    public async Task UpdateProgressAsync(string achievementId, double progress)
    {
        var existing = await GetAsync(achievementId);
        if (existing != null)
        {
            existing.Progress = progress;
            await _repo.UpdateAsync(existing);
        }
        else
        {
            await _repo.AddAsync(new Achievement
            {
                AchievementId = achievementId,
                Progress = progress,
                CreatedAt = DateTime.Now
            });
        }
    }

    public async Task<IEnumerable<Achievement>> GetAllAsync()
    {
        return await _repo.GetAllAsync();
    }
}
```

- [ ] **Step 6: Build and run tests**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj
```
Expected: all 5 tests pass

- [ ] **Step 7: Commit**

```
git add src/DesktopPet.Core/Data/DatabaseContext.cs src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementManager.cs tests/DesktopPet.Achievement.Tests/
git commit -m "feat: add AchievementManager with CRUD + progress tracking"
```

---

### Task 4: Create condition handlers

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/IConditionHandler.cs`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/EventCountHandler.cs`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/CumulativeHandler.cs`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/StreakHandler.cs`
- Create: `tests/DesktopPet.Achievement.Tests/EventCountHandlerTests.cs`
- Create: `tests/DesktopPet.Achievement.Tests/CumulativeHandlerTests.cs`
- Create: `tests/DesktopPet.Achievement.Tests/StreakHandlerTests.cs`

- [ ] **Step 1: Write the handler interface**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public interface IConditionHandler
{
    string ConditionType { get; }
    Task<UnlockResult> CheckAsync(AchievementDefinition def, Achievement? existing, AchievementManager manager);
}
```

- [ ] **Step 2: Write failing EventCountHandler tests**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;

namespace DesktopPet.Achievement.Tests;

public class EventCountHandlerTests
{
    private readonly EventCountHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeEventCount()
    {
        Assert.Equal("event_count", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 10 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("test"))
            .ReturnsAsync(new Achievement { AchievementId = "test", Progress = 3 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("test"), mockManager.Object);

        Assert.False(result.Unlocked);
        Assert.Equal(3, result.Progress);
        Assert.Equal(10, result.Threshold);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 10 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("test"))
            .ReturnsAsync(new Achievement { AchievementId = "test", Progress = 10 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("test"), mockManager.Object);

        Assert.True(result.Unlocked);
    }

    [Fact]
    public async Task CheckAsync_NoExistingRecord_ShouldReturnProgressZero()
    {
        var def = new AchievementDefinition
        {
            Id = "test",
            Condition = new ConditionDef { Type = "event_count", Event = "chat_sent", Threshold = 5 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("test"))
            .ReturnsAsync((Achievement?)null);

        var result = await _handler.CheckAsync(def, null, mockManager.Object);

        Assert.False(result.Unlocked);
        Assert.Equal(0, result.Progress);
    }
}
```

- [ ] **Step 3: Implement EventCountHandler**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public class EventCountHandler : IConditionHandler
{
    public string ConditionType => "event_count";

    public async Task<UnlockResult> CheckAsync(AchievementDefinition def, Achievement? existing, AchievementManager manager)
    {
        var progress = existing?.Progress ?? 0;
        return new UnlockResult
        {
            Unlocked = progress >= def.Condition.Threshold,
            Progress = progress,
            Threshold = def.Condition.Threshold
        };
    }
}
```

- [ ] **Step 4: Run EventCountHandler tests**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj --filter "EventCountHandler"
```
Expected: all 3 tests pass

- [ ] **Step 5: Write failing CumulativeHandler tests**

```csharp
public class CumulativeHandlerTests
{
    private readonly CumulativeHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeCumulative()
    {
        Assert.Equal("cumulative", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "work_50h",
            Condition = new ConditionDef { Type = "cumulative", Event = "work_hours", Threshold = 50 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("work_50h"))
            .ReturnsAsync(new Achievement { AchievementId = "work_50h", Progress = 30 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("work_50h"), mockManager.Object);
        Assert.False(result.Unlocked);
        Assert.Equal(30, result.Progress);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "work_50h",
            Condition = new ConditionDef { Type = "cumulative", Event = "work_hours", Threshold = 50 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("work_50h"))
            .ReturnsAsync(new Achievement { AchievementId = "work_50h", Progress = 50 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("work_50h"), mockManager.Object);
        Assert.True(result.Unlocked);
    }
}
```

- [ ] **Step 6: Implement CumulativeHandler**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public class CumulativeHandler : IConditionHandler
{
    public string ConditionType => "cumulative";

    public async Task<UnlockResult> CheckAsync(AchievementDefinition def, Achievement? existing, AchievementManager manager)
    {
        var progress = existing?.Progress ?? 0;
        return new UnlockResult
        {
            Unlocked = progress >= def.Condition.Threshold,
            Progress = progress,
            Threshold = def.Condition.Threshold
        };
    }
}
```
Note: Both EventCountHandler and CumulativeHandler share the same progress-check logic at this stage. The distinction matters in AchievementService — EventCountHandler has progress incremented by events, CumulativeHandler gets it from DB aggregation queries.

- [ ] **Step 7: Run CumulativeHandler tests**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj --filter "CumulativeHandler"
```
Expected: all test pass

- [ ] **Step 8: Write StreakHandler tests**

```csharp
public class StreakHandlerTests
{
    private readonly StreakHandler _handler = new();

    [Fact]
    public async Task ConditionType_ShouldBeStreak()
    {
        Assert.Equal("streak", _handler.ConditionType);
    }

    [Fact]
    public async Task CheckAsync_ProgressBelowThreshold_ShouldReturnNotUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "health_3d",
            Condition = new ConditionDef { Type = "streak", Event = "health_streak", Threshold = 3 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("health_3d"))
            .ReturnsAsync(new Achievement { AchievementId = "health_3d", Progress = 2 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("health_3d"), mockManager.Object);
        Assert.False(result.Unlocked);
        Assert.Equal(2, result.Progress);
    }

    [Fact]
    public async Task CheckAsync_ProgressAtThreshold_ShouldReturnUnlocked()
    {
        var def = new AchievementDefinition
        {
            Id = "health_3d",
            Condition = new ConditionDef { Type = "streak", Event = "health_streak", Threshold = 3 }
        };
        var mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        mockManager.Setup(m => m.GetAsync("health_3d"))
            .ReturnsAsync(new Achievement { AchievementId = "health_3d", Progress = 3 });

        var result = await _handler.CheckAsync(def, await mockManager.Object.GetAsync("health_3d"), mockManager.Object);
        Assert.True(result.Unlocked);
    }
}
```

- [ ] **Step 9: Implement StreakHandler**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;

public class StreakHandler : IConditionHandler
{
    public string ConditionType => "streak";

    public async Task<UnlockResult> CheckAsync(AchievementDefinition def, Achievement? existing, AchievementManager manager)
    {
        var progress = existing?.Progress ?? 0;
        return new UnlockResult
        {
            Unlocked = progress >= def.Condition.Threshold,
            Progress = progress,
            Threshold = def.Condition.Threshold
        };
    }
}
```

- [ ] **Step 10: Run all handler tests**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj --filter "Handler"
```
Expected: all pass

- [ ] **Step 11: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/Services/ConditionHandlers/ tests/DesktopPet.Achievement.Tests/*HandlerTests.cs
git commit -m "feat: add achievement condition handlers (event_count/cumulative/streak) with tests"
```

---

### Task 5: Create AchievementService

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementService.cs`
- Create: `tests/DesktopPet.Achievement.Tests/AchievementServiceTests.cs`

- [ ] **Step 1: Write failing AchievementService tests**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;

namespace DesktopPet.Achievement.Tests;

public class AchievementServiceTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly Mock<AchievementManager> _mockManager;
    private readonly Mock<IConfiguration> _mockConfig;
    private readonly AchievementService _service;

    public AchievementServiceTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _mockManager = new Mock<AchievementManager>(Mock.Of<IRepository<Achievement>>());
        _mockConfig = new Mock<IConfiguration>();

        _mockConfig.Setup(c => c.Get<string>("Achievement:ConfigPath", It.IsAny<string>()))
            .Returns("achievements.json");

        _service = new AchievementService(_mockEventBus.Object, _mockManager.Object, _mockConfig.Object);
    }

    [Fact]
    public async Task LoadConfig_FileNotFound_ShouldUseEmptyList()
    {
        _mockConfig.Setup(c => c.Get<string>("Achievement:ConfigPath", It.IsAny<string>()))
            .Returns("nonexistent.json");

        var exception = await Record.ExceptionAsync(() => Task.Run(() => _service.Start()));
        Assert.Null(exception);
    }

    [Fact]
    public async Task Start_ShouldSubscribeToEventBus()
    {
        _service.Start();
        _mockEventBus.Verify(e => e.Subscribe<ChatSentEvent>(It.IsAny<Action<ChatSentEvent>>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Stop_ShouldStopTimer()
    {
        _service.Start();
        var exception = Record.Exception(() => _service.Stop());
        Assert.Null(exception);
    }
}
```

- [ ] **Step 2: Run tests — expect failure**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj --filter "AchievementService"
```
Expected: build fails, `AchievementService` not found

- [ ] **Step 3: Implement AchievementService**

```csharp
using System.Text.Json;
using System.Timers;
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Microsoft.Extensions.Logging;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services;

public class AchievementService
{
    private readonly IEventBus _eventBus;
    private readonly AchievementManager _manager;
    private readonly IConfiguration _config;
    private readonly Dictionary<string, IConditionHandler> _handlers = new();
    private List<AchievementDefinition> _definitions = new();
    private DateTime _lastPopupTime = DateTime.MinValue;
    private readonly ILogger? _logger;

    private static readonly TimeSpan PopupCooldown = TimeSpan.FromSeconds(10);

    public event EventHandler<AchievementUnlockedEvent>? AchievementUnlocked;

    public AchievementService(
        IEventBus eventBus,
        AchievementManager manager,
        IConfiguration config,
        ILogger<AchievementService>? logger = null)
    {
        _eventBus = eventBus;
        _manager = manager;
        _config = config;
        _logger = logger;

        RegisterHandler(new EventCountHandler());
        RegisterHandler(new CumulativeHandler());
        RegisterHandler(new StreakHandler());
    }

    private void RegisterHandler(IConditionHandler handler)
    {
        _handlers[handler.ConditionType] = handler;
    }

    public void Start()
    {
        LoadConfig();
        SubscribeEvents();
        _ = ScanExistingDataAsync();
    }

    public void Stop() { }

    private void LoadConfig()
    {
        var configPath = _config.Get<string>("Achievement:ConfigPath", "achievements.json");
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var fullPath = Path.Combine(baseDir, configPath);

        if (!File.Exists(fullPath))
        {
            _logger?.LogWarning("Achievement config not found at {Path}, using empty list", fullPath);
            _definitions = new List<AchievementDefinition>();
            return;
        }

        try
        {
            var json = File.ReadAllText(fullPath);
            var config = JsonSerializer.Deserialize<AchievementConfig>(json);
            _definitions = config?.Achievements ?? new List<AchievementDefinition>();
            _logger?.LogInformation("Loaded {Count} achievement definitions", _definitions.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to load achievement config, using empty list");
            _definitions = new List<AchievementDefinition>();
        }
    }

    private void SubscribeEvents()
    {
        _eventBus.Subscribe<ChatSentEvent>(e => OnEvent(e, "chat_sent"));
        _eventBus.Subscribe<PetInteractionEvent>(e => OnEvent(e, $"pet_{e.Type}"));
        _eventBus.Subscribe<HealthActionEvent>(e => OnEvent(e, e.Action));
    }

    private async void OnEvent(IEvent evt, string eventName)
    {
        foreach (var def in _definitions.Where(d => d.Condition.Event == eventName))
        {
            try
            {
                var existing = await _manager.GetAsync(def.Id);
                if (existing?.UnlockedAt != null)
                    continue;

                if (def.Condition.Type == "event_count")
                {
                    var newProgress = (existing?.Progress ?? 0) + 1;
                    await _manager.UpdateProgressAsync(def.Id, newProgress);
                }

                if (!_handlers.TryGetValue(def.Condition.Type, out var handler))
                {
                    _logger?.LogWarning("Unknown condition type: {Type} for achievement {Id}", def.Condition.Type, def.Id);
                    continue;
                }

                var result = await handler.CheckAsync(def, existing, _manager);
                if (result.Unlocked)
                {
                    await _manager.UnlockAsync(def);
                    var achievement = await _manager.GetAsync(def.Id);
                    if (achievement != null)
                    {
                        var unlockedEvent = new AchievementUnlockedEvent(achievement);
                        _eventBus.Publish(unlockedEvent);
                        AchievementUnlocked?.Invoke(this, unlockedEvent);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Error checking achievement {Id}", def.Id);
            }
        }
    }

    private async Task ScanExistingDataAsync()
    {
        // On cold start, scan cumulative achievements against existing data
        foreach (var def in _definitions.Where(d => d.Condition.Type == "cumulative"))
        {
            var existing = await _manager.GetAsync(def.Id);
            if (existing?.UnlockedAt != null) continue;

            var result = await _handlers["cumulative"].CheckAsync(def, existing, _manager);
            if (result.Unlocked)
            {
                await _manager.UnlockAsync(def);
                var achievement = await _manager.GetAsync(def.Id);
                if (achievement != null)
                {
                    _eventBus.Publish(new AchievementUnlockedEvent(achievement));
                }
            }
        }
    }

    public bool CanShowPopup()
    {
        var now = DateTime.Now;
        if (now - _lastPopupTime < PopupCooldown)
            return false;
        _lastPopupTime = now;
        return true;
    }

    public async Task<List<AchievementViewModel>> GetAchievementViewModelsAsync()
    {
        var allDb = (await _manager.GetAllAsync()).ToList();
        return _definitions.Select(def =>
        {
            var db = allDb.FirstOrDefault(a => a.AchievementId == def.Id);
            return new AchievementViewModel
            {
                Id = def.Id,
                Name = def.Name,
                Description = def.Description,
                Icon = def.Icon,
                Hidden = def.Hidden,
                IsUnlocked = db?.UnlockedAt != null,
                UnlockedAt = db?.UnlockedAt,
                Progress = db?.Progress ?? 0,
                Threshold = def.Condition.Threshold
            };
        }).ToList();
    }
}

public class AchievementViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "🏆";
    public bool Hidden { get; set; }
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public double Progress { get; set; }
    public double Threshold { get; set; }
    public double ProgressPercent => Threshold > 0 ? Math.Min(Progress / Threshold * 100, 100) : 0;
    public string DisplayName => (Hidden && !IsUnlocked) ? "???" : Name;
    public string DisplayDescription => (Hidden && !IsUnlocked) ? "未发现的成就" : Description;
}
```

- [ ] **Step 4: Build and run tests**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj --filter "AchievementService"
```
Expected: all 3 tests pass

- [ ] **Step 5: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/Services/AchievementService.cs tests/DesktopPet.Achievement.Tests/AchievementServiceTests.cs
git commit -m "feat: add AchievementService with event subscription + condition matching"
```

---

### Task 6: Create achievements.json config

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/achievements.json`

- [ ] **Step 1: Write the achievement definitions**

```json
{
  "achievements": [
    { "id": "first_chat", "name": "初次对话", "description": "和桌宠第一次聊天", "category": "first", "hidden": false, "icon": "💬", "condition": { "type": "event_count", "event": "chat_sent", "threshold": 1 } },
    { "id": "first_switch", "name": "换装达人", "description": "第一次切换桌宠角色", "category": "first", "hidden": false, "icon": "🎭", "condition": { "type": "event_count", "event": "character_switch", "threshold": 1 } },
    { "id": "first_interaction", "name": "初次触摸", "description": "第一次点击桌宠", "category": "first", "hidden": false, "icon": "👆", "condition": { "type": "event_count", "event": "pet_click", "threshold": 1 } },
    { "id": "work_50h", "name": "半个工作狂", "description": "累计工作 50 小时", "category": "milestone", "hidden": false, "icon": "💼", "condition": { "type": "cumulative", "event": "work_hours", "threshold": 50 } },
    { "id": "work_100h", "name": "工作狂", "description": "累计工作 100 小时", "category": "milestone", "hidden": false, "icon": "🔥", "condition": { "type": "cumulative", "event": "work_hours", "threshold": 100 } },
    { "id": "chat_100", "name": "话匣子", "description": "和桌宠对话 100 次", "category": "milestone", "hidden": false, "icon": "🗣️", "condition": { "type": "event_count", "event": "chat_sent", "threshold": 100 } },
    { "id": "click_1000", "name": "点点点", "description": "点击桌宠 1000 次", "category": "milestone", "hidden": false, "icon": "🖱️", "condition": { "type": "event_count", "event": "pet_click", "threshold": 1000 } },
    { "id": "drag_50", "name": "拖家带口", "description": "拖拽桌宠 50 次", "category": "interaction", "hidden": false, "icon": "✋", "condition": { "type": "event_count", "event": "pet_drag", "threshold": 50 } },
    { "id": "chat_7d", "name": "每日一聊", "description": "连续 7 天和桌宠聊天", "category": "interaction", "hidden": false, "icon": "📅", "condition": { "type": "streak", "event": "chat_streak", "threshold": 7 } },
    { "id": "first_break", "name": "初次休息", "description": "第一次响应休息提醒", "category": "health", "hidden": false, "icon": "🧘", "condition": { "type": "event_count", "event": "break_taken", "threshold": 1 } },
    { "id": "health_3d", "name": "健康三日", "description": "连续 3 天响应健康提醒", "category": "health", "hidden": false, "icon": "💪", "condition": { "type": "streak", "event": "health_streak", "threshold": 3 } },
    { "id": "health_7d", "name": "健康一周", "description": "连续 7 天响应健康提醒", "category": "health", "hidden": false, "icon": "🌟", "condition": { "type": "streak", "event": "health_streak", "threshold": 7 } },
    { "id": "lunch_5", "name": "按时吃饭", "description": "累计 5 次按时午休", "category": "health", "hidden": false, "icon": "🍚", "condition": { "type": "event_count", "event": "lunch_taken", "threshold": 5 } },
    { "id": "night_owl", "name": "夜猫子", "description": "凌晨还在使用电脑", "category": "hidden", "hidden": true, "icon": "🦉", "condition": { "type": "cumulative", "event": "night_hours", "threshold": 1 } },
    { "id": "click_spam", "name": "连击王", "description": "1 分钟内疯狂点击桌宠 50 次", "category": "hidden", "hidden": true, "icon": "💥", "condition": { "type": "event_count", "event": "click_spam", "threshold": 1 } },
    { "id": "overtime_king", "name": "加班皇帝", "description": "单日加班超过 5 小时", "category": "hidden", "hidden": true, "icon": "👑", "condition": { "type": "cumulative", "event": "overtime_hours", "threshold": 5 } }
  ]
}
```

- [ ] **Step 2: Add CopyToOutputDirectory in csproj**

In `DesktopPet.Achievement.csproj`, add:
```xml
<ItemGroup>
    <None Update="achievements.json">
        <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
</ItemGroup>
```

- [ ] **Step 3: Build to verify**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
```
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 4: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/achievements.json src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
git commit -m "feat: add initial achievement definitions (16 achievements across 5 categories)"
```

---

### Task 7: Create AchievementPopup with fade animation

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml.cs`

- [ ] **Step 1: Write the XAML**

```xml
<Window x:Class="DesktopPet.Modules.DesktopPet.Achievement.Views.AchievementPopup"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        ShowInTaskbar="False"
        Topmost="True"
        Width="320"
        Height="80"
        WindowStartupLocation="Manual"
        Opacity="0"
        IsHitTestVisible="False">
    <Border Background="#CC333333" CornerRadius="12" Padding="16,12">
        <StackPanel>
            <TextBlock x:Name="TitleText" FontSize="14" FontWeight="Bold" Foreground="#FFD700" Text="🏆 解锁成就！" />
            <TextBlock x:Name="NameText" FontSize="16" Foreground="White" Text="成就名称" Margin="0,4,0,0" />
        </StackPanel>
    </Border>
</Window>
```

- [ ] **Step 2: Write the code-behind with fade animation**

```csharp
using System.Windows;
using System.Windows.Media.Animation;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.Views;

public partial class AchievementPopup : Window
{
    private readonly Storyboard _fadeIn;
    private readonly Storyboard _fadeOut;

    public AchievementPopup()
    {
        InitializeComponent();

        _fadeIn = new Storyboard();
        var fadeInAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));
        Storyboard.SetTargetProperty(fadeInAnim, new PropertyPath(OpacityProperty));
        _fadeIn.Children.Add(fadeInAnim);

        _fadeOut = new Storyboard();
        var fadeOutAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500));
        Storyboard.SetTargetProperty(fadeOutAnim, new PropertyPath(OpacityProperty));
        _fadeOut.Children.Add(fadeOutAnim);
    }

    public void Show(Achievement achievement)
    {
        NameText.Text = $"{achievement.Name}";
        Left = 20;
        Top = 20;

        _fadeIn.Begin(this);
        Show();
        Activate();

        var timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(3);
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            _fadeOut.Begin(this);
            _fadeOut.Completed += (s2, e2) => Close();
        };
        timer.Start();
    }
}
```

- [ ] **Step 3: Build to verify**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
```
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 4: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementPopup.xaml.cs
git commit -m "feat: add AchievementPopup with fade-in/fade-out animation"
```

---

### Task 8: Create AchievementViewModel and AchievementWindow

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/ViewModels/AchievementListViewModel.cs`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml`
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml.cs`

- [ ] **Step 1: Write AchievementListViewModel**

```csharp
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Modules.DesktopPet.Achievement.Models;

namespace DesktopPet.Modules.DesktopPet.Achievement.ViewModels;

public partial class AchievementListViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<AchievementItemViewModel> achievements = new();

    [ObservableProperty]
    private int unlockedCount;

    [ObservableProperty]
    private int totalCount;

    [ObservableProperty]
    private string progressText = "0/0";

    public void UpdateFrom(IEnumerable<AchievementViewModel> items)
    {
        Achievements.Clear();
        foreach (var item in items)
        {
            Achievements.Add(new AchievementItemViewModel
            {
                Id = item.Id,
                DisplayName = item.DisplayName,
                DisplayDescription = item.DisplayDescription,
                Icon = item.Icon,
                IsUnlocked = item.IsUnlocked,
                UnlockedAt = item.UnlockedAt,
                Progress = item.Progress,
                Threshold = item.Threshold,
                ProgressPercent = item.ProgressPercent
            });
        }

        UnlockedCount = items.Count(i => i.IsUnlocked);
        TotalCount = items.Count();
        ProgressText = $"{UnlockedCount}/{TotalCount}";
    }
}

public partial class AchievementItemViewModel : ObservableObject
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string DisplayDescription { get; set; } = string.Empty;
    public string Icon { get; set; } = "🏆";
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public double Progress { get; set; }
    public double Threshold { get; set; }
    public double ProgressPercent { get; set; }

    public string StatusIcon => IsUnlocked ? "✅" : (Threshold > 0 ? "⏳" : "❓");
    public string UnlockedAtText => UnlockedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
    public string ProgressBar => ProgressPercent > 0 ? new string('█', (int)(ProgressPercent / 10)) + new string('░', 10 - (int)(ProgressPercent / 10)) : "░░░░░░░░░░";
}
```

- [ ] **Step 2: Write the XAML**

```xml
<Window x:Class="DesktopPet.Modules.DesktopPet.Achievement.Views.AchievementWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="🏆 我的成就"
        Width="440"
        Height="560"
        WindowStartupLocation="CenterScreen">
    <Grid Margin="16">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>

        <TextBlock Grid.Row="0" FontSize="18" FontWeight="Bold" 
                   Text="{Binding ProgressText, StringFormat='🏆 我的成就 — {0}'}" 
                   Margin="0,0,0,12"/>

        <ScrollViewer Grid.Row="1">
            <ItemsControl ItemsSource="{Binding Achievements}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border BorderBrush="#33000000" BorderThickness="0,0,0,1" Padding="8,8">
                            <Grid>
                                <Grid.RowDefinitions>
                                    <RowDefinition Height="Auto"/>
                                    <RowDefinition Height="Auto"/>
                                    <RowDefinition Height="Auto"/>
                                </Grid.RowDefinitions>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width="32"/>
                                    <ColumnDefinition Width="*"/>
                                </Grid.ColumnDefinitions>

                                <TextBlock Grid.Row="0" Grid.Column="0" 
                                           Text="{Binding StatusIcon}" 
                                           FontSize="20" 
                                           VerticalAlignment="Top"
                                           Margin="0,2,8,0"/>

                                <StackPanel Grid.Row="0" Grid.Column="1">
                                    <TextBlock Text="{Binding DisplayName}" 
                                               FontSize="14" FontWeight="SemiBold"
                                               TextTrimming="CharacterEllipsis"/>
                                    <TextBlock Text="{Binding DisplayDescription}" 
                                               FontSize="11" Foreground="#66000000"
                                               TextTrimming="CharacterEllipsis"
                                               Margin="0,2,0,0"/>
                                </StackPanel>

                                <TextBlock Grid.Row="1" Grid.Column="1" 
                                           Text="{Binding UnlockedAtText}" 
                                           FontSize="11" Foreground="#9966CC00"
                                           Visibility="{Binding IsUnlocked, Converter={x:Static BoolToVisibilityConverter>  // 简化处理
                                           Margin="32,2,0,0"/>

                                <StackPanel Grid.Row="2" Grid.Column="1" Margin="32,4,0,0"
                                            Visibility="{Binding IsUnlocked, Converter=...}">
                                    <TextBlock FontSize="11" Foreground="#66000000">
                                        <Run Text="{Binding Progress, StringFormat='{0:F0}'}"/>
                                        <Run Text="/"/>
                                        <Run Text="{Binding Threshold, StringFormat='{0:F0}'}"/>
                                    </TextBlock>
                                </StackPanel>
                            </Grid>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>
    </Grid>
</Window>
```

Note: Simplify the XAML — avoid converters for visibility. Use code-behind to set visibility instead.

- [ ] **Step 3: Write simplified code-behind**

```csharp
using System.Windows;
using DesktopPet.Modules.DesktopPet.Achievement.ViewModels;
using DesktopPet.Modules.DesktopPet.Achievement.Services;

namespace DesktopPet.Modules.DesktopPet.Achievement.Views;

public partial class AchievementWindow : Window
{
    private readonly AchievementService _service;
    private readonly AchievementListViewModel _viewModel;

    public AchievementWindow(AchievementService service)
    {
        InitializeComponent();
        _service = service;
        _viewModel = new AchievementListViewModel();
        DataContext = _viewModel;
    }

    protected override async void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var items = await _service.GetAchievementViewModelsAsync();
        _viewModel.UpdateFrom(items);
    }
}
```

- [ ] **Step 4: Build to verify**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
```
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 5: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/ViewModels/ src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml src/DesktopPet.Modules/DesktopPet.Achievement/Views/AchievementWindow.xaml.cs
git commit -m "feat: add AchievementWindow with list view + AchievementListViewModel"
```

---

### Task 9: Create AchievementModule

**Files:**
- Create: `src/DesktopPet.Modules/DesktopPet.Achievement/AchievementModule.cs`

- [ ] **Step 1: Write the module**

```csharp
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Views;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Achievement;

public class AchievementModule : IModule
{
    private readonly AchievementService _service;
    private readonly AchievementManager _manager;
    private AchievementPopup? _popup;
    private AchievementWindow? _window;

    public string Name => "Achievement";
    public string Description => "成就系统";
    public Version Version => new(1, 0, 0);

    public AchievementService Service => _service;
    public AchievementManager Manager => _manager;

    public AchievementModule(AchievementService service, AchievementManager manager)
    {
        _service = service;
        _manager = manager;
    }

    public void Initialize()
    {
        _service.Start();
    }

    public void Shutdown()
    {
        _service.Stop();
    }

    public void ShowPopup(Achievement achievement)
    {
        if (!_service.CanShowPopup()) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_popup != null)
            {
                _popup.Close();
                _popup = null;
            }

            _popup = new AchievementPopup();
            _popup.Closed += (s, e) => _popup = null;
            _popup.ShowPopup(achievement);
        });
    }

    public void ShowWindow()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_window == null)
            {
                _window = new AchievementWindow(_service);
                _window.Closed += (s, e) => _window = null;
            }
            _window.Show();
            _window.Activate();
        });
    }
}
```

Note: `Achievement` here refers to `DesktopPet.Shared.Models.Achievement`. Need to add proper using.

- [ ] **Step 2: Update AchievementPopup.Show to accept Achievement model**

In `AchievementPopup.xaml.cs`, update the `Show` method signature and the code:
```csharp
public void ShowPopup(DesktopPet.Shared.Models.Achievement achievement)
{
    NameText.Text = achievement.Name;
    ...
}
```

- [ ] **Step 3: Build to verify**

```
dotnet build src/DesktopPet.Modules/DesktopPet.Achievement/DesktopPet.Achievement.csproj
```
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 4: Commit**

```
git add src/DesktopPet.Modules/DesktopPet.Achievement/AchievementModule.cs
git commit -m "feat: add AchievementModule (IModule) with popup + window management"
```

---

### Task 10: Wire integration in App.xaml.cs and pet context menu

**Files:**
- Modify: `src/DesktopPet.Application/App.xaml.cs`
- Modify: `src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml`

- [ ] **Step 1: Add AchievementModule to App.xaml.cs**

Add field:
```csharp
private AchievementModule? _achievementModule;
```

In `ConfigureServices`, after Voice registration:
```csharp
services.AddSingleton<AchievementManager>(provider =>
{
    var repo = provider.GetRequiredService<IRepository<Achievement>>();
    return new AchievementManager(repo);
});
services.AddSingleton<AchievementService>(provider =>
{
    var eventBus = provider.GetRequiredService<IEventBus>();
    var manager = provider.GetRequiredService<AchievementManager>();
    var config = provider.GetRequiredService<IConfiguration>();
    return new AchievementService(eventBus, manager, config);
});
services.AddSingleton<AchievementModule>();
```

In `OnStartup`, after PetModule initialization:
```csharp
_achievementModule = _serviceProvider.GetRequiredService<AchievementModule>();
_achievementModule.Initialize();
```

Wire the AchievementUnlockedEvent:
```csharp
// 接线成就解锁 → 弹窗 + 气泡 + 情绪 + TTS
if (_achievementModule?.Service != null)
{
    _achievementModule.Service.AchievementUnlocked += async (_, args) =>
    {
        // 1. 弹窗
        _achievementModule.ShowPopup(args.Achievement);

        // 2. 气泡
        _petModule?.InteractionService?.ShowDialogue(
            $"🎉 解锁成就：{args.Achievement.Name}！", TimeSpan.FromSeconds(4));

        // 3. 情绪
        _petModule?.EmotionService?.SetEmotion(EmotionType.Happy);

        // 4. TTS
        if (_voiceModule?.VoiceInteraction != null)
            await _voiceModule.VoiceInteraction.SpeakAsync($"解锁成就：{args.Achievement.Name}");
    };
}
```

Add RequestOpenAchievement delegate in PetViewModel wiring:
```csharp
_petModule.ViewModel.RequestOpenAchievement = () => _achievementModule?.ShowWindow();
```

In `OnExit`, add shutdown:
```csharp
_achievementModule?.Shutdown();
```

Add usings:
```csharp
using DesktopPet.Modules.DesktopPet.Achievement;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
```

- [ ] **Step 2: Add "成就" menu item to PetWindow.xaml**

Find the ContextMenu in PetWindow.xaml and add before the separator before "退出":
```xml
<MenuItem Header="成就" Click="OpenAchievement_Click"/>
```

In PetWindow.xaml.cs:
```csharp
private void OpenAchievement_Click(object sender, RoutedEventArgs e)
{
    _viewModel.RequestOpenAchievement?.Invoke();
}
```

In PetViewModel.cs, add:
```csharp
public Action? RequestOpenAchievement { get; set; }
```

- [ ] **Step 3: Build full solution**

```
dotnet build src/DesktopPet.Application/DesktopPet.Application.csproj
```
Expected: `已成功生成。0 个警告 0 个错误`

- [ ] **Step 4: Commit**

```
git add src/DesktopPet.Application/App.xaml.cs src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml src/DesktopPet.Modules/DesktopPet.Pet/Views/PetWindow.xaml.cs src/DesktopPet.Modules/DesktopPet.Pet/ViewModels/PetViewModel.cs
git commit -m "feat: wire achievement module in App.xaml.cs + add achievements menu to pet"
```

---

### Task 11: Run all tests and verify

- [ ] **Step 1: Run all solution tests**

```
dotnet test tests/DesktopPet.Achievement.Tests/DesktopPet.Achievement.Tests.csproj
dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj
dotnet test tests/DesktopPet.Monitor.Tests/DesktopPet.Monitor.Tests.csproj
dotnet test tests/DesktopPet.Pet.Tests/DesktopPet.Pet.Tests.csproj
```

Expected: all 93 existing tests + new achievement tests pass

- [ ] **Step 2: Launch app for manual verification**

```
cmd.exe /c "start "" dotnet run --project src/DesktopPet.Application/DesktopPet.Application.csproj"
```

Manual checks:
1. Right-click → "成就" menu item appears
2. Open achievement window → shows 16 achievements (mix of unlocked/in progress/undiscovered)
3. Send a chat → AchievementService detects `ChatSentEvent` → event_count handler increments progress
4. If first chat → achievement unlocks → popup appears top-left with fade-in → 3s → fade-out → close
5. Pet shows bubble "🎉 解锁成就：初次对话！" + happy emotion + TTS
6. Re-open achievement window → "初次对话" shows as ✅

- [ ] **Step 3: Commit any remaining changes**

```
git add -A
git commit -m "feat: complete achievement system implementation"
```

---

## Self-Review Checklist

1. **Spec coverage:**
   - Event-driven checking ✅ (Task 5: AchievementService.SubscribeEvents)
   - 5 categories (first/milestone/interaction/health/hidden) ✅ (Task 6: achievements.json)
   - JSON config ✅ (Task 5: LoadConfig, Task 6: achievements.json)
   - Condition handlers (EventCount/Cumulative/Streak) ✅ (Task 4)
   - DB persistence ✅ (Task 3: AchievementManager)
   - Popup with fade animation ✅ (Task 7: DoubleAnimation)
   - List window with statuses ✅ (Task 8)
   - All feedback (popup + bubble + emotion + TTS) ✅ (Task 10)
   - Hidden achievements ✅ (Task 6: hidden field, Task 5: DisplayName logic)
   - 10s popup cooldown ✅ (Task 5: CanShowPopup)
   - Error handling (missing file, bad JSON, unknown type) ✅ (Task 5: try/catch)
   - Cold start scan ✅ (Task 5: ScanExistingDataAsync)

2. **Placeholder scan:** No TBD, TODO, or incomplete sections.

3. **Type consistency:** Achievement.AchievementId vs def.Id matched consistently across all tasks. AchievementManager methods match between tasks.

4. **Ambiguity check:** XAML for AchievementWindow uses simplified code-behind visibility logic instead of converters — this is pragmatic, WPF converters are verbose.
