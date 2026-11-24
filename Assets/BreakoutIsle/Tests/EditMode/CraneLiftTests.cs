using BreakoutIsle.Gameplay;
using NUnit.Framework;

namespace BreakoutIsle.Tests
{
    public sealed class CraneLiftTests
    {
        [Test]
        public void LiftOffset_StartsOnTheGround_EasesUp_AndStopsAtHeight()
        {
            Assert.That(CraneLift.LiftOffset(0f, 2f, 2.6f), Is.EqualTo(0f));
            Assert.That(CraneLift.LiftOffset(1f, 2f, 2.6f), Is.EqualTo(1.3f).Within(1e-4f), "Halfway in time is halfway up.");
            Assert.That(CraneLift.LiftOffset(0.2f, 2f, 2.6f), Is.LessThan(0.26f), "Eases in: slower than linear at the start.");
            Assert.That(CraneLift.LiftOffset(2f, 2f, 2.6f), Is.EqualTo(2.6f).Within(1e-4f));
            Assert.That(CraneLift.LiftOffset(5f, 2f, 2.6f), Is.EqualTo(2.6f).Within(1e-4f), "Never overshoots.");
        }
    }
}
