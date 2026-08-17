using Cathei.BakingSheet;

namespace Framework.Editor.Data.Baking
{
    public interface ISheetAssetMaterializer
    {
        string ProviderId { get; }
        int Order { get; }

        SheetMaterializeResult Materialize(SheetContainerBase container, SheetBakeProfile profile);
    }
}
