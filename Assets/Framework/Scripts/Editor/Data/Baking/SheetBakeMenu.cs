using System.IO;
using Framework.Data;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    public static class SheetBakeMenu
    {
        [MenuItem(SheetBakeConstants.MenuRoot + "Bake Sheets (Default Profile)", priority = 10)]
        public static void BakeDefault()
        {
            var result = SheetBakePipeline.BakeDefaultProfile();
            ShowResultDialog(result);
        }

        [MenuItem(SheetBakeConstants.MenuRoot + "Bake Sheets From Selected Profile", priority = 11)]
        public static void BakeSelectedProfile()
        {
            var profile = Selection.activeObject as SheetBakeProfile;
            if (profile == null)
            {
                Debug.LogError(
                    $"{SheetBakeConstants.LogPrefix} Select a SheetBakeProfile asset in the Project window first.");
                return;
            }

            var result = SheetBakePipeline.Bake(profile);
            ShowResultDialog(result);
        }

        [MenuItem(SheetBakeConstants.MenuRoot + "Bake Sheets From Selected Profile", validate = true)]
        private static bool BakeSelectedProfileValidate()
        {
            return Selection.activeObject is SheetBakeProfile;
        }

        [MenuItem(SheetBakeConstants.MenuRoot + "Create Default Bake Profile", priority = 30)]
        public static void CreateDefaultProfile()
        {
            var provider = SheetContainerRegistry.GetDefaultOrNull();
            var assetPath = provider?.DefaultProfileAssetPath
                            ?? SheetBakeConstants.DefaultProfileAssetPath;

            EnsureParentFolders(assetPath);

            var existing = AssetDatabase.LoadAssetAtPath<SheetBakeProfile>(assetPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                Debug.Log($"{SheetBakeConstants.LogPrefix} Profile already exists: {assetPath}");
                return;
            }

            var profile = ScriptableObject.CreateInstance<SheetBakeProfile>();
            if (provider != null)
            {
                profile.providerId = provider.Id;
            }
            else
            {
                profile.providerId = SheetBakeConstants.DefaultProviderId;
            }

            AssetDatabase.CreateAsset(profile, assetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
            Debug.Log($"{SheetBakeConstants.LogPrefix} Created profile at {assetPath}");
        }

        [MenuItem(SheetBakeConstants.MenuRoot + "List Registered Sheet Providers", priority = 50)]
        public static void ListProviders()
        {
            var all = SheetContainerRegistry.GetAll();
            if (all.Count == 0)
            {
                Debug.LogWarning(
                    $"{SheetBakeConstants.LogPrefix} No providers registered. " +
                    "Add [SheetContainer(\"id\")] on a SheetContainerBase type in Project.");
                return;
            }

            foreach (var p in all)
            {
                Debug.Log(
                    $"{SheetBakeConstants.LogPrefix} Provider id={p.Id} name={p.DisplayName} " +
                    $"profile={p.DefaultProfileAssetPath}");
            }
        }

        [MenuItem(SheetBakeConstants.MenuRoot + "Seed Sample Crop CSV + Profile", priority = 40)]
        public static void SeedSampleCropCsvAndProfile()
        {
            var csvFolder = SheetBakeConstants.DefaultCsvFolder;
            var excelFolder = SheetBakeConstants.DefaultExcelFolder;
            var profilePath = SheetBakeConstants.DefaultProfileAssetPath;
            var csvPath = csvFolder + "/Crops.csv";
            var catalogRoot = SheetBakeConstants.DefaultCatalogRoot;

            EnsureAssetFolder(csvFolder);
            EnsureAssetFolder(excelFolder);
            EnsureAssetFolder(catalogRoot);
            EnsureAssetFolder(catalogRoot + "/Crops");
            EnsureAssetFolder(SheetBakeConstants.DefaultSourceRoot);

            var absCsv = ToAbsolute(csvPath);
            if (!File.Exists(absCsv))
            {
                var csv =
                    "Id,Code,DisplayName,GrowDays,SellPrice,SeedCost\n" +
                    "wheat,wheat,Wheat,4,12,5\n" +
                    "tomato,tomato,Tomato,6,22,8\n" +
                    "pepper,pepper,Pepper,5,18,7\n" +
                    "moonbloom,moonbloom,Moonbloom,7,40,15\n";
                File.WriteAllText(absCsv, csv);
                Debug.Log($"{SheetBakeConstants.LogPrefix} Wrote sample {csvPath}");
            }

            var profile = AssetDatabase.LoadAssetAtPath<SheetBakeProfile>(profilePath);
            if (profile == null)
            {
                EnsureParentFolders(profilePath);
                profile = ScriptableObject.CreateInstance<SheetBakeProfile>();
                profile.providerId = SheetBakeConstants.DefaultProviderId;
                profile.source = SheetBakeSource.Csv;
                profile.csvFolder = csvFolder;
                profile.excelFolder = excelFolder;
                profile.catalogRoot = catalogRoot;
                profile.materializeCustomAssets = true;
                profile.exportBakingSheetScriptableObjects = false;
                profile.exportJson = false;
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            else
            {
                profile.materializeCustomAssets = true;
                profile.exportBakingSheetScriptableObjects = false;
                if (string.IsNullOrWhiteSpace(profile.catalogRoot))
                {
                    profile.catalogRoot = catalogRoot;
                }

                EditorUtility.SetDirty(profile);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
            Debug.Log(
                $"{SheetBakeConstants.LogPrefix} Sample ready. Run Framework → Data → Bake Sheets (Default Profile). " +
                "SO types need [SheetBind]/SheetCatalogBind] / container needs [SheetContainer].");
        }

        private static string ToAbsolute(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            assetFolder = assetFolder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(assetFolder))
            {
                return;
            }

            var parts = assetFolder.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void ShowResultDialog(SheetBakeResult result)
        {
            if (result == null)
            {
                return;
            }

            // Prefer Console over modal dialogs (dialogs block automation / MCP).
            if (result.Success)
            {
                var detail = string.Join(" | ", result.SheetSummaries);
                if (result.MaterializeSummaries.Count > 0)
                {
                    detail += " | " + string.Join(" | ", result.MaterializeSummaries);
                }

                Debug.Log($"{SheetBakeConstants.LogPrefix} {result.Message} — {detail}");
            }
            else
            {
                Debug.LogError($"{SheetBakeConstants.LogPrefix} FAILED: {result.Message}");
            }
        }

        private static void EnsureParentFolders(string assetPath)
        {
            var dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir))
            {
                return;
            }

            var parts = dir.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
