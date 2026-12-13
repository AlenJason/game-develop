using BreakoutIsle.Gameplay;
using NUnit.Framework;

namespace BreakoutIsle.Tests
{
    public sealed class CivilianWitnessTests
    {
        [TestCase("prison", false, true)]
        [TestCase("civilian", false, false)]
        [TestCase("civilian", true, true)]
        public void Disguise_OnlyCancelsOutfitSuspicion(string outfit, bool threw, bool expected)
        {
            Assert.That(WitnessMath.IsSuspicious(outfit, threw), Is.EqualTo(expected));
        }

        [TestCase("prison", true)]
        [TestCase("civilian", false)]
        public void PrisonClothes_AreRecognisedOnSight(string outfit, bool recognised)
        {
            Assert.That(WitnessMath.IsRecognised(outfit), Is.EqualTo(recognised));
            var firstFrame = WitnessMath.Tick(0f, true, 1f / 30f);
            Assert.That(WitnessMath.ShouldAlarm(firstFrame, WitnessMath.IsRecognised(outfit)), Is.EqualTo(recognised),
                "Prison clothes alarm on the first frame in sight; a disguise needs 2 s of suspicious acting.");
            Assert.That(WitnessMath.ShouldAlarm(0f, true), Is.False, "Not in sight: no alarm.");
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
