using System;
using System.Reflection;
using Cathei.BakingSheet;
using Framework.Data;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor.Data.Baking
{
    /// <summary>
    /// Auto-registers sheet containers ([SheetContainer]) and the generic attribute materializer.
    /// Project.Editor registrars are not required.
    /// </summary>
    [InitializeOnLoad]
    public static class SheetBakeBootstrap
    {
        static SheetBakeBootstrap()
        {
            RegisterContainers();
            SheetMaterializerRegistry.Register(new AttributeSheetMaterializer());
        }

        private static void RegisterContainers()
        {
            foreach (var type in TypeCache.GetTypesWithAttribute<SheetContainerAttribute>())
            {
                if (type.IsAbstract || !typeof(SheetContainerBase).IsAssignableFrom(type))
                {
                    Debug.LogWarning(
                        $"{SheetBakeConstants.LogPrefix} [SheetContainer] on {type.Name} ignored " +
                        "(must be non-abstract SheetContainerBase).");
                    continue;
                }

                var attr = type.GetCustomAttribute<SheetContainerAttribute>();
                if (attr == null || string.IsNullOrWhiteSpace(attr.Id))
                {
                    continue;
                }

                try
                {
                    SheetContainerRegistry.Register(new TypedSheetContainerProvider(type, attr));
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }
    }
}
