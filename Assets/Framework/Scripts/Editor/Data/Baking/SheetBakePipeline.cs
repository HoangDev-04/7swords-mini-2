using System;
using System.IO;
using System.Threading.Tasks;
using Cathei.BakingSheet;
using Cathei.BakingSheet.Unity;
using Framework.Data;
using Microsoft.Extensions.Logging;
using UnityEditor;
using UnityEngine;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Framework.Editor.Data.Baking
{
    public static class SheetBakePipeline
    {
        public static SheetBakeResult Bake(SheetBakeProfile profile)
        {
            if (profile == null)
            {
                return Fail("SheetBakeProfile is null.");
            }

            try
            {
                return BakeAsync(profile).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return Fail($"Bake threw: {ex.Message}");
            }
        }

        public static async Task<SheetBakeResult> BakeAsync(SheetBakeProfile profile)
        {
            if (profile == null)
            {
                return Fail("SheetBakeProfile is null.");
            }

            if (!SheetContainerRegistry.TryGet(profile.providerId, out var provider))
            {
                return Fail(
                    $"No ISheetContainerProvider registered for id '{profile.providerId}'. " +
                    "Add [SheetContainer(\"id\")] on your SheetContainerBase type.");
            }

            ILogger logger = UnityLogger.Default;
            var container = provider.CreateContainer(logger);
            if (container == null)
            {
                return Fail($"Provider '{provider.Id}' returned a null container.");
            }

            var importer = CreateImporter(profile, out var importerError);
            if (importer == null)
            {
                return Fail(importerError);
            }

            var bakeOk = await container.Bake(importer);
            if (!bakeOk)
            {
                return Fail(
                    $"Bake import failed for provider '{provider.Id}' from {profile.source}. " +
                    "Check Console for BakingSheet errors (missing sheets, bad columns, duplicate Ids).");
            }

            var result = new SheetBakeResult
            {
                Success = true,
                ProviderId = provider.Id,
                Source = profile.source,
                Message = "Bake succeeded.",
            };

            if (profile.logSheetSummary)
            {
                CollectSummaries(container, result);
            }

            // Primary: map rows into team-designed ScriptableObjects.
            if (profile.materializeCustomAssets)
            {
                var materializers = SheetMaterializerRegistry.GetForProvider(provider.Id);
                if (materializers.Count == 0)
                {
                    return Fail(
                        $"materializeCustomAssets is ON but no ISheetAssetMaterializer is registered " +
                        $"for provider '{provider.Id}'. Framework registers AttributeSheetMaterializer " +
                        "via SheetBakeBootstrap; check compile errors.");
                }

                var created = 0;
                var updated = 0;
                var orphans = 0;

                foreach (var materializer in materializers)
                {
                    var mat = materializer.Materialize(container, profile);
                    if (!mat.Success)
                    {
                        return Fail($"Materialize failed ({materializer.GetType().Name}): {mat.Message}");
                    }

                    created += mat.CreatedCount;
                    updated += mat.UpdatedCount;
                    orphans += mat.RemovedOrphanCount;
                    result.MaterializeSummaries.Add(mat.Message);
                    Debug.Log(
                        $"{SheetBakeConstants.LogPrefix} Materialize {materializer.GetType().Name}: {mat.Message}");
                }

                result.CustomAssetSummary =
                    $"custom SO: created={created} updated={updated} orphansRemoved={orphans}";
                result.Message = "Bake + materialize succeeded.";
            }

            // Optional: BakingSheet native SO tree (usually off when using custom SO).
            if (profile.exportBakingSheetScriptableObjects)
            {
                var soFolder = profile.ResolveBakingSheetSoFolder();
                EnsureAssetFolder(soFolder);
                var soExporter = new ScriptableObjectSheetExporter(soFolder);
                var soOk = await container.Store(soExporter);
                if (!soOk)
                {
                    return Fail("BakingSheet ScriptableObject export failed. See Console.");
                }

                result.BakingSheetSoFolder = soFolder;
            }

            if (profile.exportJson)
            {
                var jsonAbs = profile.ResolveJsonAbsolutePath();
                Directory.CreateDirectory(jsonAbs);
                var jsonExporter = new JsonSheetConverter(jsonAbs);
                var jsonOk = await container.Store(jsonExporter);
                if (!jsonOk)
                {
                    return Fail("JSON export failed. See Console.");
                }

                result.JsonFolder = profile.ResolveJsonAssetFolder();
            }

            if (profile.refreshAssetDatabase)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            if (profile.logSheetSummary)
            {
                foreach (var line in result.SheetSummaries)
                {
                    Debug.Log($"{SheetBakeConstants.LogPrefix} {line}");
                }
            }

            Debug.Log(
                $"{SheetBakeConstants.LogPrefix} OK provider={provider.Id} source={profile.source} " +
                $"materialize={profile.materializeCustomAssets} " +
                $"bakingSheetSo={result.BakingSheetSoFolder} json={result.JsonFolder} " +
                $"{result.CustomAssetSummary}");

            return result;
        }

        public static SheetBakeResult BakeDefaultProfile(string providerId = null)
        {
            var provider = string.IsNullOrWhiteSpace(providerId)
                ? SheetContainerRegistry.GetDefaultOrNull()
                : SheetContainerRegistry.TryGet(providerId, out var p) ? p : null;

            if (provider == null)
            {
                return Fail("No sheet container provider registered.");
            }

            var profile = AssetDatabase.LoadAssetAtPath<SheetBakeProfile>(provider.DefaultProfileAssetPath);
            if (profile == null)
            {
                return Fail(
                    $"Missing profile at '{provider.DefaultProfileAssetPath}'. " +
                    "Use Framework → Data → Create Default Bake Profile, or assign one.");
            }

            return Bake(profile);
        }

        private static ISheetImporter CreateImporter(SheetBakeProfile profile, out string error)
        {
            error = null;

            switch (profile.source)
            {
                case SheetBakeSource.Excel:
                {
                    var path = profile.ResolveExcelAbsolutePath();
                    if (!Directory.Exists(path))
                    {
                        error = $"Excel folder not found: {path}";
                        return null;
                    }

                    return new ExcelSheetConverter(path);
                }
                case SheetBakeSource.Csv:
                {
                    var path = profile.ResolveCsvAbsolutePath();
                    if (!Directory.Exists(path))
                    {
                        error = $"CSV folder not found: {path}";
                        return null;
                    }

                    return new CsvSheetConverter(path);
                }
                case SheetBakeSource.Google:
                {
                    if (string.IsNullOrWhiteSpace(profile.googleSpreadsheetId))
                    {
                        error = "Google spreadsheet id is empty on the bake profile.";
                        return null;
                    }

                    var credPath = profile.ResolveCredentialAbsolutePath();
                    if (!File.Exists(credPath))
                    {
                        error =
                            $"Google credential JSON not found: {credPath}.\n" +
                            "1) Create a Google Cloud service account + JSON key.\n" +
                            "2) Save it as google-service-account.json under Content/Source/Secrets/ (gitignored).\n" +
                            "3) Share the spreadsheet with the service account client_email (Viewer).\n" +
                            "4) Profile: source=Google, googleSpreadsheetId set, googleCredentialAssetPath points to that JSON.\n" +
                            "See Assets/_Project/Content/Source/Secrets/README.txt";
                        return null;
                    }

                    var credentialJson = File.ReadAllText(credPath);
                    return new GoogleSheetConverter(profile.googleSpreadsheetId.Trim(), credentialJson);
                }
                default:
                    error = $"Unsupported source: {profile.source}";
                    return null;
            }
        }

        private static void CollectSummaries(SheetContainerBase container, SheetBakeResult result)
        {
            foreach (var pair in container.GetSheetProperties())
            {
                var sheet = pair.Value.GetValue(container) as ISheet;
                var count = sheet?.Count ?? 0;
                result.SheetSummaries.Add($"{pair.Key}: {count} row(s)");
            }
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

        private static SheetBakeResult Fail(string message)
        {
            Debug.LogError($"{SheetBakeConstants.LogPrefix} {message}");
            return new SheetBakeResult
            {
                Success = false,
                Message = message,
            };
        }
    }
}
