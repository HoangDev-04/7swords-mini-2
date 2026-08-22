using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Code.Presentation.UI
{
    public static class ScreenFader
    {
        private const float DurationSeconds = 0.35f;

        public static async UniTask FadeOutIn(Func<UniTask> load)
        {
            var image = CreateOverlay();
            await Fade(image, 0f, 1f);
            await load();
            await Fade(image, 1f, 0f);
            UnityEngine.Object.Destroy(image.canvasRenderer.gameObject);
        }

        private static Image CreateOverlay()
        {
            var go = new GameObject("ScreenFader", typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            UnityEngine.Object.DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            return image;
        }

        private static async UniTask Fade(Image image, float from, float to)
        {
            float elapsed = 0f;
            while (elapsed < DurationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / DurationSeconds);
                image.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t));
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
            image.color = new Color(0f, 0f, 0f, to);
        }
    }
}
