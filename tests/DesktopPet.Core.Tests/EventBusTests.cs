using DesktopPet.Core.Events;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Xunit;

namespace DesktopPet.Core.Tests;

public class EventBusTests
{
    [Fact]
    public void Publish_WithSubscriber_ShouldCallHandler()
    {
        // Arrange
        var eventBus = new EventBus();
        AppChangedEvent? receivedEvent = null;
        eventBus.Subscribe<AppChangedEvent>(e => receivedEvent = e);

        var testEvent = new AppChangedEvent("TestApp", DateTime.Now);

        // Act
        eventBus.Publish(testEvent);

        // Assert
        Assert.NotNull(receivedEvent);
        Assert.Equal("TestApp", receivedEvent.AppName);
    }

    [Fact]
    public void Publish_WithoutSubscriber_ShouldNotThrow()
    {
        // Arrange
        var eventBus = new EventBus();
        var testEvent = new AppChangedEvent("TestApp", DateTime.Now);

        // Act & Assert
        var exception = Record.Exception(() => eventBus.Publish(testEvent));
        Assert.Null(exception);
    }

    [Fact]
    public void Publish_WithMultipleSubscribers_ShouldCallAllHandlers()
    {
        // Arrange
        var eventBus = new EventBus();
        int callCount = 0;
        eventBus.Subscribe<AppChangedEvent>(_ => callCount++);
        eventBus.Subscribe<AppChangedEvent>(_ => callCount++);
        eventBus.Subscribe<AppChangedEvent>(_ => callCount++);

        var testEvent = new AppChangedEvent("TestApp", DateTime.Now);

        // Act
        eventBus.Publish(testEvent);

        // Assert
        Assert.Equal(3, callCount);
    }

    [Fact]
    public void Unsubscribe_ShouldStopReceivingEvents()
    {
        // Arrange
        var eventBus = new EventBus();
        int callCount = 0;
        Action<AppChangedEvent> handler = _ => callCount++;
        eventBus.Subscribe(handler);

        // Act
        eventBus.Unsubscribe(handler);
        eventBus.Publish(new AppChangedEvent("TestApp", DateTime.Now));

        // Assert
        Assert.Equal(0, callCount);
    }

    [Fact]
    public void Publish_DifferentEventTypes_ShouldNotCrossCall()
    {
        // Arrange
        var eventBus = new EventBus();
        bool appChangedCalled = false;
        bool userLeftCalled = false;

        eventBus.Subscribe<AppChangedEvent>(_ => appChangedCalled = true);
        eventBus.Subscribe<UserLeftEvent>(_ => userLeftCalled = true);

        // Act
        eventBus.Publish(new AppChangedEvent("TestApp", DateTime.Now));

        // Assert
        Assert.True(appChangedCalled);
        Assert.False(userLeftCalled);
    }

    [Fact]
    public void Subscribe_SameHandlerTwice_ShouldCallTwice()
    {
        // Arrange
        var eventBus = new EventBus();
        int callCount = 0;
        Action<AppChangedEvent> handler = _ => callCount++;
        eventBus.Subscribe(handler);
        eventBus.Subscribe(handler);

        // Act
        eventBus.Publish(new AppChangedEvent("TestApp", DateTime.Now));

        // Assert
        Assert.Equal(2, callCount);
    }

    [Fact]
    public void Publish_HandlerThrows_ShouldNotAffectOtherHandlers()
    {
        // Arrange
        var eventBus = new EventBus();
        bool secondHandlerCalled = false;
        eventBus.Subscribe<AppChangedEvent>(_ => throw new Exception("Test"));
        eventBus.Subscribe<AppChangedEvent>(_ => secondHandlerCalled = true);

        // Act
        eventBus.Publish(new AppChangedEvent("TestApp", DateTime.Now));

        // Assert
        Assert.True(secondHandlerCalled);
    }

    [Fact]
    public void UserLeftEvent_ShouldHaveTimestamp()
    {
        // Arrange
        var leaveTime = DateTime.Now;
        var userLeftEvent = new UserLeftEvent(leaveTime);

        // Assert
        Assert.Equal(leaveTime, userLeftEvent.Timestamp);
        Assert.Equal(leaveTime, userLeftEvent.LeaveTime);
    }

    [Fact]
    public void UserReturnedEvent_ShouldHaveTimestamp()
    {
        // Arrange
        var duration = TimeSpan.FromMinutes(5);
        var userReturnedEvent = new UserReturnedEvent(duration);

        // Assert
        Assert.True(userReturnedEvent.Timestamp <= DateTime.Now);
        Assert.Equal(duration, userReturnedEvent.Duration);
    }
}
