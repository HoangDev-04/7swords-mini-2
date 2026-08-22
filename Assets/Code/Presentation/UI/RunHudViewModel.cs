using Code.Domain.Events;
using Framework.Domain.Contracts;
using Framework.Presentation.Mvvm;

namespace Code.Presentation.UI
{
    public sealed class RunHudViewModel : GameViewModelBase
    {
        private string _timeText = string.Empty;
        private string _soldierText = string.Empty;

        public RunHudViewModel(IEventBus eventBus) : base(eventBus)
        {
            Subscribe<TroopCountChanged>(e => SoldierText = "Soldiers: " + e.Count);
        }

        public string TimeText
        {
            get => _timeText;
            set => Set(ref _timeText, value);
        }

        public string SoldierText
        {
            get => _soldierText;
            set => Set(ref _soldierText, value);
        }
    }
}
