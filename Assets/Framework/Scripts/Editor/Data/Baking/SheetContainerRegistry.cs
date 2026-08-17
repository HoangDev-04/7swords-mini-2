using System;
using System.Collections.Generic;
using System.Linq;

namespace Framework.Editor.Data.Baking
{
    public static class SheetContainerRegistry
    {
        private static readonly Dictionary<string, ISheetContainerProvider> Providers =
            new Dictionary<string, ISheetContainerProvider>(StringComparer.OrdinalIgnoreCase);

        public static void Register(ISheetContainerProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            if (string.IsNullOrWhiteSpace(provider.Id))
            {
                throw new ArgumentException("Provider Id is required.", nameof(provider));
            }

            Providers[provider.Id] = provider;
        }

        public static void Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return;
            }

            Providers.Remove(id);
        }

        public static bool TryGet(string id, out ISheetContainerProvider provider)
        {
            return Providers.TryGetValue(id, out provider);
        }

        public static IReadOnlyList<ISheetContainerProvider> GetAll()
        {
            return Providers.Values.OrderBy(p => p.DisplayName).ToList();
        }

        public static ISheetContainerProvider GetDefaultOrNull()
        {
            return Providers.Count == 0
                ? null
                : Providers.Values.OrderBy(p => p.Id).First();
        }
    }
}
