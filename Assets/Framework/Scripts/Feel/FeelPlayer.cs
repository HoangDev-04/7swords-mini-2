using Framework.Infrastructure.Pooling;
using Cysharp.Threading.Tasks;
using LitMotion;
using Reflex.Attributes;
using UnityEngine;

namespace Framework.Feel
{
    public sealed class FeelPlayer : MonoBehaviour, IFeelPlayer
    {
        [Inject] private PoolService _poolService = null!;

        [SerializeField] private Camera _camera = null!;
        [SerializeField] private AudioSource _audioSource = null!;

        private float _previousTimeScale = 1f;
        private Transform _shakeTarget;
        private Vector3 _shakeBasePosition;

        private void Awake()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera != null)
            {
                var brainDriven = _camera.GetComponent("CinemachineBrain") != null;
                _shakeTarget = brainDriven && _camera.transform.parent != null
                    ? _camera.transform.parent
                    : _camera.transform;
                _shakeBasePosition = _shakeTarget.localPosition;
            }
        }

        public void PlayStep(EffectStep step, FeelContext context)
        {
            switch (step)
            {
                case HitStopStep hitStop:
                    HitStop(hitStop).Forget();
                    break;
                case ScreenShakeStep shake:
                    ScreenShake(shake, context.Intensity);
                    break;
                case HitFlashStep flash:
                    HitFlash(flash, context.Target);
                    break;
                case KnockbackStep knockback:
                    Knockback(knockback, context);
                    break;
                case SquashStretchStep squash:
                    SquashStretch(squash, context.Target);
                    break;
                case ParticlesStep particles:
                    PlayParticles(particles, context.Position);
                    break;
                case SoundStep sound:
                    PlaySound(sound, context.Position);
                    break;
            }
        }

        private async UniTaskVoid HitStop(HitStopStep step)
        {
            _previousTimeScale = Time.timeScale;
            Time.timeScale = step.TimeScale;
            await UniTask.Delay(System.TimeSpan.FromSeconds(step.Duration), Cysharp.Threading.Tasks.DelayType.UnscaledDeltaTime);
            Time.timeScale = _previousTimeScale;
        }

        private void ScreenShake(ScreenShakeStep step, float intensity)
        {
            if (_shakeTarget == null)
            {
                return;
            }

            var strength = step.Strength * intensity;
            LMotion.Create(0f, 1f, step.Duration)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(elapsed =>
                {
                    var decay = 1f - elapsed;
                    var offset = new Vector3(
                        (Mathf.PerlinNoise(Time.unscaledTime * step.Frequency, 0f) - 0.5f) * 2f,
                        (Mathf.PerlinNoise(0f, Time.unscaledTime * step.Frequency) - 0.5f) * 2f,
                        0f) * strength * decay;
                    _shakeTarget.localPosition = _shakeBasePosition + offset;
                })
                .AddTo(this);
        }

        private void HitFlash(HitFlashStep step, GameObject target)
        {
            if (target == null)
            {
                return;
            }

            var renderer = target.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null)
            {
                return;
            }

            var original = renderer.color;
            LMotion.Create(0f, 1f, step.Duration)
                .Bind(t => renderer.color = Color.Lerp(step.FlashColor, original, t))
                .AddTo(this);
        }

        private void Knockback(KnockbackStep step, FeelContext context)
        {
            if (context.Target == null)
            {
                return;
            }

            var body = context.Target.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                return;
            }

            body.AddForce(step.Direction.normalized * step.Force * context.Intensity, ForceMode2D.Impulse);
        }

        private void SquashStretch(SquashStretchStep step, GameObject target)
        {
            if (target == null)
            {
                return;
            }

            var original = target.transform.localScale;
            LMotion.Create(0f, 1f, step.Duration)
                .WithEase(Ease.OutBack)
                .Bind(t => target.transform.localScale = Vector3.Lerp(step.Scale, original, t))
                .AddTo(this);
        }

        private void PlayParticles(ParticlesStep step, Vector3 position)
        {
            if (step.Prefab == null)
            {
                return;
            }

            var go = _poolService.Get(step.Prefab.gameObject, position, Quaternion.identity, BindPooledParticle);
            var ps = go.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
            }
        }

        private void BindPooledParticle(GameObject go)
        {
            var pooled = go.GetComponent<IPooledParticle>();
            if (pooled != null)
                pooled.SetReleaseCallback(_poolService.Release);
        }

        private void PlaySound(SoundStep step, Vector3 position)
        {
            if (step.Clip == null)
            {
                return;
            }

            if (_audioSource != null)
            {
                _audioSource.PlayOneShot(step.Clip, step.Volume);
            }
            else
            {
                AudioSource.PlayClipAtPoint(step.Clip, position, step.Volume);
            }
        }
    }
}
