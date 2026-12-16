using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests.EditMode
{
    public sealed class PoliceDogSensesTests
    {
        [SetUp]
        public void SetUp() => ScentTrailSystem.Reset();

        [TearDown]
        public void TearDown() => ScentTrailSystem.Reset();

        [Test]
        public void NewestBreadcrumbIsTheLatestOneWithinSmellRange()
        {
            ScentTrailSystem.RecordMovement(new Vector2(0f, 0f), 1f);
            ScentTrailSystem.RecordMovement(new Vector2(1f, 0f), 2f);
            var newest = ScentTrailSystem.RecordMovement(new Vector2(2f, 0f), 3f);
            ScentTrailSystem.RecordMovement(new Vector2(20f, 0f), 4f); // out of smell range

            Assert.That(ScentTrailSystem.TryGetNewest(Vector2.zero, 5f, 4f, out var crumb), Is.True);
            Assert.That(crumb.id, Is.EqualTo(newest));
        }

        [Test]
        public void NewestBreadcrumbSkipsExpiredAndReportsEmptyTrail()
        {
            Assert.That(ScentTrailSystem.TryGetNewest(Vector2.zero, 5f, 0f, out _), Is.False);
            ScentTrailSystem.RecordMovement(Vector2.zero, 1f);
            Assert.That(ScentTrailSystem.TryGetNewest(Vector2.zero, 5f, 1f + ScentTrailSystem.LifetimeSeconds + 0.01f, out _), Is.False);
        }

        private static bool See(Vector2 rook, bool hidden = false, bool dark = false, bool blocked = false) =>
            PoliceDogSenses.CanSee(Vector2.zero, Vector2.right, rook, 4f, 100f, hidden, dark, blocked);

        [Test]
        public void DogSeesRookOnlyInsideItsOpenSightCone()
        {
            Assert.That(See(new Vector2(3f, 0f)), Is.True);
            Assert.That(See(new Vector2(2f, 2f)), Is.True, "45° is inside a 100° cone");
            Assert.That(See(new Vector2(4.5f, 0f)), Is.False, "beyond range");
            Assert.That(See(new Vector2(0f, 3f)), Is.False, "outside the cone");
            Assert.That(See(new Vector2(-2f, 0f)), Is.False, "behind the dog");
            Assert.That(See(new Vector2(2f, 0f), blocked: true), Is.False, "wall in between");
            Assert.That(See(new Vector2(1f, 0f), hidden: true), Is.False, "hiding spot");
        }

        [Test]
        public void InTheDarkTheDogOnlySeesRookUpClose()
        {
            Assert.That(See(new Vector2(1.4f, 0f), dark: true), Is.True);
            Assert.That(See(new Vector2(2f, 0f), dark: true), Is.False);
        }

        [Test]
        public void DogBitesOnlyAnExposedRookInReachOnceTheCooldownIsOver()
        {
            Assert.That(PoliceDogSenses.ShouldBite(0.5f, 0.6f, false, false, now: 10f, nextBiteAt: 10f), Is.True);
            Assert.That(PoliceDogSenses.ShouldBite(0.7f, 0.6f, false, false, 10f, 0f), Is.False, "too far");
            Assert.That(PoliceDogSenses.ShouldBite(0.5f, 0.6f, true, false, 10f, 0f), Is.False, "hidden");
            Assert.That(PoliceDogSenses.ShouldBite(0.5f, 0.6f, false, true, 10f, 0f), Is.False, "already caught");
            Assert.That(PoliceDogSenses.ShouldBite(0.5f, 0.6f, false, false, 10f, 12f), Is.False, "cooling down");
        }

        [Test]
        public void StateChangesFollowSightBiteAndLostSightRules()
        {
            DogState Next(DogState s, bool sees = false, float lost = 0f, bool bite = false, bool biteOver = false) =>
                PoliceDogSenses.NextState(s, sees, lost, 3f, bite, biteOver);

            Assert.That(Next(DogState.Roam), Is.EqualTo(DogState.Roam));
            Assert.That(Next(DogState.Roam, sees: true), Is.EqualTo(DogState.Chase));
            Assert.That(Next(DogState.Chase, lost: 2.9f), Is.EqualTo(DogState.Chase), "keeps running to the last seen spot");
            Assert.That(Next(DogState.Chase, lost: 3f), Is.EqualTo(DogState.Roam));
            Assert.That(Next(DogState.Chase, sees: true, bite: true), Is.EqualTo(DogState.Bite));
            Assert.That(Next(DogState.Bite, sees: true), Is.EqualTo(DogState.Bite), "stands until the stand time is over");
            Assert.That(Next(DogState.Bite, sees: true, biteOver: true), Is.EqualTo(DogState.Chase));
            Assert.That(Next(DogState.Bite, biteOver: true), Is.EqualTo(DogState.Roam));
        }
    }
}
