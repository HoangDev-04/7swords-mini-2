using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Framework.Presentation.Demos
{
	/// <summary>Helper dựng UI demo lúc runtime (không cần author Canvas trong scene).</summary>
	public static class DemoUiKit
	{
		public static Canvas EnsureCanvas(string name)
		{
			var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			var canvas = canvasGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;

			var scaler = canvasGo.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);

			EnsureEventSystem();
			return canvas;
		}

		public static void EnsureEventSystem()
		{
			if (Object.FindObjectOfType<EventSystem>() != null)
				return;
			new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
		}

		public static Button CreateButton(Transform parent, string label, Vector2 anchoredPos, UnityAction onClick)
		{
			var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
			go.transform.SetParent(parent, false);
			var rt = (RectTransform)go.transform;
			rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = anchoredPos;
			rt.sizeDelta = new Vector2(260f, 64f);

			var image = go.GetComponent<Image>();
			image.color = new Color(0.85f, 0.85f, 0.85f);

			var button = go.GetComponent<Button>();
			button.targetGraphic = image;
			button.onClick.AddListener(onClick);

			var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
			labelGo.transform.SetParent(go.transform, false);
			var labelRt = (RectTransform)labelGo.transform;
			labelRt.anchorMin = Vector2.zero;
			labelRt.anchorMax = Vector2.one;
			labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;

			var text = labelGo.GetComponent<Text>();
			text.text = label;
			text.alignment = TextAnchor.MiddleCenter;
			text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			text.fontSize = 26;
			text.color = Color.black;
			return button;
		}

		public static Text CreateText(Transform parent, string content, Vector2 anchoredPos, Vector2 sizeDelta)
		{
			var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
			go.transform.SetParent(parent, false);
			var rt = (RectTransform)go.transform;
			rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = anchoredPos;
			rt.sizeDelta = sizeDelta;

			var text = go.GetComponent<Text>();
			text.text = content;
			text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			text.fontSize = 32;
			text.color = Color.white;
			text.alignment = TextAnchor.MiddleLeft;
			return text;
		}
	}
}
