using Code.Presentation.Map;
using NUnit.Framework;
using UnityEngine;

namespace Code.Tests.Editor
{
    public sealed class DistancePathTests
    {
        [Test]
        public void Sample_Head_ReturnsLastPoint()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(2f, 0f));

            Assert.AreEqual(2f, path.HeadDistance, 0.0001f);
            Assert.AreEqual(new Vector2(2f, 0f), path.Sample(0f));
        }

        [Test]
        public void Sample_BackDistance_InterpolatesAlongPath()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(1f, 0f));
            path.Append(new Vector2(1f, 1f));

            Vector2 sample = path.Sample(1.5f);

            Assert.AreEqual(0.5f, sample.x, 0.0001f);
            Assert.AreEqual(0f, sample.y, 0.0001f);
        }

        [Test]
        public void Sample_BeyondStart_ClampsToFirstPoint()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(1f, 0f));

            Assert.AreEqual(new Vector2(0f, 0f), path.Sample(99f));
        }

        [Test]
        public void EqualSpacingAlongStraightLine_MapsToPositions()
        {
            var path = new DistancePath(10f);
            for (int i = 0; i <= 10; i++)
            {
                path.Append(new Vector2(i * 0.5f, 0f));
            }

            Assert.AreEqual(4.1f, path.Sample(0.9f).x, 0.0001f);
            Assert.AreEqual(2.7f, path.Sample(2.3f).x, 0.0001f);
        }

        [Test]
        public void Trim_DropsOldPoints_KeepsRecentWindow()
        {
            var path = new DistancePath(2f);
            for (int i = 0; i <= 100; i++)
            {
                path.Append(new Vector2(i * 0.5f, 0f));
            }

            Vector2 recent = path.Sample(1f);
            Assert.AreEqual(49f, recent.x, 0.001f);
            Assert.AreEqual(50f, path.HeadDistance, 0.001f);
        }

        [Test]
        public void Append_DuplicatePoint_IsIgnored()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(1f, 1f));
            path.Append(new Vector2(1f, 1f));

            Assert.AreEqual(0f, path.HeadDistance, 0.0001f);
        }

        [Test]
        public void Truncate_CutsFallArc_HeadAtBackDistance()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(3f, 0f));
            path.Append(new Vector2(3f, -4f));

            path.Truncate(4f);

            Assert.AreEqual(3f, path.HeadDistance, 0.0001f);
            Assert.AreEqual(new Vector2(3f, 0f), path.Sample(0f));
            Assert.AreEqual(new Vector2(2f, 0f), path.Sample(1f));
        }

        [Test]
        public void Truncate_MidSegment_InterpolatesNewHead()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(2f, 0f));

            path.Truncate(0.5f);

            Assert.AreEqual(1.5f, path.HeadDistance, 0.0001f);
            Assert.AreEqual(new Vector2(1.5f, 0f), path.Sample(0f));
        }

        [Test]
        public void Truncate_ZeroOrBeyondStart_IsNoOp()
        {
            var path = new DistancePath(10f);
            path.Append(new Vector2(0f, 0f));
            path.Append(new Vector2(2f, 0f));

            path.Truncate(0f);
            Assert.AreEqual(2f, path.HeadDistance, 0.0001f);

            path.Truncate(99f);
            Assert.AreEqual(2f, path.HeadDistance, 0.0001f);
            Assert.AreEqual(new Vector2(2f, 0f), path.Sample(0f));
        }
    }
}
