using Framework.Domain.Events;

namespace Code.Domain.Events
{
    public readonly struct TroopCountChanged : IGameEvent
    {
        public readonly int Count;

        public TroopCountChanged(int count)
        {
            Count = count;
        }
    }
}
