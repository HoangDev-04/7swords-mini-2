using Loxodon.Framework.Observables;

namespace Code.Presentation.UI
{
    public sealed class RunHudViewModel : ObservableObject
    {
        private string _timeText = string.Empty;

        public string TimeText
        {
            get => _timeText;
            set => Set(ref _timeText, value);
        }
    }
}
