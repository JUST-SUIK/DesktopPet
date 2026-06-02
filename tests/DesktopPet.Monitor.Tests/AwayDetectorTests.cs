using DesktopPet.Modules.DesktopPet.Monitor.Monitors;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Moq;
using Xunit;

namespace DesktopPet.Monitor.Tests;

public class AwayDetectorTests
{
    private readonly Mock<IEventBus> _mockEventBus;
    private readonly AwayDetector _detector;

    public AwayDetectorTests()
    {
        _mockEventBus = new Mock<IEventBus>();
        _detector = new AwayDetector(_mockEventBus.Object);
    }

    [Fact]
    public void AwayThreshold_DefaultValue_ShouldBe5Minutes()
    {
        // Assert
        Assert.Equal(TimeSpan.FromMinutes(5), _detector.AwayThreshold);
    }

    [Fact]
    public void AwayThreshold_CanBeSet()
    {
        // Arrange
        var newThreshold = TimeSpan.FromMinutes(10);

        // Act
        _detector.AwayThreshold = newThreshold;

        // Assert
        Assert.Equal(newThreshold, _detector.AwayThreshold);
    }

    [Fact]
    public void IsAway_DefaultValue_ShouldBeFalse()
    {
        // Assert
        Assert.False(_detector.IsAway);
    }

    [Fact]
    public void Start_ShouldNotThrow()
    {
        // Act & Assert
        var exception = Record.Exception(() => _detector.Start());
        Assert.Null(exception);
    }

    [Fact]
    public void Stop_ShouldNotThrow()
    {
        // Arrange
        _detector.Start();

        // Act & Assert
        var exception = Record.Exception(() => _detector.Stop());
        Assert.Null(exception);
    }

    [Fact]
    public void Dispose_ShouldNotThrow()
    {
        // Arrange
        _detector.Start();

        // Act & Assert
        var exception = Record.Exception(() => _detector.Dispose());
        Assert.Null(exception);
    }

    [Fact]
    public void Start_ThenStop_ShouldWork()
    {
        // Act & Assert
        var exception = Record.Exception(() =>
        {
            _detector.Start();
            Thread.Sleep(100);
            _detector.Stop();
        });
        Assert.Null(exception);
    }

    private void Cleanup()
    {
        _detector?.Dispose();
    }
}
