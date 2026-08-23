using System;
using System.Collections.Generic;

namespace Code.Domain
{
    public struct MapGenParams
    {
        public float GapJumpFactor;
        public float ObstacleDensityEarly;
        public float ObstacleDensityLate;
        public float CleanStart;
        public float CleanEnd;
        public string CleanZoneChunkId;
        public float MinObstacleChunkLength;
    }

    public readonly struct ChunkPlacement
    {
        public ChunkPlacement(string chunkId, bool isGap, float x, float length)
        {
            ChunkId = chunkId;
            IsGap = isGap;
            X = x;
            Length = length;
        }

        public string ChunkId { get; }
        public bool IsGap { get; }
        public float X { get; }
        public float Length { get; }
        public float End => X + Length;
    }

    public sealed class MapPlan
    {
        public MapPlan(IReadOnlyList<GroundSegment> segments, IReadOnlyList<float> obstacleSlots, float finishX, IReadOnlyList<ChunkPlacement> chunks)
        {
            Segments = segments;
            ObstacleSlots = obstacleSlots;
            FinishX = finishX;
            Chunks = chunks;
        }

        public IReadOnlyList<GroundSegment> Segments { get; }
        public IReadOnlyList<float> ObstacleSlots { get; }
        public float FinishX { get; }
        public IReadOnlyList<ChunkPlacement> Chunks { get; }
    }

    public readonly struct GroundSegment
    {
        public GroundSegment(float start, float end)
        {
            Start = start;
            End = end;
        }

        public float Start { get; }
        public float End { get; }
        public float Length => End - Start;
    }

    public sealed class ChunkDef
    {
        public ChunkDef(string id, float length)
        {
            Id = id;
            Length = length;
        }

        public string Id { get; }
        public float Length { get; }
    }

    public sealed class ChunkPool
    {
        public ChunkPool(IReadOnlyList<ChunkDef> grounds)
        {
            Grounds = grounds;
        }

        public IReadOnlyList<ChunkDef> Grounds { get; }
    }

    public sealed class MapPlanGenerator
    {
        private const int MaxConsecutiveRepeats = 3;

        private readonly Random _random;
        private readonly float _maxJumpDistance;
        private readonly float _mapLength;
        private readonly MapGenParams _config;
        private readonly ChunkPool _pool;

        public MapPlanGenerator(int seed, float maxJumpDistance, float mapLength, MapGenParams config, ChunkPool pool)
        {
            _random = new Random(seed);
            _maxJumpDistance = maxJumpDistance;
            _mapLength = mapLength;
            _config = config;
            _pool = pool;
        }

        public MapPlan Generate()
        {
            const float minGap = 1f;
            float maxGap = _maxJumpDistance;
            if (_pool.Grounds.Count == 0)
            {
                throw new InvalidOperationException("ChunkPool must contain at least one ground.");
            }

            if (maxGap < minGap)
            {
                throw new InvalidOperationException("Max jump distance must be at least the minimum gap width.");
            }

            float minimumGroundLength = _pool.Grounds[0].Length;
            foreach (var ground in _pool.Grounds)
            {
                minimumGroundLength = Math.Min(minimumGroundLength, ground.Length);
            }

            var chunks = new List<ChunkPlacement>();
            var segments = new List<GroundSegment>();
            var obstacleSlots = new List<float>();
            string lastGroundId = null;
            int repeats = 0;
            float x = 0f;

            while (x < _mapLength)
            {
                float segmentStart = x;
                do
                {
                    var ground = PickGround(ref lastGroundId, ref repeats, x);
                    chunks.Add(Place(ground, false, x, obstacleSlots));
                    x += ground.Length;
                }
                while (x < _mapLength && x < _config.CleanStart);

                if (x >= _mapLength)
                {
                    segments.Add(new GroundSegment(segmentStart, x));
                    break;
                }

                float gapLimit = Math.Min(maxGap, _mapLength - x - minimumGroundLength);
                if (gapLimit < minGap)
                {
                    while (x < _mapLength)
                    {
                        var ground = PickGround(ref lastGroundId, ref repeats, x);
                        chunks.Add(Place(ground, false, x, obstacleSlots));
                        x += ground.Length;
                    }

                    segments.Add(new GroundSegment(segmentStart, x));
                    break;
                }

                segments.Add(new GroundSegment(segmentStart, x));
                float gapLength = minGap + (float)_random.NextDouble() * (gapLimit - minGap);
                chunks.Add(new ChunkPlacement(string.Empty, true, x, gapLength));
                x += gapLength;
            }

            return new MapPlan(segments, obstacleSlots, x, chunks);
        }

        private ChunkDef PickGround(ref string lastId, ref int repeats, float x)
        {
            bool inCleanZone = x < _config.CleanStart || x >= _mapLength - _config.CleanEnd;
            if (inCleanZone && !string.IsNullOrEmpty(_config.CleanZoneChunkId))
            {
                foreach (var ground in _pool.Grounds)
                {
                    if (ground.Id == _config.CleanZoneChunkId)
                    {
                        lastId = ground.Id;
                        repeats = 1;
                        return ground;
                    }
                }
            }

            ChunkDef pick = _pool.Grounds[_random.Next(_pool.Grounds.Count)];
            if (pick.Id == lastId)
            {
                if (repeats >= MaxConsecutiveRepeats)
                {
                    int index = _random.Next(_pool.Grounds.Count - 1);
                    for (int i = 0; i < _pool.Grounds.Count; i++)
                    {
                        if (_pool.Grounds[i].Id == lastId)
                        {
                            if (i <= index)
                            {
                                index++;
                            }

                            break;
                        }
                    }

                    pick = _pool.Grounds[index];
                    repeats = 1;
                }
                else
                {
                    repeats++;
                }
            }
            else
            {
                repeats = 1;
            }

            lastId = pick.Id;
            return pick;
        }

        private ChunkPlacement Place(ChunkDef def, bool isGap, float x, List<float> obstacleSlots)
        {
            const float GroundMargin = 1.5f;
            const float MinSpacing = 3f;

            if (isGap)
            {
                return new ChunkPlacement(def.Id, true, x, def.Length);
            }

            if (def.Length < _config.MinObstacleChunkLength)
            {
                return new ChunkPlacement(def.Id, false, x, def.Length);
            }

            float segStart = x + GroundMargin;
            float segEnd = x + def.Length - GroundMargin;
            float cleanEndX = _mapLength - _config.CleanEnd;
            if (segStart < _config.CleanStart) segStart = _config.CleanStart;
            if (segEnd > cleanEndX) segEnd = cleanEndX;

            float eligibleLength = segEnd - segStart;
            if (eligibleLength <= 0f)
            {
                return new ChunkPlacement(def.Id, false, x, def.Length);
            }

            float t = Math.Min(1f, Math.Max(0f, (x + def.Length * 0.5f) / (_mapLength * 0.5f)));
            float density = _config.ObstacleDensityEarly + (_config.ObstacleDensityLate - _config.ObstacleDensityEarly) * t;
            int attempts = Math.Max(1, (int)(eligibleLength * density / MinSpacing * 2));

            var accepted = new List<float>();
            for (int i = 0; i < attempts; i++)
            {
                float candidate = segStart + (float)_random.NextDouble() * eligibleLength;
                bool valid = true;
                for (int j = 0; j < accepted.Count; j++)
                {
                    if (Math.Abs(candidate - accepted[j]) < MinSpacing)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    accepted.Add(candidate);
                }
            }

            accepted.Sort();
            for (int i = 0; i < accepted.Count; i++)
            {
                obstacleSlots.Add(accepted[i]);
            }

            return new ChunkPlacement(def.Id, false, x, def.Length);
        }
    }
}
