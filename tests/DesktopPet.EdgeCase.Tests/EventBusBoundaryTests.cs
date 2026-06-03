using DesktopPet.Core.Events;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：EventBus 并发 + 异常处理
/// </summary>
public class EventBusBoundaryTests
{
    // ──────────────── 基础边界 ────────────────

    [Fact]
    public void Publish_NoSubscribers_ShouldNotThrow()
    {
        var bus = new EventBus();

        var act = () => bus.Publish(new ChatSentEvent("test"));
        act.Should().NotThrow();
    }

    [Fact]
    public void Subscribe_SameHandlerTwice_ShouldReceiveTwice()
    {
        var bus = new EventBus();
        int count = 0;
        Action<ChatSentEvent> handler = _ => count++;

        bus.Subscribe(handler);
        bus.Subscribe(handler);
        bus.Publish(new ChatSentEvent("test"));

        count.Should().Be(2);
    }

    [Fact]
    public void Unsubscribe_NotSubscribed_ShouldNotThrow()
    {
        var bus = new EventBus();

        var act = () => bus.Unsubscribe<ChatSentEvent>(_ => { });
        act.Should().NotThrow();
    }

    [Fact]
    public void Unsubscribe_Subscribed_ShouldStopReceiving()
    {
        var bus = new EventBus();
        int count = 0;
        Action<ChatSentEvent> handler = _ => count++;

        bus.Subscribe(handler);
        bus.Publish(new ChatSentEvent("test1"));
        count.Should().Be(1);

        bus.Unsubscribe(handler);
        bus.Publish(new ChatSentEvent("test2"));
        count.Should().Be(1); // No change
    }

    // ──────────────── 异常处理边界 ────────────────

    [Fact]
    public void Publish_HandlerThrows_ShouldNotAffectOtherHandlers()
    {
        var bus = new EventBus();
        int callCount = 0;

        bus.Subscribe<ChatSentEvent>(_ => { throw new InvalidOperationException("boom"); });
        bus.Subscribe<ChatSentEvent>(_ => callCount++);

        // Should not throw - EventBus catches handler exceptions
        var act = () => bus.Publish(new ChatSentEvent("test"));
        act.Should().NotThrow();

        // Second handler should still be called
        callCount.Should().Be(1);
    }

    [Fact]
    public void Publish_MultipleHandlers_AllShouldBeCalled()
    {
        var bus = new EventBus();
        int count = 0;

        for (int i = 0; i < 100; i++)
        {
            bus.Subscribe<ChatSentEvent>(_ => count++);
        }

        bus.Publish(new ChatSentEvent("test"));

        count.Should().Be(100);
    }

    // ──────────────── 不同事件类型边界 ────────────────

    [Fact]
    public void Publish_DifferentTypes_ShouldNotCross()
    {
        var bus = new EventBus();
        string? chatMsg = null;
        string? petType = null;

        bus.Subscribe<ChatSentEvent>(e => chatMsg = e.Message);
        bus.Subscribe<PetInteractionEvent>(e => petType = e.Type);

        bus.Publish(new ChatSentEvent("chat"));

        chatMsg.Should().Be("chat");
        petType.Should().BeNull();
    }

    [Fact]
    public void Publish_MultipleEventTypes_ShouldDeliverCorrectly()
    {
        var bus = new EventBus();
        var received = new List<string>();

        bus.Subscribe<ChatSentEvent>(e => received.Add($"chat:{e.Message}"));
        bus.Subscribe<PetInteractionEvent>(e => received.Add($"pet:{e.Type}"));

        bus.Publish(new ChatSentEvent("hello"));
        bus.Publish(new PetInteractionEvent("click"));
        bus.Publish(new ChatSentEvent("world"));

        received.Should().HaveCount(3);
        received[0].Should().Be("chat:hello");
        received[1].Should().Be("pet:click");
        received[2].Should().Be("chat:world");
    }

    // ──────────────── 并发边界 ────────────────

    [Fact]
    public void Concurrent_SubscribeAndPublish_ShouldNotThrow()
    {
        var bus = new EventBus();
        int count = 0;

        var tasks = new List<Task>();
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(Task.Run(() =>
            {
                bus.Subscribe<ChatSentEvent>(_ => Interlocked.Increment(ref count));
                bus.Publish(new ChatSentEvent("test"));
            }));
        }

        Task.WaitAll(tasks.ToArray());

        count.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Concurrent_Publish_ShouldNotLoseEvents()
    {
        var bus = new EventBus();
        int count = 0;
        bus.Subscribe<ChatSentEvent>(_ => Interlocked.Increment(ref count));

        var tasks = new List<Task>();
        for (int i = 0; i < 100; i++)
        {
            tasks.Add(Task.Run(() => bus.Publish(new ChatSentEvent("test"))));
        }

        Task.WaitAll(tasks.ToArray());

        count.Should().Be(100);
    }

    // ──────────────── 边界事件数据 ────────────────

    [Fact]
    public void Publish_NullMessage_ShouldWork()
    {
        var bus = new EventBus();
        string? received = "not-null";

        bus.Subscribe<ChatSentEvent>(e => received = e.Message);
        bus.Publish(new ChatSentEvent(null!));

        received.Should().BeNull();
    }

    [Fact]
    public void Publish_EmptyMessage_ShouldWork()
    {
        var bus = new EventBus();
        string? received = null;

        bus.Subscribe<ChatSentEvent>(e => received = e.Message);
        bus.Publish(new ChatSentEvent(""));

        received.Should().BeEmpty();
    }

    [Fact]
    public void Publish_VeryLongMessage_ShouldWork()
    {
        var bus = new EventBus();
        string? received = null;
        var longMsg = new string('X', 100000);

        bus.Subscribe<ChatSentEvent>(e => received = e.Message);
        bus.Publish(new ChatSentEvent(longMsg));

        received.Should().Be(longMsg);
    }
}
