using System;

namespace Framework.Data
{
    /// <summary>
    /// Marks a ScriptableObject type as the materialize target for a BakingSheet sheet.
    /// Framework.Editor copies row properties → serialized fields with the same name (case-insensitive).
    /// UnityEngine.Object refs and <see cref="SheetPreserveAttribute"/> fields are never overwritten.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class SheetBindAttribute : Attribute
    {
        public string SheetName { get; }
        public string Folder { get; set; } = string.Empty;
        public string FilePrefix { get; set; } = string.Empty;
        public int Order { get; set; }

        public SheetBindAttribute(string sheetName)
        {
            SheetName = sheetName ?? throw new ArgumentNullException(nameof(sheetName));
        }
    }
}
