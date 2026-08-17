using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor
{
    /// <summary>
    /// One-click setup for a fresh clone of this project. Core GameKit / Master Audio
    /// only configure the build target group that was active at install time, so a new
    /// clone ends up with defines missing on every other platform. This syncs the
    /// asset-required scripting defines across ALL groups and reports missing dependencies.
    /// </summary>
    public static class FrameworkSetup
    {
        public static readonly string[] RequiredDefines =
        {
            "ODIN_INSPECTOR", "ODIN_INSPECTOR_3", "ODIN_INSPECTOR_3_1", "ODIN_INSPECTOR_3_2", "ODIN_INSPECTOR_3_3",
            "PHY2D_ENABLED", "PHY3D_ENABLED", "ADDRESSABLES_ENABLED", "MASTERAUDIO_ENABLED"
        };

        private const string MasterAudioFolder = "Assets/Plugins/DarkTonic/MasterAudio";
        private const string AddressablesTypeName = "UnityEngine.AddressableAssets.Addressables, Unity.Addressables";

        [MenuItem("Tools/Framework/Rename Product")]
        public static void RenameProduct()
        {
            var window = EditorWindow.GetWindow<RenameProductWindow>(true, "Rename Product");
            window._productName = PlayerSettings.productName;
        }

        [MenuItem("Tools/Framework/Setup")]
        public static void Setup()
        {
            var synced = 0;
            foreach (BuildTargetGroup group in Enum.GetValues(typeof(BuildTargetGroup)))
            {
                try
                {
                    var current = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
                    var merged = MergeDefines(current, RequiredDefines);
                    if (merged != current)
                    {
                        PlayerSettings.SetScriptingDefineSymbolsForGroup(group, merged);
                        synced++;
                    }
                }
                catch (ArgumentException)
                {
                    // obsolete/unknown groups throw on read — nothing to configure there
                }
            }

            var hasMasterAudio = AssetDatabase.IsValidFolder(MasterAudioFolder);
            var hasAddressables = Type.GetType(AddressablesTypeName) != null;

            Debug.Log($"[Framework/Setup] Synced defines on {synced} group(s). " +
                      $"Master Audio: {(hasMasterAudio ? "OK" : "MISSING")}, " +
                      $"Addressables: {(hasAddressables ? "OK" : "MISSING")}");

            if (!hasMasterAudio)
            {
                Debug.LogWarning(
                    $"[Framework/Setup] {MasterAudioFolder} not found - remove MASTERAUDIO_ENABLED " +
                    $"from {nameof(RequiredDefines)} if Master Audio will not be installed.");
            }

            if (!hasAddressables)
            {
                Debug.LogWarning(
                    "[Framework/Setup] Addressables package not found - remove ADDRESSABLES_ENABLED " +
                    $"from {nameof(RequiredDefines)} if it will not be installed.");
            }
        }

        public static string MergeDefines(string current, IEnumerable<string> required)
        {
            var symbols = current.Split(';').Where(s => !string.IsNullOrEmpty(s)).ToList();
            foreach (var define in required)
            {
                if (!symbols.Contains(define))
                {
                    symbols.Add(define);
                }
            }

            return string.Join(";", symbols);
        }

        private sealed class RenameProductWindow : EditorWindow
        {
            public string _productName = "";

            private void OnGUI()
            {
                GUILayout.Label("New product name:");
                _productName = EditorGUILayout.TextField(_productName);

                var valid = !string.IsNullOrWhiteSpace(_productName);
                if (!valid)
                {
                    EditorGUILayout.HelpBox("Name cannot be empty.", MessageType.Error);
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Apply") && valid)
                {
                    var name = _productName.Trim();
                    PlayerSettings.productName = name;
                    Debug.Log($"[Framework/Setup] Product name set to '{name}'");
                    Close();
                }

                if (GUILayout.Button("Cancel"))
                {
                    Close();
                }

                GUILayout.EndHorizontal();
            }
        }
    }
}
