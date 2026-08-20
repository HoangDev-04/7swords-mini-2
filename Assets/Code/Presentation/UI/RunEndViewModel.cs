using Framework.Domain.Contracts;
using Framework.Presentation.Mvvm;
using Loxodon.Framework.Commands;
using UnityEngine.SceneManagement;

namespace Code.Presentation.UI
{
    public sealed class RunEndViewModel : GameViewModelBase
    {
        private bool _isVisible;
        private string _title = string.Empty;

        public RunEndViewModel(IEventBus eventBus) : base(eventBus)
        {
            RestartCommand = new SimpleCommand(Restart);
        }

        public bool IsVisible
        {
            get => _isVisible;
            private set => Set(ref _isVisible, value);
        }

        public string Title
        {
            get => _title;
            private set => Set(ref _title, value);
        }

        public ICommand RestartCommand { get; }

        public void ShowWin()
        {
            Title = "YOU WIN";
            Show();
        }

        public void ShowLose()
        {
            Title = "YOU LOSE";
            Show();
        }

        private void Show()
        {
            if (IsVisible)
            {
                return;
            }

            IsVisible = true;
            UnityEngine.Time.timeScale = 0f;
        }

        private void Restart()
        {
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
