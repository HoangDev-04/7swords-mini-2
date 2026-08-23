using System;
using System.Collections.Generic;
using Code.Domain;
using UnityEngine;

namespace Code.Presentation.SO
{
    [CreateAssetMenu(menuName = "Minigame/Chunk Library", fileName = "ChunkLibrary")]
    public sealed class ChunkLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class GroundChunkEntry
        {
            public GameObject Prefab;
        }

        [SerializeField] private GroundChunkEntry[] _grounds = Array.Empty<GroundChunkEntry>();
        [SerializeField] private GameObject[] _obstaclePool = Array.Empty<GameObject>();
        [SerializeField] private GameObject _cleanZoneChunk = null!;
        [SerializeField] private float _soldierGapMargin = 5f;
        [SerializeField] private float _obstacleGapMargin = 1.5f;

        public IReadOnlyList<GameObject> ObstaclePool => _obstaclePool;
        public float SoldierGapMargin => _soldierGapMargin;
        public float ObstacleGapMargin => _obstacleGapMargin;

        public IEnumerable<GameObject> GroundPrefabs
        {
            get
            {
                foreach (var entry in _grounds)
                {
                    yield return entry.Prefab;
                }
            }
        }
        public string CleanZoneChunkId => _cleanZoneChunk != null ? _cleanZoneChunk.name : null;

        public ChunkPool ToChunkPool()
        {
            var grounds = new List<ChunkDef>();
            foreach (var entry in _grounds)
            {
                grounds.Add(new ChunkDef(entry.Prefab.name, MeasureWidth(entry.Prefab)));
            }

            return new ChunkPool(grounds);
        }

        public GameObject FindPrefab(string chunkId)
        {
            foreach (var entry in _grounds)
            {
                if (entry.Prefab.name == chunkId)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        public static float MeasureWidth(GameObject prefab)
        {
            var renderers = prefab.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException($"Chunk prefab '{prefab.name}' has no Renderer to measure.");
            }

            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds.size.x;
        }

        public void Validate()
        {
            if (_grounds.Length == 0)
            {
                throw new InvalidOperationException("ChunkLibrary needs at least one ground chunk.");
            }
        }
    }
}
