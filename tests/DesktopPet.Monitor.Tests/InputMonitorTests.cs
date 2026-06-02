using DesktopPet.Modules.DesktopPet.Monitor.Monitors;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;
using Xunit;

namespace DesktopPet.Monitor.Tests;

public class InputMonitorTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly InputMonitor _monitor;

    public InputMonitorTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _monitor = new InputMonitor(_mockEventBus.Object);
    }

    [Fact]
    public void KeyPressCount_InitialValue_ShouldBeZero()
    {
        // Assert
        Assert.Equal(0, _monitor.KeyPressCount);
    }

    [Fact]
    public void MouseClickCount_InitialValue_ShouldBeZero()
    {
        // Assert
        Assert.Equal(0, _monitor.MouseClickCount);
    }

    [Fact]
    public void GetKeyPressRate_InitialState_ShouldReturnZero()
    {
        // Act
        var rate = _monitor.GetKeyPressRate();

        // Assert
        Assert.Equal(0, rate);
    }

    [Fact]
    public void GetMouseClickRate_InitialState_ShouldReturnZero()
    {
        // Act
        var rate = _monitor.GetMouseClickRate();

        // Assert
        Assert.Equal(0, rate);
    }

    [Fact]
    public void ResetStats_ShouldResetCounters()
    {
        // Act
        _monitor.ResetStats();

        // Assert
        Assert.Equal(0, _monitor.KeyPressCount);
        Assert.Equal(0, _monitor.MouseClickCount);
    }

    [Fact]
    public void Start_ShouldNotThrow()
    {
        // Act & Assert
        var exception = Record.Exception(() => _monitor.Start());
        Assert.Null(exception);
    }

    [Fact]
    public void Stop_ShouldNotThrow()
    {
        // Arrange
        _monitor.Start();

        // Act & Assert
        var exception = Record.Exception(() => _monitor.Stop());
        Assert.Null(exception);
    }

    [Fact]
    public void Dispose_ShouldNotThrow()
    {
        // Arrange
        _monitor.Start();

        // Act & Assert
        var exception = Record.Exception(() => _monitor.Dispose());
        Assert.Null(exception);
    }

    private void Cleanup()
    {
        _monitor?.Dispose();
    }
}
