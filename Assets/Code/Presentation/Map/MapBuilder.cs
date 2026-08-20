using System;
using System.Collections.Generic;
using Code.Domain;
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

        [SerializeField] private Transform _chunkRoot = null!;

        public MapPlan Plan { get; private set; } = null!;
        public int Seed { get; private set; }

        private async UniTaskVoid Start()
        {
            Seed = Guid.NewGuid().GetHashCode();
            var library = _mapConfig.ChunkLibrary;
            var mapParams = new MapGenParams
            {
                GapJumpFactor = _mapConfig.GapJumpFactor,
                ObstacleDensityEarly = _mapConfig.ObstacleDensityEarly,
                ObstacleDensityLate = _mapConfig.ObstacleDensityLate,
                CleanStart = _mapConfig.CleanStart,
                CleanEnd = _mapConfig.CleanEnd,
                CleanZoneChunkId = library.CleanZoneChunkId
            };
            Plan = new MapPlanGenerator(Seed, _config.MaxJumpDistance, _config.MapLength, mapParams, library.ToChunkPool()).Generate();
            BuildChunks(Plan, library, _chunkRoot);
            BuildFinishLine(Plan.FinishX);

            await UniTask.Yield(PlayerLoopTiming.PostLateUpdate);
            SpawnObstacles(Plan, library);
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

                var instance = Instantiate(prefab, transform);
                instance.transform.localPosition = new Vector3(chunk.X, 0f, 0f);
            }
        }

        private void SpawnObstacles(MapPlan plan, ChunkLibrary library)
        {
            foreach (float slotX in plan.ObstacleSlots)
            {
                SpawnObstacle(library, slotX);
            }
        }

        private void SpawnObstacle(ChunkLibrary library, float x)
        {
            var pool = library.ObstaclePool;
            if (pool.Count == 0)
            {
                return;
            }

            var hit = Physics2D.Raycast(new Vector2(x, 10f), Vector2.down, 20f);
            if (hit.collider == null)
            {
                return;
            }

            var prefab = pool[UnityEngine.Random.Range(0, pool.Count)];
            var obstacle = Instantiate(prefab, transform);
            obstacle.transform.position = new Vector3(x, hit.point.y, 0f);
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
