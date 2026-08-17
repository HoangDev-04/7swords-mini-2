using UnityEngine;

namespace Code.Presentation
{
    [CreateAssetMenu(fileName = "RunConfig", menuName = "Minigame/Run Config")]
    public sealed class RunConfig : ScriptableObject
    {
        [SerializeField] private float _runSpeed = 6f;

        public float RunSpeed => _runSpeed;
    }
}
