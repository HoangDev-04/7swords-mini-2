using UnityEngine;
using UnityEngine.SceneManagement;

namespace Framework.Presentation.Demos
{
	/// <summary>Scene menu Hub: tự dựng UI và load các demo scenes.</summary>
	public class DemoHub : MonoBehaviour
	{
		private const string ListViewScene = "Demos_OSA_ListView";
		private const string GridViewScene = "Demos_OSA_GridView";
		private const string MasterAudioScene = "Demos_MasterAudio";
		private const string LocalizationScene = "Demos_Localization";
		private const string ObjectPoolScene = "Demos_ObjectPool";
		private const string SaveSystemScene = "Demos_SaveSystem";
		private const string InputScene = "Demos_Input";

		private void Start()
		{
			Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
			DemoUiKit.CreateText(canvas.transform, "Framework Demo Hub", new Vector2(0f, 300f), new Vector2(600f, 60f));
			DemoUiKit.CreateButton(canvas.transform, "OSA ListView (Loxodon MVVM)", new Vector2(0f, 150f), () => LoadScene(ListViewScene));
			DemoUiKit.CreateButton(canvas.transform, "OSA GridView (Loxodon MVVM)", new Vector2(0f, 50f), () => LoadScene(GridViewScene));
			DemoUiKit.CreateButton(canvas.transform, "Master Audio", new Vector2(0f, -50f), () => LoadScene(MasterAudioScene));
			DemoUiKit.CreateButton(canvas.transform, "Localization (CSV)", new Vector2(0f, -150f), () => LoadScene(LocalizationScene));
			DemoUiKit.CreateButton(canvas.transform, "Object Pool", new Vector2(0f, -250f), () => LoadScene(ObjectPoolScene));
			DemoUiKit.CreateButton(canvas.transform, "Save System (ES3)", new Vector2(0f, -350f), () => LoadScene(SaveSystemScene));
			DemoUiKit.CreateButton(canvas.transform, "Input Manager", new Vector2(0f, -450f), () => LoadScene(InputScene));
		}

		public void LoadScene(string sceneName) => SceneManager.LoadScene(sceneName);
	}
}
