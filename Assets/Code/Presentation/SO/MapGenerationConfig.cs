using UnityEngine;

namespace Code.Presentation.Map
{
    [CreateAssetMenu(fileName = "MapGenerationConfig", menuName = "Minigame/Map Generation Config")]
    public sealed class MapGenerationConfig : ScriptableObject
    {
        [Header("Chunks")]
        [SerializeField] private SO.ChunkLibrary _chunkLibrary = null!;
        [SerializeField] private float _gapJumpFactor = 0.8f;

        [Header("Obstacle")]
        [SerializeField, Range(0f, 1f)] private float _obstacleDensityEarly = 0.1f;
        [SerializeField, Range(0f, 1f)] private float _obstacleDensityLate = 0.3f;
        [SerializeField] private float _minObstacleChunkLength = 8f;

        [Header("Safety")]
        [SerializeField] private float _cleanStart = 15f;
        [SerializeField] private float _cleanEnd = 5f;

        public SO.ChunkLibrary ChunkLibrary => _chunkLibrary;
        public float GapJumpFactor => _gapJumpFactor;
        public float ObstacleDensityEarly => _obstacleDensityEarly;
        public float ObstacleDensityLate => _obstacleDensityLate;
        public float MinObstacleChunkLength => _minObstacleChunkLength;
        public float CleanStart => _cleanStart;
        public float CleanEnd => _cleanEnd;
    }
}
