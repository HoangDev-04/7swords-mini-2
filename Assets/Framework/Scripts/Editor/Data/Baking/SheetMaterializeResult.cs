using System.Collections.Generic;

namespace Framework.Editor.Data.Baking
{
    public sealed class SheetMaterializeResult
    {
        public bool Success { get; set; } = true;
        public string Message { get; set; } = string.Empty;
        public int CreatedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int RemovedOrphanCount { get; set; }
        public List<string> AssetPaths { get; } = new List<string>();

        public static SheetMaterializeResult Ok(string message = "Materialize succeeded.")
        {
            return new SheetMaterializeResult { Success = true, Message = message };
        }

        public static SheetMaterializeResult Fail(string message)
        {
            return new SheetMaterializeResult { Success = false, Message = message };
        }
    }
}
