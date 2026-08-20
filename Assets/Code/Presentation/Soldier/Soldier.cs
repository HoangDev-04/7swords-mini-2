using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Code.Presentation.Soldier
{
    public sealed class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> Idle = new();

        public bool IsIdle { get; private set; } = true;
        public event Action<Soldier>? Died;

        private bool _dying;

        private void OnEnable()
        {
            if (IsIdle)
            {
                Idle.Add(this);
            }
        }

        public void PickUp()
        {
            if (!IsIdle)
            {
                return;
            }

            IsIdle = false;
            Idle.Remove(this);
        }

        public void Die(float duration)
        {
            if (_dying || !gameObject.activeInHierarchy)
            {
                return;
            }

            _dying = true;
            Died?.Invoke(this);
            StartCoroutine(DieRoutine(duration));
        }

        private IEnumerator DieRoutine(float duration)
        {
            var original = transform.localScale;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Max(0.01f, 1f - t / duration);
                transform.localScale = original * k;
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
