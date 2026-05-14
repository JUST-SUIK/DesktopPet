namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// 事件总线接口 - 模块间通信
/// </summary>
public interface IEventBus
{
    void Publish<T>(T @event) where T : IEvent;
    void Subscribe<T>(Action<T> handler) where T : IEvent;
    void Unsubscribe<T>(Action<T> handler) where T : IEvent;
}
