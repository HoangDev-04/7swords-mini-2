using System;
using Loxodon.Log;
using Loxodon.Log.NLogger;
using UnityEngine;

namespace Framework.Infrastructure.Logging
{
    public static class GameLogging
    {
        private static bool _registered;

        public static void Initialize(string resourcesConfigName = "nlog")
        {
            if (_registered)
            {
                return;
            }

            try
            {
                var name = string.IsNullOrWhiteSpace(resourcesConfigName) ? "nlog" : resourcesConfigName;
                LogManager.Registry(NLogFactory.LoadInResources(name));
                _registered = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Logging] Registry skipped: {ex.Message}");
                _registered = true;
            }
        }

        public static void Shutdown()
        {
            try
            {
                NLogFactory.Shutdown();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Logging] Shutdown: {ex.Message}");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _registered = false;
        }
    }
}
