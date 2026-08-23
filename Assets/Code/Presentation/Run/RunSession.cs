using System;
using Code.Domain.Events;
using Code.Presentation.UI;
using Cysharp.Threading.Tasks;
using Framework.Domain.Contracts;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Run
{
    public sealed class RunSession : MonoBehaviour
    {
        [Inject] private IEventBus _eventBus = null!;
        [Inject] private TimerManager _timerManager = null!;

        public static bool IsCountingDown { get; private set; }

        private bool _countingDown;

        public void StartRun()
        {
            if (_countingDown || IsCountingDown)
            {
                return;
            }

            RunCountdownAsync().Forget();
        }

        private async UniTaskVoid RunCountdownAsync()
        {
            _countingDown = true;
            IsCountingDown = true;
            if (_timerManager != null) _timerManager.SetCountingDown(true);
            else TimerManager.Instance?.SetCountingDown(true);
            var hud = FindFirstObjectByType<RunHudView>();
            var gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null) gameManager.SetCountdownLock(true);
            try
            {
                if (hud != null) hud.ShowCountdown("3");
                await UniTask.Delay(TimeSpan.FromSeconds(0.8), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, destroyCancellationToken);
                if (hud != null) hud.ShowCountdown("2");
                await UniTask.Delay(TimeSpan.FromSeconds(0.8), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, destroyCancellationToken);
                if (hud != null) hud.ShowCountdown("1");
                await UniTask.Delay(TimeSpan.FromSeconds(0.8), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, destroyCancellationToken);
                if (hud != null) hud.ShowCountdown("RUN");
                await UniTask.Delay(TimeSpan.FromSeconds(0.5), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (hud != null) hud.HideCountdown();
                if (gameManager != null) gameManager.SetCountdownLock(false);
                if (_timerManager != null) _timerManager.SetCountingDown(false);
                else TimerManager.Instance?.SetCountingDown(false);
                _countingDown = false;
                IsCountingDown = false;
                _eventBus.Publish(new RunStarted());
            }
        }
    }
}
