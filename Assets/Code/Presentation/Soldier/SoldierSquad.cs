using System;
using System.Collections.Generic;
using Code.Domain.Events;
using Code.Presentation.Run;
using Framework.Domain.Contracts;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code.Presentation.Soldier
{
    public sealed class SoldierSquad : MonoBehaviour
    {
        [Inject] private SoldierConfig _config = null!;
        [Inject] private RunConfig _runConfig = null!;
        [Inject] private IEventBus _eventBus = null!;

        [SerializeField] private Soldier _soldierPrefab = null!;
        [SerializeField] private InputActionReference _jumpAction = null!;

        private readonly List<Soldier> _troops = new();
        private IDisposable? _runStartedSubscription;
        private bool _running;
        private bool _wiped;
        private float _cooldownTimer;
        private int _batchCount;

        public static event Action<int>? TroopCountChanged;
        public static event Action? SquadWiped;

        public int Count => _troops.Count;
        public Transform? Head => FindAnchor()?.transform;

        private void Awake()
        {
            Soldier soldier = Instantiate(_soldierPrefab, transform.position, Quaternion.Euler(0f, -180f, 0f));
            soldier.PickUp();
            AddToSquad(soldier, true);
        }

        private void OnEnable()
        {
            _jumpAction.action.Enable();
            _jumpAction.action.started += OnJumpPressed;
            _jumpAction.action.canceled += OnJumpReleased;
            _runStartedSubscription = _eventBus.Subscribe<RunStarted>(_ => StartRunning());
        }

        private void OnDisable()
        {
            _jumpAction.action.started -= OnJumpPressed;
            _jumpAction.action.canceled -= OnJumpReleased;
            _runStartedSubscription?.Dispose();
            _runStartedSubscription = null;
        }

        public void KillFromHazard()
        {
            FindAnchor()?.Die(_config.DieDuration);
        }

        private void StartRunning()
        {
            _running = true;
            foreach (Soldier troop in _troops)
            {
                troop.GetComponent<SoldierRunner>()?.StartRunning();
            }
        }

        private void OnJumpPressed(InputAction.CallbackContext context)
        {
            Soldier? anchor = FindAnchor();
            if (anchor == null)
            {
                return;
            }

            float jumpX = anchor.transform.position.x;
            foreach (Soldier troop in _troops)
            {
                SoldierRunner? runner = troop.GetComponent<SoldierRunner>();
                if (runner == null || runner.IsChasing)
                {
                    continue;
                }

                if (troop == anchor)
                {
                    runner.PressJump();
                }
                else
                {
                    runner.SetJumpPoint(jumpX);
                }
            }
        }

        private void OnJumpReleased(InputAction.CallbackContext context)
        {
            Soldier? anchor = FindAnchor();
            if (anchor == null)
            {
                return;
            }

            float releaseX = anchor.transform.position.x;
            foreach (Soldier troop in _troops)
            {
                SoldierRunner? runner = troop.GetComponent<SoldierRunner>();
                if (runner == null || runner.IsChasing)
                {
                    continue;
                }

                if (troop == anchor)
                {
                    runner.ReleaseJump(_runConfig.JumpReleaseVelocityMultiplier);
                }
                else
                {
                    runner.SetJumpReleasePoint(releaseX, _runConfig.JumpReleaseVelocityMultiplier);
                }
            }
        }

        private void LateUpdate()
        {
            Soldier? anchor = FindAnchor();
            if (anchor != null)
            {
                transform.position = anchor.transform.position;
            }
        }

        private void Update()
        {
            _cooldownTimer -= Time.deltaTime;
            if (_cooldownTimer > 0f)
            {
                return;
            }

            float radiusSq = _config.PickupRadius * _config.PickupRadius;
            _batchCount = 0;
            for (int i = Soldier.Idle.Count - 1; i >= 0; i--)
            {
                if (_batchCount >= _config.MaxPickupPerBatch)
                {
                    break;
                }

                Soldier soldier = Soldier.Idle[i];
                foreach (Soldier troop in _troops)
                {
                    if (Vector2.SqrMagnitude(soldier.transform.position - troop.transform.position) > radiusSq)
                    {
                        continue;
                    }

                    soldier.PickUp();
                    AddToSquad(soldier, false);
                    _batchCount++;
                    break;
                }
            }

            if (_batchCount > 0)
            {
                _cooldownTimer = _config.PickupCooldown;
            }
        }

        private void AddToSquad(Soldier soldier, bool isInitial)
        {
            var go = soldier.gameObject;
            go.transform.eulerAngles = new Vector3(0f, -180f, 0f); 
            var body = go.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = go.AddComponent<Rigidbody2D>();
            }
            body.freezeRotation = true;

            var collider = go.GetComponent<Collider2D>();
            if (collider == null)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.size = _config.ColliderSize;
                box.offset = new Vector2(0f, _config.ColliderSize.y * 0.5f - _config.GroundOffset);
                collider = box;
            }

            Transform head = Head ?? soldier.transform;
            Vector2 formationTarget = new Vector2(
                head.position.x + _config.ClusterOffsets[_troops.Count % _config.ClusterOffsets.Length].x,
                head.position.y);

            var runner = go.GetComponent<SoldierRunner>() ?? go.AddComponent<SoldierRunner>();
            runner.Fell += OnTroopFell;
            runner.ChaseCompleted += RefreshFormation;
            soldier.Died += OnSoldierDied;

            foreach (Soldier troop in _troops)
            {
                Collider2D? other = troop.GetComponent<Collider2D>();
                if (other != null)
                {
                    Physics2D.IgnoreCollision(collider, other, true);
                }
            }

            _troops.Add(soldier);

            runner.Activate(
                _runConfig.RunSpeed,
                _runConfig.JumpVelocity,
                _runConfig.FallGravityMultiplier,
                _runConfig.CoyoteTime,
                _runConfig.JumpBufferTime,
                _config.FallDeathY,
                head,
                _troops.Count - 1,
                _config.TroopSpacing);

            if (_running)
            {
                runner.StartRunning();
            }

            if (!isInitial)
            {
                runner.StartChase(formationTarget);
            }

            RefreshFormation();
            TroopCountChanged?.Invoke(_troops.Count);
        }

        private void OnTroopFell(SoldierRunner runner)
        {
            runner.GetComponent<Soldier>()?.Die(_config.DieDuration);
        }

        private void OnSoldierDied(Soldier soldier)
        {
            _troops.Remove(soldier);
            TroopCountChanged?.Invoke(_troops.Count);
            if (_troops.Count == 0)
            {
                if (!_wiped)
                {
                    _wiped = true;
                    SquadWiped?.Invoke();
                }
                return;
            }

            RefreshFormation();
        }

        private void RefreshFormation()
        {
            Soldier? anchor = FindAnchor();
            if (anchor == null)
            {
                return;
            }

            for (int i = 0; i < _troops.Count; i++)
            {
                Soldier troop = _troops[i];
                SoldierRunner? runner = troop.GetComponent<SoldierRunner>();
                if (runner == null)
                {
                    continue;
                }

                runner.SetHead(anchor.transform);
                runner.SetFormationIndex(i);
                runner.SetClusterOffsetX(
                    troop == anchor || runner.IsChasing || i == 0
                        ? 0f
                        : _config.ClusterOffsets[(i - 1) % _config.ClusterOffsets.Length].x);

                Collider2D? collider = troop.GetComponent<Collider2D>();
                if (collider == null)
                {
                    continue;
                }

                for (int j = i + 1; j < _troops.Count; j++)
                {
                    Collider2D? other = _troops[j].GetComponent<Collider2D>();
                    if (other != null)
                    {
                        Physics2D.IgnoreCollision(collider, other, true);
                    }
                }
            }
        }

        private Soldier? FindAnchor()
        {
            Soldier? anchor = null;
            foreach (Soldier troop in _troops)
            {
                SoldierRunner? runner = troop.GetComponent<SoldierRunner>();
                if (runner != null && runner.IsChasing)
                {
                    continue;
                }

                if (anchor == null || troop.transform.position.x > anchor.transform.position.x)
                {
                    anchor = troop;
                }
            }

            return anchor;
        }
    }
}

