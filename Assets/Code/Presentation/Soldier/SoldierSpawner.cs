using Code.Domain;
using Code.Presentation.Map;
using Code.Presentation.Run;
using Code.Presentation.SO;
using Framework.Infrastructure.Pooling;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Soldier
{
    public sealed class SoldierSpawner : MonoBehaviour
    {
        [Inject] private SoldierConfig _config = null!;
        [Inject] private MapGenerationConfig _mapConfig = null!;
        [Inject] private PoolService _poolService = null!;

        [SerializeField] private GameObject _soldierPrefab = null!;

        private MapBuilder _map = null!;
        private readonly System.Collections.Generic.List<GameObject> _spawnedSoldiers = new();
        private bool _spawned;

        private void Update()
        {
            if (_spawned)
            {
                return;
            }

            if (_map == null)
            {
                _map = FindFirstObjectByType<MapBuilder>();
            }

            if (_map == null || _map.Plan == null)
            {
                return;
            }

            int count = SpawnAll(_map.Plan);
            if (count > 0)
            {
                _spawned = true;
                enabled = false;
            }
        }

        public void ResetForReuse()
        {
            foreach (GameObject soldier in new System.Collections.Generic.List<GameObject>(_spawnedSoldiers))
            {
                if (soldier != null)
                {
                    _poolService.Release(soldier);
                }
            }

            _spawnedSoldiers.Clear();
            _spawned = false;
            _map = null!;
            enabled = true;
        }

        private int SpawnAll(MapPlan plan)
        {
            Physics2D.SyncTransforms();
            int count = 0;
            foreach (var segment in plan.Segments)
            {
                for (float x = Mathf.Max(segment.Start + _mapConfig.ChunkLibrary.SoldierGapMargin, _mapConfig.CleanStart, 3f); x < segment.End - _mapConfig.ChunkLibrary.SoldierGapMargin; x += _config.Spacing)
                {
                    if (OverlapsSlot(x, plan))
                    {
                        continue;
                    }

                    float? y = GetGroundY(x);
                    if (!y.HasValue) continue;
                    Spawn(x, y.Value);
                    count++;
                }
            }

            return count;
        }

        private static bool OverlapsSlot(float x, MapPlan plan)
        {
            foreach (float slot in plan.ObstacleSlots)
            {
                if (Mathf.Abs(x - slot) < 1.2f)
                {
                    return true;
                }
            }

            return false;
        }

        private static float? GetGroundY(float x)
        {
            var hit = Physics2D.Raycast(new Vector2(x, 10f), Vector2.down, 20f);
            return hit.collider != null ? hit.point.y : null;
        }

        private void Spawn(float x, float y)
        {
            var go = _poolService.Get(_soldierPrefab, spawned => spawned.transform.SetParent(transform));
            go.transform.position = new Vector3(x, y + _config.GroundOffset, 0f);
            Rigidbody2D? body = go.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = go.transform.position;
                body.rotation = 0f;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
            _spawnedSoldiers.Add(go);
        }
    }
}



