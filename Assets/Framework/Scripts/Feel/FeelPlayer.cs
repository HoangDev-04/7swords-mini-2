using Framework.Infrastructure.Pooling;
using Cysharp.Threading.Tasks;
using LitMotion;
using Reflex.Attributes;
using Unity.Cinemachine;
using UnityEngine;

namespace Framework.Feel
{
    public sealed class FeelPlayer : MonoBehaviour, IFeelPlayer
    {
        [Inject] private PoolService _poolService = null!;

        [SerializeField] private AudioSource _audioSource = null!;
        [SerializeField] private CinemachineImpulseSource _impulseSource = null!;

        private float _previousTimeScale = 1f;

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
            if (_impulseSource == null)
            {
                return;
            }

            _impulseSource.DefaultVelocity = new Vector3(1f, 0.5f, 0f) * (step.Strength * intensity);
            _impulseSource.ImpulseDefinition.TimeEnvelope.SustainTime = 0f;
            _impulseSource.ImpulseDefinition.TimeEnvelope.DecayTime = step.Duration;
            _impulseSource.GenerateImpulse();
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
