using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    public sealed class PawnshopOwnerTests
    {
        [Test]
        public void Noise_OutsideShop_IsIgnored()
        {
            var owner = new PawnshopOwnerLogic();
            Assert.That(owner.Hear(Vector2.zero, insideShop: false), Is.False);
            Assert.That(owner.State, Is.EqualTo(OwnerState.AtCounter));
        }

        [Test]
        public void Owner_WalksToNoise_WaitsSixSeconds_ThenReturnsToCounter()
        {
            var owner = new PawnshopOwnerLogic();
            Assert.That(owner.Hear(new Vector2(39.6f, 17.4f), insideShop: true), Is.True, "first noise leaves the counter");
            Assert.That(owner.State, Is.EqualTo(OwnerState.Investigating));
            Assert.That(owner.NoisePoint, Is.EqualTo(new Vector2(39.6f, 17.4f)));

            owner.Tick(arrived: false, 1f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Investigating), "still walking");
            owner.Tick(arrived: true, 0.1f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Waiting));

            owner.Tick(true, PawnshopOwnerLogic.WaitSeconds - 0.5f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Waiting), "waits the full 6 s");
            owner.Tick(true, 0.5f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Returning));

            owner.Tick(arrived: false, 1f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Returning));
            owner.Tick(arrived: true, 0.1f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.AtCounter));
        }

        [Test]
        public void SecondNoise_WhileAway_RedirectsWithoutCountingAsLeavingAgain()
        {
            var owner = new PawnshopOwnerLogic();
            owner.Hear(new Vector2(1f, 1f), true);
            owner.Tick(true, 0.1f);
            Assert.That(owner.Hear(new Vector2(2f, 2f), true), Is.False);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Investigating));
            Assert.That(owner.NoisePoint, Is.EqualTo(new Vector2(2f, 2f)));
        }
    }
}
