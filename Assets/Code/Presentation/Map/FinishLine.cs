using System;
using Code.Presentation.Soldier;
using UnityEngine;

namespace Code.Presentation
{
    public sealed class FinishLine : MonoBehaviour
    {
        private bool _reached;

        public static event Action? Reached;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_reached)
            {
                return;
            }

            if (other.GetComponentInParent<Code.Presentation.Soldier.Soldier>() == null)
            {
                return;
            }

            _reached = true;
            Reached?.Invoke();
        }
    }
}
