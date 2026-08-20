using UnityEngine;

namespace Code.Presentation.Soldier
{
    [CreateAssetMenu(fileName = "SoldierConfig", menuName = "Minigame/Soldier Config")]
    public sealed class SoldierConfig : ScriptableObject
    {
        [SerializeField] private float _spacing = 2f;
        [SerializeField] private float _troopSpacing = 0.9f;
        [SerializeField] private float _clusterRadius = 2.5f;
        [SerializeField] private float _pickupRadius = 0.8f;
        [SerializeField] private float _fallDeathY = -1.5f;
        [SerializeField] private int _renderCap = 50;
        [SerializeField] private float _dieDuration = 0.4f;
        [SerializeField] private float _visualOffsetY = 0.4f;
        [SerializeField] private float _groundOffset = 0.5f;
        [SerializeField] private Vector2 _colliderSize = new(0.9f, 1.6f);
        [SerializeField] private int _maxPickupPerBatch = 4;
        [SerializeField] private float _pickupCooldown = 0.6f;

        public float Spacing => _spacing;
        [System.Obsolete("Use ClusterRadius for cluster formation")]
        public float TroopSpacing => _troopSpacing;
        public float ClusterRadius => _clusterRadius;
        public Vector2[] ClusterOffsets
        {
            get
            {
                if (_clusterOffsets == null || _clusterOffsets.Length == 0)
                    _clusterOffsets = GenerateClusterOffsets();
                return _clusterOffsets;
            }
        }
        public float PickupRadius => _pickupRadius;
        public float FallDeathY => _fallDeathY;
        public int RenderCap => _renderCap;
        public float DieDuration => _dieDuration;
        public float VisualOffsetY => _visualOffsetY;
        public float GroundOffset => _groundOffset;
        public Vector2 ColliderSize => _colliderSize;
        public int MaxPickupPerBatch => _maxPickupPerBatch;
        public float PickupCooldown => _pickupCooldown;

        private Vector2[]? _clusterOffsets;

#if UNITY_EDITOR
        private void OnValidate()
        {
            _clusterOffsets = null;
        }
#endif

        private void OnEnable()
        {
            _clusterOffsets = null;
        }
        
        // line up: xếp team
        private Vector2[] GenerateClusterOffsets()
        {
            var offsets = new Vector2[_renderCap];
            float spacing = _troopSpacing;
            for (int i = 0; i < offsets.Length; i++)
            {
                offsets[i] = new Vector2(-(i + 1) * spacing, 0f);
            }

            return offsets;
        }
    }
}
