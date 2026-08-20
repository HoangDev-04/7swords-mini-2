using System;
using Code.Domain;
using Code.Presentation.Animation;
using Code.Presentation.Player;
using UnityEngine;

namespace Code.Presentation.Soldier
{
    public sealed class SoldierRunner : MonoBehaviour
    {
        public event Action<SoldierRunner>? Fell;
        public event Action? ChaseCompleted;

        private JumpGate _gate = null!;
        private Rigidbody2D _body = null!;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[1];
        private float _runSpeed;
        private float _jumpVelocity;
        private float _fallGravity;
        private float _fallDeathY;
        private Transform _head = null!;
        private int _formationIndex;
        private float _troopSpacing;
        private float _clusterOffsetX;
        private float _jumpPointX = float.MinValue;
        private float _jumpReleasePointX = float.MinValue;
        private float _jumpReleaseVelocityMultiplier;
        private bool _activated;
        private bool _running;
        private bool _fell;
        private bool _chasing;
        private Vector2 _chaseOffset;
        private Collider2D _collider = null!;
        private SpineAnimator _animator = null!;
        private Soldier _soldier = null!;

        public void Activate(float runSpeed, float jumpVelocity, float fallGravity,
            float coyoteTime, float jumpBufferTime, float fallDeathY,
            Transform head, int formationIndex, float troopSpacing)
        {
            _runSpeed = runSpeed;
            _jumpVelocity = jumpVelocity;
            _fallGravity = fallGravity;
            _fallDeathY = fallDeathY;
            _head = head;
            _formationIndex = formationIndex;
            _troopSpacing = troopSpacing;
            _gate = new JumpGate(coyoteTime, jumpBufferTime);
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _animator = GetComponentInChildren<SpineAnimator>();
            _soldier = GetComponent<Soldier>();
            _activated = true;
        }

        public bool IsChasing => _chasing;

        public void StartRunning()
        {
            _running = true;
        }

        public void StartChase(Vector2 targetPosition)
        {
            _chaseOffset = targetPosition - (Vector2)_head.position;
            _chasing = true;
            if (_collider != null) _collider.enabled = false;
        }

        public void SetHead(Transform head)
        {
            _head = head;
        }

        public void PressJump()
        {
            _gate.Press();
        }

        public void ReleaseJump(float velocityMultiplier)
        {
            var velocity = _body.linearVelocity;
            if (velocity.y > 0f)
            {
                velocity.y *= velocityMultiplier;
                _body.linearVelocity = velocity;
            }
        }

        public void SetFormationIndex(int index)
        {
            _formationIndex = index;
        }

        public void SetClusterOffsetX(float x)
        {
            _clusterOffsetX = x;
        }

        public void SetJumpPoint(float x)
        {
            _jumpPointX = x;
        }

        public void SetJumpReleasePoint(float x, float velocityMultiplier)
        {
            _jumpReleasePointX = x;
            _jumpReleaseVelocityMultiplier = velocityMultiplier;
        }

        private void FixedUpdate()
        {
            if (!_activated || !_running)
            {
                return;
            }

            if (_chasing)
            {
                Vector2 chaseTarget = (Vector2)_head.position + _chaseOffset;
                Vector2 currentPos = _body.position;
                Vector2 newPos = Vector2.MoveTowards(currentPos, chaseTarget, _runSpeed * 2f * Time.fixedDeltaTime);
                newPos.y = Mathf.Max(newPos.y, chaseTarget.y);
                _body.MovePosition(newPos);

                if (Vector2.Distance(newPos, chaseTarget) < 0.05f)
                {
                    if (Physics2D.Raycast(chaseTarget, Vector2.down, 0.5f, GroundFilter.layerMask).collider == null)
                    {
                        return;
                    }

                    _chasing = false;
                    if (_collider != null) _collider.enabled = true;
                    ChaseCompleted?.Invoke();
                }
                return;
            }

            var velocity = _body.linearVelocity;
            if (_head == transform)
            {
                velocity.x = _runSpeed;
            }
            else
            {
                float targetX = _head.position.x + _clusterOffsetX;
                float desiredVx = (targetX - _body.position.x) / Time.fixedDeltaTime;
                velocity.x = Mathf.Clamp(desiredVx, -_runSpeed, _runSpeed);
            }
            _body.linearVelocity = velocity;

            var pos = transform.position;
            pos.z = -_formationIndex * 0.01f;
            transform.position = pos;

            _gate.Tick(Time.fixedDeltaTime, Grounded());
            if (_gate.TryConsumeJump())
            {
                velocity = _body.linearVelocity;
                velocity.y = _jumpVelocity;
                _body.linearVelocity = velocity;
            }
            if (_jumpPointX > float.MinValue && _body.position.x >= _jumpPointX && Grounded())
            {
                velocity = _body.linearVelocity;
                velocity.y = _jumpVelocity;
                _body.linearVelocity = velocity;
                _jumpPointX = float.MinValue;
            }

            if (_jumpReleasePointX > float.MinValue && _body.position.x >= _jumpReleasePointX)
            {
                velocity = _body.linearVelocity;
                if (velocity.y > 0f) velocity.y *= _jumpReleaseVelocityMultiplier;
                _body.linearVelocity = velocity;
                _jumpReleasePointX = float.MinValue;
            }

            _body.gravityScale = _body.linearVelocity.y < 0f ? _fallGravity : 1f;

            if (_animator != null)
            {
                _animator.SetState(SpineAnimator.ResolveState(Grounded()));
            }

            if (!_fell && _body.position.y < _fallDeathY)
            {
                _fell = true;
                if (_animator != null) _animator.SetState(AnimState.Die);
                enabled = false;
                Fell?.Invoke(this);
            }
        }

        private static readonly ContactFilter2D GroundFilter = new ContactFilter2D { layerMask = 1 << 3, useLayerMask = true };

        private bool Grounded()
        {
            return _body.Cast(Vector2.down, GroundFilter, _groundHits, 0.05f) > 0;
        }
    }
}
