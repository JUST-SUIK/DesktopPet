using DesktopPet.Modules.DesktopPet.Monitor.Monitors;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;
using Xunit;

namespace DesktopPet.Monitor.Tests;

public class AppMonitorTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly AppMonitor _monitor;

    public AppMonitorTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _monitor = new AppMonitor(_mockEventBus.Object);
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

    [Fact]
    public void Start_ThenStop_ShouldWork()
    {
        // Act & Assert
        var exception = Record.Exception(() =>
        {
            _monitor.Start();
            Thread.Sleep(100);
            _monitor.Stop();
        });
        Assert.Null(exception);
    }

    private void Cleanup()
    {
        _monitor?.Dispose();
    }
}
