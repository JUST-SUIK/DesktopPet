using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Core.Events;

/// <summary>
/// 事件总线实现
/// </summary>
public class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    private readonly object _lock = new();

    public void Publish<T>(T @event) where T : IEvent
    {
        List<Delegate>? handlers;
        lock (_lock)
        {
            if (!_handlers.TryGetValue(typeof(T), out handlers))
                return;
        }

        foreach (var handler in handlers.Cast<Action<T>>())
        {
            try
            {
                handler(@event);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EventBus handler error: {ex.Message}");
            }
        }
    }

    public void Subscribe<T>(Action<T> handler) where T : IEvent
    {
        lock (_lock)
        {
            if (!_handlers.ContainsKey(typeof(T)))
            {
                _handlers[typeof(T)] = new List<Delegate>();
            }
            _handlers[typeof(T)].Add(handler);
        }
    }

    public void Unsubscribe<T>(Action<T> handler) where T : IEvent
    {
        lock (_lock)
        {
            if (_handlers.TryGetValue(typeof(T), out var handlers))
            {
                handlers.Remove(handler);
            }
        }
    }
}
