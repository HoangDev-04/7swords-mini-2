using System;
using System.Collections.Generic;
using Code.Application;
using Code.Domain.Events;
using Code.Presentation.Run;
using Code.Presentation.VFX;
using Framework.Domain.Contracts;
using Framework.Infrastructure.Input;
using Framework.Infrastructure.Pooling;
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
        [Inject] private PoolService _poolService = null!;
        [Inject] private InputManager _input = null!;

        [SerializeField] private Soldier _soldierPrefab = null!;
        [SerializeField] private Soldier? _leadPrefab;
        [SerializeField] private ParticleSystem? _smokeVfxPrefab;

        private readonly List<Soldier> _troops = new();
        private IDisposable? _runStartedSubscription;
        private IDisposable? _jumpSubscription;
        private Vector3 _startPosition;
        private bool _running;
        private bool _wiped;
        private Soldier? _lead;

        public static event Action? SquadWiped;
        public static event Action? LeadDied;


        public int Count => _troops.Count;
        public Transform? Head => FindAnchor()?.transform;

        private void Awake()
        {
            _startPosition = transform.position;
            CreateLead();
        }

        public void ResetForReuse()
        {
            var snapshot = new List<Soldier>(_troops);
            foreach (Soldier troop in snapshot)
            {
                if (troop == null)
                {
                    continue;
                }

                SoldierRunner? runner = troop.GetComponent<SoldierRunner>();
                if (runner != null)
                {
                    runner.Fell -= OnTroopFell;
                    runner.StopRunning();
                }

                troop.Died -= OnSoldierDied;
                // fallback: if pool already released this instance via spawner, just deactivate
                int beforeActive = troop.gameObject.activeSelf ? 1 : 0;
                _poolService.Release(troop.gameObject);
                if (troop.gameObject.activeSelf && beforeActive == 1)
                {
                    troop.gameObject.SetActive(false);
                }
            }

            _troops.Clear();
            _lead = null;
            _running = false;
            _wiped = false;
            transform.position = _startPosition;
            CreateLead();
            _eventBus.Publish(new TroopCountChanged(_troops.Count));
        }

        private void CreateLead()
        {
            Soldier prefab = _leadPrefab != null ? _leadPrefab : _soldierPrefab;
            Soldier soldier = _poolService.Get(prefab.gameObject, transform.position, Quaternion.Euler(0f, -180f, 0f)).GetComponent<Soldier>();
            soldier.PickUp();
            AddToSquad(soldier, true);
        }

        private void OnEnable()
        {
            _jumpSubscription = _input.Subscribe(Constants.INPUT_JUMP, OnJumpPressed, OnJumpReleased);
            _runStartedSubscription = _eventBus.Subscribe<RunStarted>(_ => StartRunning());
        }

        private void OnDisable()
        {
            _jumpSubscription?.Dispose();
            _jumpSubscription = null;
            _runStartedSubscription?.Dispose();
            _runStartedSubscription = null;
        }

        public void KillFromHazard()
        {
            Soldier? anchor = FindAnchor();
            if (anchor == null)
            {
                return;
            }

            _eventBus.Publish(new HitLanded(anchor.transform.position, anchor.gameObject));
            anchor.Die(_config.DieDuration);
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
                if (runner == null)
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
                if (runner == null)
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

        public void TryPickUp(Soldier soldier)
        {
            if (!_running)
            {
                return;
            }

            Transform headTf = Head ?? soldier.transform;
            if (Vector2.Distance(soldier.transform.position, headTf.position) > 1.2f)
            {
                return;
            }

            if (!soldier.IsIdle)
            {
                return;
            }

            if (!TryFindSpawnGround(soldier.transform.position.y, Head ?? soldier.transform, out _))
            {
                return;
            }

            soldier.PickUp();
            AddToSquad(soldier, false);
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

            var collider = go.GetComponent<CapsuleCollider2D>();
            if (collider == null)
            {
                collider = go.AddComponent<CapsuleCollider2D>();
                collider.direction = CapsuleDirection2D.Vertical;
                collider.size = _config.ColliderSize;
                collider.offset = new Vector2(0f, _config.ColliderSize.y * 0.5f - _config.GroundOffset);
            }
            collider.isTrigger = false;

            Transform head = Head ?? soldier.transform;
            bool hasGround = TryFindSpawnGround(soldier.transform.position.y, head, out Vector2 groundedTarget);

            go.GetComponent<TroopPickupTrigger>().Init(this);

            var runner = go.GetComponent<SoldierRunner>() ?? go.AddComponent<SoldierRunner>();
            runner.Fell += OnTroopFell;
            soldier.Died += OnSoldierDied;

            foreach (Soldier troop in _troops)
            {
                CapsuleCollider2D? other = troop.GetComponent<CapsuleCollider2D>();
                if (other != null)
                {
                    Physics2D.IgnoreCollision(collider, other, true);
                }
            }

            _troops.Add(soldier);

            if (isInitial)
            {
                _lead = soldier;
            }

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

            if (isInitial)
            {
                go.transform.position = transform.position;
                body.position = transform.position;
                body.linearVelocity = Vector2.zero;
            }
            else if (hasGround)
            {
                go.transform.position = groundedTarget;
                body.position = groundedTarget;
            }

            if (!isInitial && _smokeVfxPrefab != null)
            {
                Vector2 vfxSpawnPos = (Vector2)go.transform.position + new Vector2(0, _config.VisualOffsetY);
                ParticleSystem smokeVfx = Instantiate(_smokeVfxPrefab, vfxSpawnPos, Quaternion.identity);
                ParticleSystem.MainModule main = smokeVfx.main;
                main.stopAction = ParticleSystemStopAction.Callback;
                smokeVfx.Play();

                PooledParticle pooledParticle = smokeVfx.GetComponent<PooledParticle>()
                    ?? smokeVfx.gameObject.AddComponent<PooledParticle>();
                pooledParticle.SetReleaseCallback(_ => Destroy(smokeVfx.gameObject));
            }

            RefreshFormation();
            _eventBus.Publish(new TroopCountChanged(_troops.Count));
        }

        private void OnTroopFell(SoldierRunner runner)
        {
            runner.GetComponent<Soldier>()?.Die(_config.DieDuration);
        }

        private void OnSoldierDied(Soldier soldier)
        {
            soldier.Died -= OnSoldierDied;
            SoldierRunner? deadRunner = soldier.GetComponent<SoldierRunner>();
            if (deadRunner != null)
            {
                deadRunner.Fell -= OnTroopFell;
            }

            TroopPickupTrigger? trigger = soldier.GetComponent<TroopPickupTrigger>();
            if (trigger != null)
            {
                trigger.enabled = false;
            }

            _troops.Remove(soldier);
            _eventBus.Publish(new TroopCountChanged(_troops.Count));
            _eventBus.Publish(new SoldierLost(soldier.transform.position, soldier.gameObject));
            if (soldier == _lead)
            {
                foreach (Soldier troop in _troops)
                {
                    troop.GetComponent<SoldierRunner>()?.StopRunning();
                }
                LeadDied?.Invoke();
            }
            if (_troops.Count == 0)
            {
                if (!_wiped)
                {
                    _wiped = true;
                    _eventBus.Publish(new SquadWipe());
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
                    troop == anchor || i == 0
                        ? 0f
                        : _config.ClusterOffsets[(i - 1) % _config.ClusterOffsets.Length].x);

                CapsuleCollider2D? collider = troop.GetComponent<CapsuleCollider2D>();
                if (collider == null)
                {
                    continue;
                }

                for (int j = i + 1; j < _troops.Count; j++)
                {
                    CapsuleCollider2D? other = _troops[j].GetComponent<CapsuleCollider2D>();
                    if (other != null)
                    {
                        Physics2D.IgnoreCollision(collider, other, true);
                    }
                }
            }
        }

        private const float GroundProbeDistance = 2f;
        private const float GroundProbeLift = 0.5f;
        private static readonly LayerMask GroundLayerMask = 1 << 3;

        private float SpawnXFor()
        {
            Transform head = Head ?? transform;
            return head.position.x + _config.ClusterOffsets[_troops.Count % _config.ClusterOffsets.Length].x;
        }

        private const float GroundScanStep = 0.25f;

        private bool TryFindSpawnGround(float referenceY, Transform head, out Vector2 grounded)
        {
            float spawnX = SpawnXFor();
            float headX = head.position.x;
            float step = GroundScanStep * Mathf.Sign(headX - spawnX);

            for (float x = spawnX; step == 0f || (step > 0f ? x <= headX : x >= headX); x += step)
            {
                if (TryGroundAt(x, referenceY, out grounded))
                {
                    return true;
                }

                if (step == 0f)
                {
                    break;
                }
            }

            grounded = default;
            return false;
        }

        private static bool TryGroundAt(float spawnX, float referenceY, out Vector2 grounded)
        {
            Vector2 origin = new Vector2(spawnX, referenceY + GroundProbeLift);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, GroundProbeDistance, GroundLayerMask);
            grounded = hit.collider != null ? hit.point : origin;
            return hit.collider != null;
        }

        private Soldier? FindAnchor()
        {
            return _troops.Count > 0 ? _troops[0] : null;
        }
    }
}


