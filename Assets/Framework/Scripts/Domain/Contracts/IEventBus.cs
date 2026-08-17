using System;
using Framework.Domain.Events;

namespace Framework.Domain.Contracts
{
    public interface IEventBus
    {
        void Publish<TEvent>(TEvent gameEvent) where TEvent : struct, IGameEvent;

        IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent;
    }
}
