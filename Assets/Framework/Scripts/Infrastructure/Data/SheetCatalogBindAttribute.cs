using System;

namespace Framework.Data
{
    /// <summary>
    /// Marks a catalog ScriptableObject that holds a list of row assets for a sheet.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class SheetCatalogBindAttribute : Attribute
    {
        public string SheetName { get; }
        public string AssetPath { get; set; } = string.Empty;
        public string ListField { get; set; } = string.Empty;

        public int Order { get; set; }

        public SheetCatalogBindAttribute(string sheetName)
        {
            SheetName = sheetName ?? throw new ArgumentNullException(nameof(sheetName));
        }
    }
}
