using Loxodon.Framework.Localizations;
using Loxodon.Framework.Views.TextMeshPro;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Framework.Presentation.Demos
{
	/// <summary>Demo localization CSV: dựng UI runtime (DemoUiKit + TMP addon), đổi ngôn ngữ EN/VI.</summary>
	public class DemoLocalization : MonoBehaviour
	{
		private static readonly CsvAddressableDataProvider CsvProvider =
			new CsvAddressableDataProvider("localization", new CsvDocumentParser());

		private FormattableTextMeshProUGUI titleText;
		private FormattableTextMeshProUGUI helloText;
		private FormattableTextMeshProUGUI scoreText;

		private async void Start()
		{
			Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
			titleText = CreateFormattableText(canvas.transform, new Vector2(0f, 300f), new Vector2(600f, 60f));
			helloText = CreateFormattableText(canvas.transform, new Vector2(0f, 180f), new Vector2(600f, 60f));
			scoreText = CreateFormattableText(canvas.transform, new Vector2(0f, 100f), new Vector2(600f, 60f));
			DemoUiKit.CreateButton(canvas.transform, "English", new Vector2(0f, -20f), () => SetLanguage("en-US"));
			DemoUiKit.CreateButton(canvas.transform, "Tiếng Việt", new Vector2(0f, -100f), () => SetLanguage("vi-VN"));

			await Localization.Current.AddDataProvider(CsvProvider);
			await SetLanguage("en-US");
		}

		private static FormattableTextMeshProUGUI CreateFormattableText(Transform parent, Vector2 anchoredPos, Vector2 sizeDelta)
		{
			var go = new GameObject("TMPText", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormattableTextMeshProUGUI));
			go.transform.SetParent(parent, false);
			var rt = (RectTransform)go.transform;
			rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = anchoredPos;
			rt.sizeDelta = sizeDelta;

			var text = go.GetComponent<FormattableTextMeshProUGUI>();
			text.fontSize = 36;
			text.color = Color.white;
			text.alignment = TextAlignmentOptions.MidlineLeft;
			return text;
		}

		private async Task SetLanguage(string culture)
		{
			Localization.Current.CultureInfo = new CultureInfo(culture);
			await Localization.Current.Refresh();

			titleText.Format = Localization.Current.GetText("ui.title");
			titleText.SetAllDirty();

			helloText.Format = Localization.Current.GetText("game.hello");
			helloText.AsParameters<string>().Parameter1 = "Player";

			scoreText.Format = Localization.Current.GetText("game.score");
			scoreText.AsParameters<int>().Parameter1 = 100;
		}
	}
}
