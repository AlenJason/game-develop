using BreakoutIsle.Gameplay;
using NUnit.Framework;

namespace BreakoutIsle.Tests
{
    public sealed class FinaleCountdownTests
    {
        [Test]
        public void HudClock_ShowsMinutesAndSeconds_RoundingUp()
        {
            Assert.That(UI.GameHudController.FormatClock(60f), Is.EqualTo("1:00"));
            Assert.That(UI.GameHudController.FormatClock(42.3f), Is.EqualTo("0:43"));
            Assert.That(UI.GameHudController.FormatClock(0f), Is.EqualTo("0:00"));
        }

        [Test]
        public void Start_GivesExactlySixtySeconds()
        {
            var clock = new FinaleClock();
            Assert.That(clock.Running, Is.False);
            clock.Start();
            Assert.That(clock.Running, Is.True);
            Assert.That(clock.Remaining, Is.EqualTo(60f));
            Assert.That(clock.Tick(59.9f), Is.False);
            Assert.That(clock.Remaining, Is.EqualTo(0.1f).Within(1e-4f));
        }

        [Test]
        public void RunningOut_FiresOnce()
        {
            var clock = new FinaleClock();
            clock.Start();
            var fired = 0;
            for (var i = 0; i < 130; i++) if (clock.Tick(0.5f)) fired++;
            Assert.That(fired, Is.EqualTo(1));
            Assert.That(clock.Expired, Is.True);
            Assert.That(clock.Running, Is.False);
        }

        [Test]
        public void Retry_WithKeyHeld_RestartsAtSixty_AndEscapeStopsIt()
        {
            var clock = new FinaleClock();
            clock.Start();
            clock.Tick(60f);
            clock.Resync(gateOpened: true, escaped: false);
            Assert.That(clock.Running, Is.True);
            Assert.That(clock.Remaining, Is.EqualTo(60f));
            Assert.That(clock.Expired, Is.False);

            clock.Tick(10f);
            clock.Stop();
            Assert.That(clock.Tick(100f), Is.False, "A stopped clock never runs out.");
            Assert.That(clock.Remaining, Is.EqualTo(50f));

            clock.Resync(gateOpened: true, escaped: true);
            Assert.That(clock.Running, Is.False);
            clock.Resync(gateOpened: false, escaped: false);
            Assert.That(clock.Running, Is.False);
        }
    }
}
