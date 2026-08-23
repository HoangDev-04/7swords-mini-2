using Framework.Domain.Events;

namespace Code.Domain.Events
{
    public readonly struct PauseStateChanged : IGameEvent
    {
        public readonly bool IsPaused;

        public PauseStateChanged(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }
}
