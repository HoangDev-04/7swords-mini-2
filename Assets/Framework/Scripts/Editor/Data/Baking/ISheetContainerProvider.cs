using System;
using Cathei.BakingSheet;
using Microsoft.Extensions.Logging;

namespace Framework.Editor.Data.Baking
{
    public interface ISheetContainerProvider
    {
        string Id { get; }
        string DisplayName { get; }
        string DefaultProfileAssetPath { get; }
        SheetContainerBase CreateContainer(ILogger logger);
    }
}
