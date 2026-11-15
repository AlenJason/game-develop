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
