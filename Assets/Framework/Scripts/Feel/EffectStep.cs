using System;
using UnityEngine;

namespace Framework.Feel
{
    [Serializable]
    public abstract class EffectStep
    {
        [Min(0f)] public float Delay;
    }

    [Serializable]
    public sealed class HitStopStep : EffectStep
    {
        [Min(0f)] public float Duration = 0.08f;
        [Range(0f, 1f)] public float TimeScale = 0.05f;
    }

    [Serializable]
    public sealed class ScreenShakeStep : EffectStep
    {
        [Min(0f)] public float Duration = 0.2f;
        [Min(0f)] public float Strength = 0.3f;
        [Min(0f)] public float Frequency = 25f;
    }

    [Serializable]
    public sealed class HitFlashStep : EffectStep
    {
        public Color FlashColor = Color.white;
        [Min(0f)] public float Duration = 0.1f;
    }

    [Serializable]
    public sealed class KnockbackStep : EffectStep
    {
        public Vector2 Direction = new(1f, 0.5f);
        [Min(0f)] public float Force = 5f;
    }

    [Serializable]
    public sealed class SquashStretchStep : EffectStep
    {
        public Vector3 Scale = new(1.2f, 0.8f, 1f);
        [Min(0f)] public float Duration = 0.15f;
    }

    [Serializable]
    public sealed class ParticlesStep : EffectStep
    {
        public ParticleSystem Prefab;
    }

    [Serializable]
    public sealed class SoundStep : EffectStep
    {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
    }
}
