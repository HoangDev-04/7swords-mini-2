using System;
using Cathei.BakingSheet;
using Framework.Data;
using Microsoft.Extensions.Logging;

namespace Framework.Editor.Data.Baking
{
    public sealed class TypedSheetContainerProvider : ISheetContainerProvider
    {
        private readonly Type _containerType;
        private readonly SheetContainerAttribute _attribute;

        public TypedSheetContainerProvider(Type containerType, SheetContainerAttribute attribute)
        {
            _containerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
            _attribute = attribute ?? throw new ArgumentNullException(nameof(attribute));

            if (!typeof(SheetContainerBase).IsAssignableFrom(containerType))
            {
                throw new ArgumentException(
                    $"{containerType.Name} must inherit SheetContainerBase.",
                    nameof(containerType));
            }
        }

        public string Id => _attribute.Id;

        public string DisplayName =>
            string.IsNullOrWhiteSpace(_attribute.DisplayName)
                ? _containerType.Name
                : _attribute.DisplayName;

        public string DefaultProfileAssetPath => _attribute.DefaultProfileAssetPath;

        public SheetContainerBase CreateContainer(ILogger logger)
        {
            return (SheetContainerBase)Activator.CreateInstance(_containerType, logger);
        }
    }
}
