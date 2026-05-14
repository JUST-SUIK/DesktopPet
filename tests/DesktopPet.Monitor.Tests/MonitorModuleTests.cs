using DesktopPet.Modules.DesktopPet.Monitor;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;
using Xunit;

namespace DesktopPet.Monitor.Tests;

public class MonitorModuleTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly MonitorModule _module;

    public MonitorModuleTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _module = new MonitorModule(_mockEventBus.Object);
    }

    [Fact]
    public void Name_ShouldReturnMonitor()
    {
        // Act
        var name = _module.Name;

        // Assert
        Assert.Equal("Monitor", name);
    }

    [Fact]
    public void Description_ShouldReturnDescription()
    {
        // Act
        var description = _module.Description;

        // Assert
        Assert.False(string.IsNullOrEmpty(description));
    }

    [Fact]
    public void Version_ShouldReturnValidVersion()
    {
        // Act
        var version = _module.Version;

        // Assert
        Assert.NotNull(version);
        Assert.Equal(1, version.Major);
        Assert.Equal(0, version.Minor);
        Assert.Equal(0, version.Build);
    }

    [Fact]
    public void Initialize_ShouldNotThrow()
    {
        // Act & Assert
        var exception = Record.Exception(() => _module.Initialize());
        Assert.Null(exception);
    }

    [Fact]
    public void Shutdown_ShouldNotThrow()
    {
        // Arrange
        _module.Initialize();

        // Act & Assert
        var exception = Record.Exception(() => _module.Shutdown());
        Assert.Null(exception);
    }

    [Fact]
    public void GetInputMonitor_AfterInitialize_ShouldReturnInstance()
    {
        // Arrange
        _module.Initialize();

        // Act
        var monitor = _module.GetInputMonitor();

        // Assert
        Assert.NotNull(monitor);
    }

    [Fact]
    public void GetAwayDetector_AfterInitialize_ShouldReturnInstance()
    {
        // Arrange
        _module.Initialize();

        // Act
        var detector = _module.GetAwayDetector();

        // Assert
        Assert.NotNull(detector);
    }

    [Fact]
    public void GetInputMonitor_BeforeInitialize_ShouldReturnNull()
    {
        // Act
        var monitor = _module.GetInputMonitor();

        // Assert
        Assert.Null(monitor);
    }

    [Fact]
    public void GetAwayDetector_BeforeInitialize_ShouldReturnNull()
    {
        // Act
        var detector = _module.GetAwayDetector();

        // Assert
        Assert.Null(detector);
    }
}
