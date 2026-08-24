using System;

namespace Framework.Data
{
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
