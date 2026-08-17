using Framework.Infrastructure.Pooling;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Framework.Presentation.Demos
{
    /// <summary>Demo GameObjectPool: cubes rơi, tự release khi rơi khỏi màn, UI hiện Active/Pooled/Created.</summary>
    public class DemoObjectPool : MonoBehaviour
    {
        private GameObjectPool _pool;
        private readonly List<GameObject> _active = new List<GameObject>();
        private Text _statsText;

        private void Start()
        {
            Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
            _statsText = DemoUiKit.CreateText(canvas.transform, "", new Vector2(0f, 300f), new Vector2(800f, 60f));
            DemoUiKit.CreateButton(canvas.transform, "Spawn 10", new Vector2(0f, -20f), () => Spawn(10));
            DemoUiKit.CreateButton(canvas.transform, "Release All", new Vector2(0f, -100f), ReleaseAll);

            var prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prefab.name = "CubePrefab";
            prefab.AddComponent<Rigidbody>();
            prefab.transform.SetParent(transform);
            prefab.SetActive(false);

            _pool = new GameObjectPool(prefab, transform, 10, 100);
            Spawn(10);
        }

        private void Spawn(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(Random.Range(-6f, 6f), Random.Range(6f, 10f), Random.Range(-2f, 2f));
                var go = _pool.Get(pos, Quaternion.identity);
                go.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                _active.Add(go);
            }
        }

        private void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _pool.Release(_active[i]);
            }

            _active.Clear();
        }

        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].transform.position.y < -6f)
                {
                    _pool.Release(_active[i]);
                    _active.RemoveAt(i);
                }
            }

            _statsText.text = string.Format("Active: {0} | Pooled: {1} | Created: {2}",
                _pool.CountActive, _pool.CountInactive, _pool.Created);
        }

        private void OnDestroy()
        {
            if (_pool != null)
            {
                _pool.Dispose();
            }
        }
    }
}
