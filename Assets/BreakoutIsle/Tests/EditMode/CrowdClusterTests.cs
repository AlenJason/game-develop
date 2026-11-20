using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Crowd clusters (Level 9): cover like a dark zone, walk their loop, and a firecracker pulls them over for ~8 s.</summary>
    public sealed class CrowdClusterTests
    {
        [Test]
        public void OnlyAFirecrackerWithinItsRadius_LuresTheCrowd()
        {
            Assert.That(CrowdMotion.HearsFirecracker(Vector2.zero, new Vector2(11f, 0f), 12f), Is.True);
            Assert.That(CrowdMotion.HearsFirecracker(Vector2.zero, new Vector2(13f, 0f), 12f), Is.False, "Too far away.");
            Assert.That(CrowdMotion.HearsFirecracker(Vector2.zero, new Vector2(2f, 0f), 8f), Is.False, "A can or stone is too quiet.");
        }

        [Test]
        public void WanderingCrowd_StrollsAndPausesInsideItsArea_AndReplaysTheSameWalkAfterReset()
        {
            var area = Rect.MinMaxRect(0f, 0f, 10f, 3f);
            var motion = new CrowdMotion(new Vector2(5f, 1f), null, 1f, area, seed: 7);
            var path = new System.Collections.Generic.List<Vector2>();
            int moving = 0, still = 0;
            for (var i = 0; i < 600; i++)
            {
                var p = motion.Tick(0.1f);
                path.Add(p);
                Assert.That(area.Contains(p) || p == new Vector2(5f, 1f), Is.True, $"left the area at {p}");
                if (motion.IsMoving) moving++; else still++;
            }
            Assert.That(moving, Is.GreaterThan(100), "It walks.");
            Assert.That(still, Is.GreaterThan(20), "It lingers between strolls.");
            Assert.That(Vector2.Distance(path[100], path[400]), Is.GreaterThan(0f), "Random targets, not one spot.");
            motion.Reset();
            for (var i = 0; i < 600; i++) Assert.That(motion.Tick(0.1f), Is.EqualTo(path[i]), "Seeded walk replays exactly.");
        }

        [Test]
        public void LuredCrowd_GoesToTheBlast_ThenWalksBackHomeAfterEightSeconds()
        {
            var motion = new CrowdMotion(Vector2.zero, null, 1f);
            Assert.That(motion.Hear(new Vector2(6f, 0f), 12f), Is.True);
            for (var t = 0f; t < 7.9f; t += 0.1f) motion.Tick(0.1f);
            Assert.That(motion.IsLured, Is.True);
            Assert.That(Vector2.Distance(motion.Position, new Vector2(6f, 0f)), Is.LessThan(0.01f), "The crowd gathers at the blast.");
            for (var t = 0f; t < 8f; t += 0.1f) motion.Tick(0.1f);
            Assert.That(motion.IsLured, Is.False);
            Assert.That(motion.Position.magnitude, Is.LessThan(0.01f), "The crowd walks back home afterwards.");
        }

        [Test]
        public void MovingCrowd_LoopsItsRoute_AndResetReturnsHome()
        {
            var route = new[] { new Vector2(2f, 0f), new Vector2(2f, 2f), Vector2.zero };
            var motion = new CrowdMotion(Vector2.zero, route, 1f);
            for (var i = 0; i < 25; i++) motion.Tick(0.1f);
            Assert.That(motion.Position.x, Is.EqualTo(2f).Within(0.01f));
            Assert.That(motion.Position.y, Is.GreaterThan(0.2f), "Reached the first corner and turned north.");
            motion.Hear(new Vector2(0f, 5f), 12f);
            motion.Reset();
            Assert.That(motion.Position, Is.EqualTo(Vector2.zero));
            Assert.That(motion.IsLured, Is.False);
        }

        [Test]
        public void PlayerInsideACrowd_IsDetectedLikeInADarkZone()
        {
            // The cluster is a DarkZone, so guards use the dark-zone sight range and rate.
            Assert.That(GuardDetectionMath.DetectionRate(4f, 6f, false, inDarkZone: true),
                Is.LessThan(GuardDetectionMath.DetectionRate(4f, 6f, false, inDarkZone: false)));
            Assert.That(GuardDetectionMath.DarkZoneSightRange, Is.LessThan(2f));
        }
    }
}
