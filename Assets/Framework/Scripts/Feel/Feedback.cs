using System.Collections.Generic;
using UnityEngine;

namespace Framework.Feel
{
    [CreateAssetMenu(menuName = "Feel/Feedback", fileName = "Feedback")]
    public sealed class Feedback : ScriptableObject
    {
        [SerializeReference] private List<EffectStep> _steps = new();

        public IReadOnlyList<EffectStep> Steps => _steps;
    }
}
