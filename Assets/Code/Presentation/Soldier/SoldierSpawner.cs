using Code.Domain;
using Code.Presentation.Map;
using Code.Presentation.Run;
using Code.Presentation.SO;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Soldier
{
    public sealed class SoldierSpawner : MonoBehaviour
    {
        [Inject] private SoldierConfig _config = null!;
        [Inject] private MapGenerationConfig _mapConfig = null!;

        [SerializeField] private GameObject _soldierPrefab = null!;

        private MapBuilder _map = null!;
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

        private int SpawnAll(MapPlan plan)
        {
            Physics2D.SyncTransforms();
            int count = 0;
            foreach (var segment in plan.Segments)
            {
                for (float x = Mathf.Max(segment.Start + _mapConfig.ChunkLibrary.SoldierGapMargin, 3f); x < segment.End - _mapConfig.ChunkLibrary.SoldierGapMargin; x += _config.Spacing)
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
            var go = Instantiate(_soldierPrefab, transform);
            go.transform.position = new Vector3(x, y + _config.GroundOffset, 0f);
        }
    }
}

