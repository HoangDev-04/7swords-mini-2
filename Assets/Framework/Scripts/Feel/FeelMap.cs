using System;
using System.Collections.Generic;
using UnityEngine;

namespace Framework.Feel
{
    [CreateAssetMenu(menuName = "Feel/Feel Map", fileName = "FeelMap")]
    public sealed class FeelMap : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Full name of the feel event struct, e.g. Code.Domain.Events.HitLanded")]
            public string EventTypeName = "";

            public Feedback Feedback = null!;
        }

        [SerializeField] private List<Entry> _entries = new();

        public bool TryResolve<TEvent>(out Feedback feedback) where TEvent : struct
        {
            var typeName = typeof(TEvent).FullName;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry != null && entry.EventTypeName == typeName && entry.Feedback != null)
                {
                    feedback = entry.Feedback;
                    return true;
                }
            }

            feedback = null!;
            return false;
        }
    }
}
