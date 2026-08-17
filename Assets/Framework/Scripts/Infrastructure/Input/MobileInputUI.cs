using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Framework.Infrastructure.Input
{
    /// <summary>
    /// Builds runtime mobile on-screen controls (joystick + buttons) that feed existing
    /// actions through Input System's virtual device mechanism. The control paths default
    /// to gamepad bindings already present in typical action assets, so no action wiring
    /// is required - the virtual device is picked up automatically.
    /// </summary>
    public static class MobileInputUI
    {
        public const string DefaultStickPath = "<Gamepad>/leftStick";
        public const string DefaultJumpPath = "<Gamepad>/buttonSouth";

        public static GameObject Create(
            string stickPath = DefaultStickPath,
            string jumpPath = DefaultJumpPath)
        {
            var root = new GameObject("MobileControls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            EnsureEventSystem();

            CreateStick(root.transform, stickPath);
            CreateButton(root.transform, jumpPath, "JumpButton", new Vector2(-160f, 160f));

            return root;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        private static void CreateStick(Transform parent, string controlPath)
        {
            var go = new GameObject("MoveStick", typeof(RectTransform), typeof(Image), typeof(OnScreenStick));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(160f, 160f);
            rt.sizeDelta = new Vector2(220f, 220f);

            var image = go.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.35f);

            var stick = go.GetComponent<OnScreenStick>();
            stick.controlPath = controlPath;
        }

        private static void CreateButton(Transform parent, string controlPath, string name, Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(OnScreenButton));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(150f, 150f);

            var image = go.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.35f);

            var button = go.GetComponent<OnScreenButton>();
            button.controlPath = controlPath;
        }
    }
}
