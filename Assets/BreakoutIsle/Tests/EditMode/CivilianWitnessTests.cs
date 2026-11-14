using BreakoutIsle.Gameplay;
using NUnit.Framework;

namespace BreakoutIsle.Tests
{
    public sealed class CivilianWitnessTests
    {
        [TestCase("prison", false, false, true)]
        [TestCase("civilian", false, false, false)]
        [TestCase("civilian", true, false, true)]
        [TestCase("civilian", false, true, true)]
        public void Disguise_OnlyCancelsOutfitSuspicion(string outfit, bool sprinting, bool threw, bool expected)
        {
            Assert.That(WitnessMath.IsSuspicious(outfit, sprinting, threw), Is.EqualTo(expected));
        }

        [Test]
        public void Alarm_NeedsTwoSecondsOfContinuousSight()
        {
            var t = 0f;
            for (var i = 0; i < 19; i++) t = WitnessMath.Tick(t, true, 0.1f);
            Assert.That(WitnessMath.ShouldAlarm(t), Is.False, "1.9 s must not alarm");
            t = WitnessMath.Tick(t, true, 0.1f);
            Assert.That(WitnessMath.ShouldAlarm(t), Is.True, "2.0 s must alarm");
        }

        [Test]
        public void LosingSight_ResetsTheTimer()
        {
            var t = WitnessMath.Tick(0f, true, 1.5f);
            t = WitnessMath.Tick(t, false, 0.1f);
            t = WitnessMath.Tick(t, true, 1f);
            Assert.That(WitnessMath.ShouldAlarm(t), Is.False);
        }
    }
}
