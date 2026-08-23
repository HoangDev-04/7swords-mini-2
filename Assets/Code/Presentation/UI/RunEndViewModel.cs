using Code.Presentation.Run;
using Cysharp.Threading.Tasks;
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

        public void ResetForRestart()
        {
            IsVisible = false;
            Title = string.Empty;
        }

        private void Show()
        {
            if (IsVisible)
            {
                return;
            }

            ShowAfterDelay().Forget();
        }

        private async Cysharp.Threading.Tasks.UniTaskVoid ShowAfterDelay()
        {
            await Cysharp.Threading.Tasks.UniTask.Delay(
                System.TimeSpan.FromSeconds(Code.Application.Constants.END_DELAY_SECONDS),
                Cysharp.Threading.Tasks.DelayType.UnscaledDeltaTime);

            IsVisible = true;
        }

        private void Restart()
        {
            var gameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gameManager != null)
            {
                ResetForRestart();
                ScreenFader.FadeOutIn(() =>
                {
                    gameManager.Restart();
                    return UniTask.CompletedTask;
                }).Forget();
                return;
            }

            int sceneIndex = SceneManager.GetActiveScene().buildIndex;
            ScreenFader.FadeOutIn(() => SceneManager.LoadSceneAsync(sceneIndex).ToUniTask()).Forget();
        }
    }
}
