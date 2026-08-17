using System;
using System.Collections.Generic;
using System.Linq;

namespace Framework.Editor.Data.Baking
{
    public static class SheetMaterializerRegistry
    {
        private static readonly List<ISheetAssetMaterializer> Materializers = new List<ISheetAssetMaterializer>();

        public static void Register(ISheetAssetMaterializer materializer)
        {
            if (materializer == null)
            {
                throw new ArgumentNullException(nameof(materializer));
            }

            Materializers.RemoveAll(m => m.GetType() == materializer.GetType());
            Materializers.Add(materializer);
        }

        public static void Unregister(Type materializerType)
        {
            Materializers.RemoveAll(m => m.GetType() == materializerType);
        }

        public static IReadOnlyList<ISheetAssetMaterializer> GetForProvider(string providerId)
        {
            return Materializers
                .Where(m =>
                    string.IsNullOrWhiteSpace(m.ProviderId) ||
                    string.Equals(m.ProviderId, providerId, StringComparison.OrdinalIgnoreCase))
                .OrderBy(m => m.Order)
                .ToList();
        }
    }
}
