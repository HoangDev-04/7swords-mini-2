using System.Collections.Generic;
using UnityEngine;

namespace Code.Presentation.Map
{
    public sealed class DistancePath
    {
        private readonly List<Vector2> _points = new();
        private readonly List<float> _cumulative = new();
        private readonly float _maxMeters;

        public DistancePath(float maxMeters)
        {
            _maxMeters = maxMeters;
        }

        public float HeadDistance => _cumulative.Count > 0 ? _cumulative[^1] : 0f;

        public void Append(Vector2 position)
        {
            if (_points.Count > 0)
            {
                float delta = Vector2.Distance(position, _points[^1]);
                if (delta < 0.0001f)
                {
                    return;
                }

                _cumulative.Add(_cumulative[^1] + delta);
            }
            else
            {
                _cumulative.Add(0f);
            }

            _points.Add(position);
            Trim();
        }

        public Vector2 Sample(float distanceBack)
        {
            if (_points.Count == 0)
            {
                return Vector2.zero;
            }

            float target = HeadDistance - distanceBack;
            if (target <= 0f)
            {
                return _points[0];
            }

            int low = 0;
            int high = _cumulative.Count - 1;
            while (low < high - 1)
            {
                int mid = (low + high) / 2;
                if (_cumulative[mid] <= target)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            float span = _cumulative[high] - _cumulative[low];
            float t = span > 0f ? (target - _cumulative[low]) / span : 0f;
            return Vector2.LerpUnclamped(_points[low], _points[high], t);
        }

        public void Truncate(float distanceBack)
        {
            if (_points.Count == 0)
            {
                return;
            }

            float target = HeadDistance - distanceBack;
            if (target <= 0f)
            {
                return;
            }

            Vector2 head = Sample(distanceBack);

            int keep = 0;
            while (keep < _points.Count && _cumulative[keep] <= target)
            {
                keep++;
            }

            int removeCount = _points.Count - keep;
            if (removeCount > 0)
            {
                _points.RemoveRange(keep, removeCount);
                _cumulative.RemoveRange(keep, removeCount);
            }

            Append(head);
        }

        private void Trim()
        {
            float cutoff = HeadDistance - _maxMeters;
            int keepFrom = 0;
            while (keepFrom < _points.Count - 2 && _cumulative[keepFrom + 1] < cutoff)
            {
                keepFrom++;
            }

            if (keepFrom > 256)
            {
                _points.RemoveRange(0, keepFrom);
                _cumulative.RemoveRange(0, keepFrom);
            }
        }
    }
}
