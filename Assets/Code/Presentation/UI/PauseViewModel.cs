using Code.Domain.Events;
using Framework.Domain.Contracts;
using Framework.Presentation.Mvvm;
using Loxodon.Framework.Commands;

namespace Code.Presentation.UI
{
    public sealed class PauseViewModel : GameViewModelBase
    {
        private bool _isVisible;

        public PauseViewModel(IEventBus eventBus) : base(eventBus)
        {
            Subscribe<PauseStateChanged>(e => IsVisible = e.IsPaused);
            ResumeCommand = new SimpleCommand(RequestToggle);
        }

        public bool IsVisible
        {
            get => _isVisible;
            private set => Set(ref _isVisible, value);
        }

        public ICommand ResumeCommand { get; }

        public void RequestToggle()
        {
            EventBus.Publish(new PauseToggledRequested());
        }
    }
}
