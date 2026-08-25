using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace Code.Presentation.Soldier
{
    public sealed class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> Idle = new();

        [Header("Corpse Fall")]
        [SerializeField] private Vector2 _tiltRange = new(-100f, 100f);
        [SerializeField] private float _tiltDuration = 0.2f;
        [SerializeField] private Vector2 _blastUpward = new(4f, 7f);
        [SerializeField] private Vector2 _blastHorizontal = new(-2f, 2f);
        [SerializeField] private float _killY = -15f;
        [SerializeField] private float _corpseTimeout = 5f;

        public bool IsIdle { get; private set; } = true;
        public event Action<Soldier>? Died;

        private bool _dying;
        private SkeletonAnimation? _skeleton;
        private Color _originalColor;
        private Vector3 _originalScale = Vector3.one;
        private bool _scaleCaptured;

        private void EnsureSkeleton()
        {
            if (_skeleton == null)
            {
                _skeleton = GetComponentInChildren<SkeletonAnimation>();
                if (_skeleton != null)
                {
                    _skeleton.Initialize(false);
                    if (_skeleton.skeleton != null)
                    {
                        _originalColor = _skeleton.skeleton.GetColor();
                    }
                }
            }
        }

        private void OnEnable()
        {
            EnsureSkeleton();
            ResetCorpseState();
            TroopPickupTrigger? trigger = GetComponent<TroopPickupTrigger>();
            if (trigger != null)
            {
                trigger.enabled = true;
            }
            IsIdle = true;
            if (!Idle.Contains(this))
            {
                Idle.Add(this);
            }
        }

        private void OnDisable()
        {
            Idle.Remove(this);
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

        public void ResetForReuse()
        {
            StopAllCoroutines();
            ResetCorpseState();
            IsIdle = true;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            if (!Idle.Contains(this))
            {
                Idle.Add(this);
            }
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

        public void Die(bool charred)
        {
            if (_dying || !gameObject.activeInHierarchy)
            {
                return;
            }

            _dying = true;
            Died?.Invoke(this);

            var runner = GetComponent<SoldierRunner>();
            if (runner != null)
            {
                runner.enabled = false;
            }

            if (_skeleton != null)
            {
                _skeleton.timeScale = 0f;
                if (charred && _skeleton.skeleton != null)
                {
                    _skeleton.skeleton.SetColor(Color.black);
                }
            }

            var body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.freezeRotation = false;
                body.linearVelocity = new Vector2(
                    UnityEngine.Random.Range(_blastHorizontal.x, _blastHorizontal.y),
                    UnityEngine.Random.Range(_blastUpward.x, _blastUpward.y));
            }

            var collider = GetComponent<CapsuleCollider2D>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            StartCoroutine(CorpseFallRoutine());
        }

        private IEnumerator CorpseFallRoutine()
        {
            float targetZ = UnityEngine.Random.Range(_tiltRange.x, _tiltRange.y);
            var startRotation = transform.rotation;
            var targetRotation = Quaternion.Euler(0f, startRotation.eulerAngles.y, targetZ);

            float t = 0f;
            while (t < _tiltDuration)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t / _tiltDuration);
                yield return null;
            }
            transform.rotation = targetRotation;

            float timer = 0f;
            while (transform.position.y > _killY && timer < _corpseTimeout)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            gameObject.SetActive(false);
        }

        private void ResetCorpseState()
        {
            _dying = false;
            if (!_scaleCaptured)
            {
                _originalScale = transform.localScale;
                _scaleCaptured = true;
            }
            transform.localScale = _originalScale;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            if (_skeleton != null)
            {
                _skeleton.timeScale = 1f;
                if (_skeleton.skeleton != null)
                {
                    _skeleton.skeleton.SetColor(_originalColor);
                }
            }

            var body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.freezeRotation = true;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            var collider = GetComponent<CapsuleCollider2D>();
            if (collider != null)
            {
                collider.enabled = true;
            }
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
