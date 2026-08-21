using System;
using System.Collections.Generic;
using Framework.Domain.Contracts;
using Framework.Domain.Events;
using Framework.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Framework.Editor.Tests
{
    public class FeelResolverTests
    {
        private readonly struct FakeEvent : IGameEvent
        {
        }

        private readonly struct OtherEvent : IGameEvent
        {
        }

        private sealed class FakeEventBus : IEventBus
        {
            public void Publish<TEvent>(TEvent gameEvent) where TEvent : struct, IGameEvent
            {
            }

            public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
            {
                return new NopDisposable();
            }
        }

        private sealed class NopDisposable : IDisposable
        {
            public void Dispose()
            {
            }
        }

        private sealed class RecordingPlayer : IFeelPlayer
        {
            public readonly List<EffectStep> Steps = new();
            public readonly List<FeelContext> Contexts = new();

            public void PlayStep(EffectStep step, FeelContext context)
            {
                Steps.Add(step);
                Contexts.Add(context);
            }
        }

        private static FeelMap CreateMap<TEvent>(Feedback feedback)
        {
            var map = ScriptableObject.CreateInstance<FeelMap>();
            var entry = new FeelMap.Entry
            {
                EventTypeName = typeof(TEvent).FullName,
                Feedback = feedback,
            };
            var entries = new List<FeelMap.Entry> { entry };
            typeof(FeelMap)
                .GetField("_entries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(map, entries);
            return map;
        }

        private static Feedback CreateFeedback(params EffectStep[] steps)
        {
            var feedback = ScriptableObject.CreateInstance<Feedback>();
            typeof(Feedback)
                .GetField("_steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(feedback, new List<EffectStep>(steps));
            return feedback;
        }

        [Test]
        public void Play_ResolvesFeedbackAndRunsEveryStepInOrder()
        {
            var first = new HitFlashStep { Delay = 0f };
            var second = new HitStopStep { Delay = 0f };
            var feedback = CreateFeedback(first, second);
            var map = CreateMap<FakeEvent>(feedback);
            var player = new RecordingPlayer();
            using var resolver = new FeelResolver(new FakeEventBus(), map, player);

            var target = new GameObject("Target");
            try
            {
                resolver.Play<FakeEvent>(new FeelContext(new Vector3(1f, 2f, 3f), target, 2f));

                Assert.AreEqual(2, player.Steps.Count);
                Assert.AreSame(first, player.Steps[0]);
                Assert.AreSame(second, player.Steps[1]);
                Assert.AreEqual(new Vector3(1f, 2f, 3f), player.Contexts[0].Position);
                Assert.AreSame(target, player.Contexts[0].Target);
                Assert.AreEqual(2f, player.Contexts[0].Intensity);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(target);
                ScriptableObject.DestroyImmediate(feedback);
                ScriptableObject.DestroyImmediate(map);
            }
        }

        [Test]
        public void Play_UnmappedEvent_DoesNothing()
        {
            var feedback = CreateFeedback(new HitStopStep { Delay = 0f });
            var map = CreateMap<OtherEvent>(feedback);
            var player = new RecordingPlayer();
            using var resolver = new FeelResolver(new FakeEventBus(), map, player);

            resolver.Play<FakeEvent>(new FeelContext(Vector3.zero));

            Assert.AreEqual(0, player.Steps.Count);
            ScriptableObject.DestroyImmediate(feedback);
            ScriptableObject.DestroyImmediate(map);
        }

        [Test]
        public void Play_SkipsNullSteps()
        {
            var step = new SoundStep { Delay = 0f };
            var feedback = CreateFeedback(null, step);
            var map = CreateMap<FakeEvent>(feedback);
            var player = new RecordingPlayer();
            using var resolver = new FeelResolver(new FakeEventBus(), map, player);

            resolver.Play<FakeEvent>(new FeelContext(Vector3.zero));

            Assert.AreEqual(1, player.Steps.Count);
            Assert.AreSame(step, player.Steps[0]);
            ScriptableObject.DestroyImmediate(feedback);
            ScriptableObject.DestroyImmediate(map);
        }

        [Test]
        public void Subscribe_RoutesEventThroughMapperToPlayer()
        {
            var step = new HitStopStep { Delay = 0f };
            var feedback = CreateFeedback(step);
            var map = CreateMap<FakeEvent>(feedback);
            var bus = new RoutingEventBus();
            var player = new RecordingPlayer();
            using var resolver = new FeelResolver(bus, map, player);

            resolver.Subscribe<FakeEvent>(_ => new FeelContext(new Vector3(4f, 5f, 6f), null, 3f));
            bus.Emit(new FakeEvent());

            Assert.AreEqual(1, player.Steps.Count);
            Assert.AreEqual(new Vector3(4f, 5f, 6f), player.Contexts[0].Position);
            Assert.AreEqual(3f, player.Contexts[0].Intensity);
            ScriptableObject.DestroyImmediate(feedback);
            ScriptableObject.DestroyImmediate(map);
        }

        private sealed class RoutingEventBus : IEventBus
        {
            private readonly List<Delegate> _handlers = new();

            public void Publish<TEvent>(TEvent gameEvent) where TEvent : struct, IGameEvent
            {
            }

            public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
            {
                _handlers.Add(handler);
                return new NopDisposable();
            }

            public void Emit<TEvent>(TEvent gameEvent) where TEvent : struct, IGameEvent
            {
                foreach (var handler in _handlers)
                {
                    if (handler is Action<TEvent> typed)
                    {
                        typed(gameEvent);
                    }
                }
            }
        }
    }
}
