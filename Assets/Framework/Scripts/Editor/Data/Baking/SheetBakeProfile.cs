using System.IO;
using Framework.Data;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    [CreateAssetMenu(
        fileName = SheetBakeConstants.ProfileAssetFileName,
        menuName = SheetBakeConstants.CreateProfileMenuName,
        order = 10)]
    public sealed class SheetBakeProfile : ScriptableObject
    {
        [Header("Provider")]
        [Tooltip("Must match [SheetContainer(\"id\")] on your SheetContainerBase type.")]
        public string providerId = SheetBakeConstants.DefaultProviderId;

        [Header("Source")]
        public SheetBakeSource source = SheetBakeSource.Csv;

        [Tooltip("Folder under project that contains .xlsx workbooks (tab name = sheet property).")]
        public string excelFolder = SheetBakeConstants.DefaultExcelFolder;

        [Tooltip("Folder under project that contains .csv files (file name = sheet property name).")]
        public string csvFolder = SheetBakeConstants.DefaultCsvFolder;

        [Tooltip("Google Spreadsheet document id (from the sheet URL).")]
        public string googleSpreadsheetId = string.Empty;

        [Tooltip("Project-relative path to service-account JSON. Never commit secrets.")]
        public string googleCredentialAssetPath = SheetBakeConstants.DefaultGoogleCredentialAssetPath;

        [Header("Primary output — your ScriptableObjects")]
        [Tooltip("Root folder for [SheetBind] / [SheetCatalogBind] assets.")]
        public string catalogRoot = SheetBakeConstants.DefaultCatalogRoot;

        [Tooltip("Run AttributeSheetMaterializer ([SheetBind] types → SO assets).")]
        public bool materializeCustomAssets = true;

        [Header("Optional intermediate exports")]
        [Tooltip("Also write BakingSheet's own SheetScriptableObject tree (usually OFF).")]
        public bool exportBakingSheetScriptableObjects;

        [Tooltip("Folder for BakingSheet SO export. Only used if exportBakingSheetScriptableObjects is on.")]
        public string bakingSheetSoFolder = string.Empty;

        [Tooltip("Also export JSON (debug / server).")]
        public bool exportJson;

        [Tooltip("Folder for JSON export. Only used if exportJson is on.")]
        public string jsonOutputFolder = string.Empty;

        [Header("Options")]
        public bool refreshAssetDatabase = true;
        public bool logSheetSummary = true;

        public string ResolveExcelAbsolutePath() => ToAbsolute(excelFolder);
        public string ResolveCsvAbsolutePath() => ToAbsolute(csvFolder);
        public string ResolveJsonAbsolutePath() => ToAbsolute(jsonOutputFolder);
        public string ResolveCredentialAbsolutePath() => ToAbsolute(googleCredentialAssetPath);
        public string ResolveBakingSheetSoFolder() => NormalizeAssetPath(bakingSheetSoFolder);
        public string ResolveJsonAssetFolder() => NormalizeAssetPath(jsonOutputFolder);
        public string ResolveCatalogRoot() => NormalizeAssetPath(catalogRoot);

        private static string NormalizeAssetPath(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return "Assets";
            }

            return assetPath.Replace('\\', '/').TrimEnd('/');
        }

        private static string ToAbsolute(string assetOrRelativePath)
        {
            var normalized = NormalizeAssetPath(assetOrRelativePath);
            if (normalized.StartsWith("Assets/", System.StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("Assets", System.StringComparison.OrdinalIgnoreCase))
            {
                var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
                return Path.GetFullPath(Path.Combine(projectRoot, normalized));
            }

            return Path.GetFullPath(normalized);
        }
    }
}
