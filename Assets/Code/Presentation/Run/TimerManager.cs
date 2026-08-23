using System;
using UnityEngine;

namespace Code.Presentation.Run
{
    public sealed class TimerManager
    {
        public static TimerManager Instance { get; private set; } = null!;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetTimeScaleStatic()
        {
            Time.timeScale = 1f;
        }

        public TimerManager()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        public bool IsPaused { get; private set; }
        public bool IsEnded { get; private set; }
        public bool IsCountingDown { get; private set; }

        public float DeltaTime => (IsPaused || IsEnded || IsCountingDown) ? 0f : Time.deltaTime;

        public void SetCountingDown(bool value)
        {
            IsCountingDown = value;
        }
        public float UnscaledDelta => Time.unscaledDeltaTime;

        public event Action<bool> PausedChanged;

        public void Pause()
        {
            if (IsPaused || IsEnded)
            {
                return;
            }

            IsPaused = true;
            PausedChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            PausedChanged?.Invoke(false);
        }

        public void EndRun()
        {
            if (IsEnded)
            {
                return;
            }

            IsEnded = true;
            // If paused when run ends, clear pause but keep Ended frozen
            if (IsPaused)
            {
                IsPaused = false;
                PausedChanged?.Invoke(false);
            }
        }

        public void ResetRun()
        {
            IsPaused = false;
            IsEnded = false;
            Time.timeScale = 1f;
        }
    }
}
