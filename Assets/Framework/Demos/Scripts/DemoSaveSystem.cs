using Framework.Infrastructure.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace Framework.Presentation.Demos
{
    /// <summary>Demo ISaveService: Save/Load/Delete counter, persist qua persistentDataPath xuyên play sessions.</summary>
    public class DemoSaveSystem : MonoBehaviour
    {
        private const string SaveKey = "demo.count";

        private ES3SaveService _save;
        private int _count;
        private Text _statusText;

        private void Start()
        {
            _save = new ES3SaveService();
            _count = _save.Load(SaveKey, 0);

            Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
            DemoUiKit.CreateText(canvas.transform, "Save System (ES3)", new Vector2(0f, 300f), new Vector2(600f, 60f));
            _statusText = DemoUiKit.CreateText(canvas.transform, "", new Vector2(0f, 150f), new Vector2(900f, 120f));
            DemoUiKit.CreateButton(canvas.transform, "Save", new Vector2(-280f, -20f), SaveCount);
            DemoUiKit.CreateButton(canvas.transform, "Load", new Vector2(0f, -20f), LoadCount);
            DemoUiKit.CreateButton(canvas.transform, "Delete", new Vector2(280f, -20f), DeleteCount);

            RefreshStatus("Started. Loaded count = " + _count);
        }

        private void SaveCount()
        {
            _count++;
            _save.Save(SaveKey, _count);
            RefreshStatus("Saved count = " + _count);
        }

        private void LoadCount()
        {
            _count = _save.Load(SaveKey, 0);
            RefreshStatus("Loaded count = " + _count + " (exists: " + _save.Exists(SaveKey) + ")");
        }

        private void DeleteCount()
        {
            _save.Delete(SaveKey);
            _count = 0;
            RefreshStatus("Deleted. Exists: " + _save.Exists(SaveKey));
        }

        private void RefreshStatus(string message)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
            }
        }
    }
}
