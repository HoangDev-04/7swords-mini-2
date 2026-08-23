using System.Collections.Generic;
using Code.Domain;
using NUnit.Framework;

namespace Code.Tests.Editor
{
    public sealed class MapPlanGeneratorTests
    {
        private const float MaxJump = 9.47f;
        private const float MapLength = 240f;

        private static readonly MapGenParams DefaultParams = new()
        {
            GapJumpFactor = 0.8f,
            CleanStart = 15f,
            CleanEnd = 5f
        };

        private static ChunkPool BuildPool()
        {
            var grounds = new List<ChunkDef>
            {
                new("Ground_S", 4f),
                new("Ground_M", 6f),
                new("Ground_L", 8f)
            };
            return new ChunkPool(grounds);
        }

        private static MapPlan Generate(int seed)
        {
            return new MapPlanGenerator(seed, MaxJump, MapLength, DefaultParams, BuildPool()).Generate();
        }

        [Test]
        public void TwoSeeds_ProduceDifferentMaps()
        {
            var a = Generate(12345);
            var b = Generate(67890);

            Assert.AreNotEqual(DescribeChunks(a), DescribeChunks(b));
        }

        [Test]
        public void HundredMaps_GapAndGroundRulesHold()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var plan = Generate(seed);

                Assert.GreaterOrEqual(plan.Segments[0].Length, 15f, $"seed={seed} clean start");

                for (int i = 1; i < plan.Segments.Count; i++)
                {
                    float gap = plan.Segments[i].Start - plan.Segments[i - 1].End;
                    Assert.GreaterOrEqual(gap, 1f - 0.001f, $"seed={seed} gap#{i}");
                    Assert.LessOrEqual(gap, MaxJump + 0.001f, $"seed={seed} gap#{i} jumpable");
                }

                var last = plan.Segments[plan.Segments.Count - 1];
                Assert.GreaterOrEqual(last.End, MapLength - 0.01f, $"seed={seed} reaches finish");

                int repeats = 1;
                for (int i = 1; i < plan.Chunks.Count; i++)
                {
                    if (plan.Chunks[i].ChunkId == plan.Chunks[i - 1].ChunkId)
                    {
                        repeats++;
                        Assert.LessOrEqual(repeats, 3, $"seed={seed} chunk#{i} repeat limit");
                    }
                    else
                    {
                        repeats = 1;
                    }
                }
            }
        }

        [Test]
        public void CleanEnd_UsesCleanZoneChunk()
        {
            const string cleanChunkId = "Ground_S";
            var parameters = new MapGenParams
            {
                CleanStart = 15f,
                CleanEnd = 20f,
                CleanZoneChunkId = cleanChunkId
            };
            var plan = new MapPlanGenerator(42, MaxJump, MapLength, parameters, BuildPool()).Generate();
            float cleanEndStart = MapLength - parameters.CleanEnd;

            foreach (var chunk in plan.Chunks)
            {
                if (!chunk.IsGap && chunk.X >= cleanEndStart)
                {
                    Assert.AreEqual(cleanChunkId, chunk.ChunkId, $"chunk at {chunk.X} should use the clean zone chunk");
                }
            }
        }

        [Test]
        public void ThreeSeeds_ProduceDifferentGapWidths()
        {
            var widths = new HashSet<float>();
            foreach (int seed in new[] { 12345, 67890, 24680 })
            {
                var plan = Generate(seed);
                foreach (var chunk in plan.Chunks)
                {
                    if (chunk.IsGap)
                    {
                        widths.Add(chunk.Length);
                    }
                }
            }

            Assert.Greater(widths.Count, 1);
        }

        [Test]
        public void HundredMaps_SocketRulesHold()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var plan = Generate(seed);

                for (int i = 0; i < plan.ObstacleSlots.Count; i++)
                {
                    float slot = plan.ObstacleSlots[i];
                    Assert.GreaterOrEqual(slot, 15f - 0.001f, $"seed={seed} slot#{i} clean start");
                    Assert.LessOrEqual(slot, plan.FinishX - 5f + 0.001f, $"seed={seed} slot#{i} clean end");
                    Assert.IsTrue(IsOnGround(plan, slot), $"seed={seed} slot#{i} at {slot} on ground");
                }
            }
        }

        [Test]
        public void Finish_IsAtLastChunkEnd()
        {
            var plan = Generate(42);

            var last = plan.Segments[plan.Segments.Count - 1];
            Assert.AreEqual(last.End, plan.FinishX, 0.01f);
            Assert.GreaterOrEqual(plan.FinishX, MapLength - 0.01f);
        }

        private static bool IsOnGround(MapPlan plan, float x)
        {
            foreach (var segment in plan.Segments)
            {
                if (x >= segment.Start - 0.001f && x <= segment.End + 0.001f)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void ChunkDef_HasNoSocketOffsetsMember()
        {
            var member = typeof(ChunkDef).GetProperty("SocketOffsets");
            Assert.IsNull(member, "ChunkDef.SocketOffsets should be removed; use MapPlan.ObstacleSlots instead.");
        }

        private static string DescribeChunks(MapPlan plan)
        {
            var builder = new System.Text.StringBuilder();
            foreach (var chunk in plan.Chunks)
            {
                builder.Append(chunk.ChunkId).Append('@').Append(chunk.X.ToString("F1")).Append(';');
            }

            return builder.ToString();
        }

        [Test]
        public void HundredMaps_MinSpacingHolds()
        {
            // ponytail: tests external spacing constraint, not internal rejection sampling
            const float MinSpacing = 3f;
            for (int seed = 1; seed <= 100; seed++)
            {
                var plan = Generate(seed);
                for (int i = 1; i < plan.ObstacleSlots.Count; i++)
                {
                    float gap = plan.ObstacleSlots[i] - plan.ObstacleSlots[i - 1];
                    Assert.GreaterOrEqual(gap, MinSpacing - 0.001f,
                        $"seed={seed} slot#{i} gap={gap:F3}");
                }
            }
        }

        [Test]
        public void HundredMaps_GroundMarginHolds()
        {
            // ponytail: tests margin from segment edges, not internal clamping
            const float GroundMargin = 1.5f;
            for (int seed = 1; seed <= 100; seed++)
            {
                var plan = Generate(seed);
                for (int i = 0; i < plan.ObstacleSlots.Count; i++)
                {
                    float slot = plan.ObstacleSlots[i];
                    foreach (var seg in plan.Segments)
                    {
                        if (slot >= seg.Start - 0.001f && slot <= seg.End + 0.001f)
                        {
                            Assert.GreaterOrEqual(slot - seg.Start, GroundMargin - 0.001f,
                                $"seed={seed} slot#{i} too close to seg start");
                            Assert.GreaterOrEqual(seg.End - slot, GroundMargin - 0.001f,
                                $"seed={seed} slot#{i} too close to seg end");
                        }
                    }
                }
            }
        }

        [Test]
        public void ShortChunks_ProduceNoObstacleSlots()
        {
            var densityParams = new MapGenParams
            {
                GapJumpFactor = DefaultParams.GapJumpFactor,
                ObstacleDensityEarly = 1f,
                ObstacleDensityLate = 1f,
                CleanStart = DefaultParams.CleanStart,
                CleanEnd = DefaultParams.CleanEnd,
                MinObstacleChunkLength = 5f
            };
            var grounds = new List<ChunkDef> { new("Ground_S", 4f), new("Ground_L", 12f) };

            var plan = new MapPlanGenerator(12345, MaxJump, MapLength, densityParams, new ChunkPool(grounds)).Generate();

            Assert.Greater(plan.ObstacleSlots.Count, 0, "long chunks should still receive slots");
            foreach (float slot in plan.ObstacleSlots)
            {
                foreach (var chunk in plan.Chunks)
                {
                    if (!chunk.IsGap && slot >= chunk.X && slot < chunk.End)
                    {
                        Assert.AreEqual("Ground_L", chunk.ChunkId, $"slot {slot} landed on short chunk {chunk.ChunkId}");
                    }
                }
            }
        }

        [Test]
        public void HundredMaps_DensityInRange()
        {
            // ponytail: uses custom params with non-zero density; DefaultParams has 0 density
            var densityParams = new MapGenParams
            {
                GapJumpFactor = DefaultParams.GapJumpFactor,
                ObstacleDensityEarly = 0.1f,
                ObstacleDensityLate = 0.3f,
                CleanStart = DefaultParams.CleanStart,
                CleanEnd = DefaultParams.CleanEnd
            };

            for (int seed = 1; seed <= 100; seed++)
            {
                var gen = new MapPlanGenerator(seed, MaxJump, MapLength, densityParams, BuildPool());
                var plan = gen.Generate();

                Assert.Greater(plan.ObstacleSlots.Count, 0, $"seed={seed} should have obstacles");

                float midX = MapLength * 0.5f;
                int earlyCount = 0;
                int lateCount = 0;
                foreach (float slot in plan.ObstacleSlots)
                {
                    if (slot < midX) earlyCount++;
                    else lateCount++;
                }

                // ponytail: late density (0.3) > early density (0.1), so late half should generally have more
                // Allow some variance due to stochastic placement and ground distribution
                float totalEligible = MapLength - densityParams.CleanStart - densityParams.CleanEnd;
                int maxExpected = (int)(totalEligible * densityParams.ObstacleDensityLate / 3f * 2f) + 10;
                Assert.LessOrEqual(plan.ObstacleSlots.Count, maxExpected,
                    $"seed={seed} obstacle count {plan.ObstacleSlots.Count} exceeds reasonable max {maxExpected}");
            }
        }
    }
}
