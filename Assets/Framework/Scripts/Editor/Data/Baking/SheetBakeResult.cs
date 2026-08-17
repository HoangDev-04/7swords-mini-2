using System.Collections.Generic;

namespace Framework.Editor.Data.Baking
{
    public sealed class SheetBakeResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ProviderId { get; set; } = string.Empty;
        public SheetBakeSource Source { get; set; }
        public List<string> SheetSummaries { get; } = new List<string>();
        public List<string> MaterializeSummaries { get; } = new List<string>();
        public string CustomAssetSummary { get; set; } = string.Empty;
        public string BakingSheetSoFolder { get; set; } = string.Empty;
        public string JsonFolder { get; set; } = string.Empty;
    }
}
