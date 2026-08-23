using System;
using System.Collections.Generic;
using Code.Domain;
using Framework.Infrastructure.Pooling;
using Code.Presentation.Run;
using Code.Presentation.SO;
using Cysharp.Threading.Tasks;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Map
{
    public sealed class MapBuilder : MonoBehaviour
    {
        [Inject] private RunConfig _config = null!;
        [Inject] private MapGenerationConfig _mapConfig = null!;
        [Inject] private PoolService _poolService = null!;

        [SerializeField] private Transform _chunkRoot = null!;

        public MapPlan Plan { get; private set; } = null!;
        public int Seed { get; private set; }

        private readonly List<GameObject> _spawned = new();

        private async UniTaskVoid Start()
        {
            Seed = Guid.NewGuid().GetHashCode();
            PrewarmPools(_mapConfig.ChunkLibrary);
            BuildMap();

            await UniTask.Yield(PlayerLoopTiming.PostLateUpdate);
            SpawnObstacles(Plan, _mapConfig.ChunkLibrary);
        }

        private void PrewarmPools(ChunkLibrary library)
        {
            foreach (var prefab in library.GroundPrefabs)
            {
                _poolService.Prewarm(prefab, 3);
            }

            foreach (var prefab in library.ObstaclePool)
            {
                _poolService.Prewarm(prefab, 3);
            }
        }

        public void Rebuild()
        {
            foreach (var go in _spawned)
            {
                _poolService.Release(go);
            }
            _spawned.Clear();

            Seed = Guid.NewGuid().GetHashCode();
            BuildMap();
            SpawnObstacles(Plan, _mapConfig.ChunkLibrary);
        }

        private void BuildMap()
        {
            var library = _mapConfig.ChunkLibrary;
            var mapParams = new MapGenParams
            {
                GapJumpFactor = _mapConfig.GapJumpFactor,
                ObstacleDensityEarly = _mapConfig.ObstacleDensityEarly,
                ObstacleDensityLate = _mapConfig.ObstacleDensityLate,
                CleanStart = _mapConfig.CleanStart,
                CleanEnd = _mapConfig.CleanEnd,
                CleanZoneChunkId = library.CleanZoneChunkId,
                MinObstacleChunkLength = _mapConfig.MinObstacleChunkLength
            };
            Plan = new MapPlanGenerator(Seed, _config.MaxJumpDistance, _config.MapLength, mapParams, library.ToChunkPool()).Generate();
            BuildChunks(Plan, library, _chunkRoot);
            BuildFinishLine(Plan.FinishX);
        }

        private void BuildChunks(MapPlan plan, ChunkLibrary library, Transform root)
        {
            foreach (var chunk in plan.Chunks)
            {
                if (chunk.IsGap)
                {
                    continue;
                }

                var prefab = library.FindPrefab(chunk.ChunkId);
                if (prefab == null)
                {
                    continue;
                }

                var instance = _poolService.Get(prefab, new Vector3(chunk.X, 0f, 0f), Quaternion.identity);
                instance.transform.SetParent(transform);
                _spawned.Add(instance);
            }
        }

        private void SpawnObstacles(MapPlan plan, ChunkLibrary library)
        {
            foreach (float slotX in plan.ObstacleSlots)
            {
                if (IsNearGap(slotX, plan))
                {
                    continue;
                }

                SpawnObstacle(library, slotX);
            }
        }

        private bool IsNearGap(float x, MapPlan plan)
        {
            foreach (var segment in plan.Segments)
            {
                if (Mathf.Abs(x - segment.Start) < _mapConfig.ChunkLibrary.ObstacleGapMargin ||
                    Mathf.Abs(x - segment.End) < _mapConfig.ChunkLibrary.ObstacleGapMargin)
                {
                    return true;
                }
            }

            return false;
        }

        private void SpawnObstacle(ChunkLibrary library, float x)
        {
            var pool = library.ObstaclePool;
            if (pool.Count == 0)
            {
                return;
            }

            Physics2D.SyncTransforms();
            var hits = Physics2D.RaycastAll(new Vector2(x, 10f), Vector2.down, 20f);
            float? groundY = null;
            foreach (var h in hits)
            {
                if (h.collider.isTrigger || h.collider.GetComponent<Soldier.Soldier>() != null)
                {
                    continue;
                }

                if (!groundY.HasValue || h.point.y > groundY.Value)
                {
                    groundY = h.point.y;
                }
            }

            if (!groundY.HasValue)
            {
                return;
            }

            var prefab = pool[UnityEngine.Random.Range(0, pool.Count)];
            var obstacle = _poolService.Get(prefab, new Vector3(x, groundY.Value, 0f), Quaternion.identity);
            obstacle.transform.SetParent(transform);
            _spawned.Add(obstacle);

            // Prefab pivot is not at its feet: measure the live instance and lift so the collider bottom rests on the ground.
            Physics2D.SyncTransforms();
            var col = obstacle.GetComponentInChildren<Collider2D>();
            if (col != null)
            {
                obstacle.transform.position += Vector3.up * (groundY.Value - col.bounds.min.y);
            }
        }

        //build finish line-end game
        private void BuildFinishLine(float finishX)
        {
            var finish = new GameObject("FinishLine");
            finish.transform.SetParent(transform, false);
            finish.transform.position = new Vector3(finishX, 0f, 0f);
            var collider = finish.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.5f, 12f);
            collider.offset = new Vector2(0f, 4f);
            finish.AddComponent<FinishLine>();
        }
    }
}
