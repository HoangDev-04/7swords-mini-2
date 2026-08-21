using System;
using System.Collections.Generic;
using UnityEngine;

namespace Framework.Infrastructure.Pooling
{
    public sealed class PoolService
    {
        private readonly Dictionary<GameObject, GameObjectPool> _pools = new();
        private readonly Dictionary<GameObject, GameObjectPool> _instanceToPool = new();

        public GameObject Get(GameObject prefab, Action<GameObject> onSpawn = null)
        {
            var pool = GetPool(prefab);
            var go = pool.Get();
            _instanceToPool[go] = pool;
            onSpawn?.Invoke(go);
            return go;
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Action<GameObject> onSpawn = null)
        {
            var pool = GetPool(prefab);
            var go = pool.Get(position, rotation);
            _instanceToPool[go] = pool;
            onSpawn?.Invoke(go);
            return go;
        }

        public void Prewarm(GameObject prefab, int count)
        {
            GetPool(prefab).Prewarm(count);
        }

        public void Release(GameObject go)
        {
            if (_instanceToPool.TryGetValue(go, out var pool))
            {
                pool.Release(go);
                _instanceToPool.Remove(go);
            }
        }

        private GameObjectPool GetPool(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new GameObjectPool(prefab);
                _pools[prefab] = pool;
            }

            return pool;
        }
    }
}
