using Framework.Data;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    [CustomEditor(typeof(SheetBakeProfile))]
    public sealed class SheetBakeProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(8);
            var profile = (SheetBakeProfile)target;

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Bake Now", GUILayout.Height(32)))
                {
                    var result = SheetBakePipeline.Bake(profile);
                    if (!result.Success)
                    {
                        Debug.LogError($"{SheetBakeConstants.LogPrefix} FAILED: {result.Message}");
                    }
                    else
                    {
                        var body = result.Message + " | " + string.Join(" | ", result.SheetSummaries);
                        if (result.MaterializeSummaries.Count > 0)
                        {
                            body += " | " + string.Join(" | ", result.MaterializeSummaries);
                        }

                        Debug.Log($"{SheetBakeConstants.LogPrefix} {body}");
                    }
                }
            }

            EditorGUILayout.HelpBox(
                "Primary output: materializeCustomAssets → your team ScriptableObjects (via ISheetAssetMaterializer).\n" +
                "Optional: BakingSheet SO tree / JSON for debug.\n" +
                "Provider Id must match a registered ISheetContainerProvider.\n" +
                "Excel: tab name = sheet property. CSV: file name = sheet property.",
                MessageType.Info);
        }
    }
}
