using System;
using Framework.Data;

namespace Framework.Data
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class SheetContainerAttribute : Attribute
    {
        public string Id { get; }

        public string DisplayName { get; set; } = string.Empty;

        public string DefaultProfileAssetPath { get; set; } =
            SheetBakeConstants.DefaultProfileAssetPath;

        public SheetContainerAttribute(string id)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
        }
    }
}
