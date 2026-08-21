using System;
using UnityEngine;
using UnityEngine.Pool;

namespace Framework.Infrastructure.Pooling
{
    /// <summary>Pool GameObject: instantiate một lần, tái dùng qua Get/Release thay vì Destroy.</summary>
    public sealed class GameObjectPool : IDisposable
    {
        private readonly ObjectPool<GameObject> _pool;
        private int _created;

        public GameObjectPool(GameObject prefab, Transform parent = null, int defaultCapacity = 10, int maxSize = 100)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            _pool = new ObjectPool<GameObject>(
                () =>
                {
                    _created++;
                    var go = UnityEngine.Object.Instantiate(prefab, parent);
                    go.name = prefab.name + " (Pool)";
                    return go;
                },
                go => go.SetActive(true),
                go => go.SetActive(false),
                UnityEngine.Object.Destroy,
                Debug.isDebugBuild,
                defaultCapacity,
                maxSize);
        }

        public int Created => _created;
        public int CountActive => _pool.CountActive;
        public int CountInactive => _pool.CountInactive;

        public GameObject Get() => _pool.Get();

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            var go = _pool.Get();
            go.transform.SetPositionAndRotation(position, rotation);
            return go;
        }

        public void Release(GameObject go) => _pool.Release(go);

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _pool.Release(_pool.Get());
            }
        }

        public void Clear() => _pool.Clear();

        public void Dispose() => _pool.Dispose();
    }
}
