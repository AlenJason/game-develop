using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    public class MovementModelTests
    {
        [Test]
        public void DiagonalInputIsNormalizedWithoutChangingCardinalSpeed()
        {
            var diagonal = MovementMath.NormalizeInput(new Vector2(1f, 1f));
            var cardinal = MovementMath.NormalizeInput(Vector2.right);

            Assert.That(diagonal.magnitude, Is.EqualTo(1f).Within(0.001f));
            Assert.That(cardinal, Is.EqualTo(Vector2.right));
        }

        [Test]
        public void CameraPositionSnapsToTheThirtyTwoPixelWorldGrid()
        {
            var snapped = PixelCameraFollow.SnapToPixelGrid(new Vector3(1.01f, -0.49f, -10f), 32);

            Assert.That(snapped.x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(snapped.y, Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(snapped.z, Is.EqualTo(-10f));
        }

        [Test]
        public void CameraStaysInsideMapBounds_AndFollowsFreelyWithoutBounds()
        {
            var area = new Rect(0f, 0f, 40f, 30f);
            var nearCorner = PixelCameraFollow.ClampToBounds(new Vector3(1f, 2f, -10f), area, 10f, 5.625f);
            Assert.That(nearCorner.x, Is.EqualTo(10f).Within(0.001f));
            Assert.That(nearCorner.y, Is.EqualTo(5.625f).Within(0.001f));
            Assert.That(nearCorner.z, Is.EqualTo(-10f));
            var inside = PixelCameraFollow.ClampToBounds(new Vector3(20f, 15f, -10f), area, 10f, 5.625f);
            Assert.That((Vector2)inside, Is.EqualTo(new Vector2(20f, 15f)));
            var free = PixelCameraFollow.ClampToBounds(new Vector3(-50f, 2f, -10f), default, 10f, 5.625f);
            Assert.That(free.x, Is.EqualTo(-50f));
            var narrow = PixelCameraFollow.ClampToBounds(new Vector3(3f, 15f, -10f), new Rect(0f, 0f, 12f, 30f), 10f, 5.625f);
            Assert.That(narrow.x, Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void StandingSpritesSortByFeetPositionOnTheSharedActorLayer()
        {
            var closerToCamera = YSortRenderer.SortingOrderForY(2f, 100);
            var fartherFromCamera = YSortRenderer.SortingOrderForY(3f, 100);

            Assert.That(closerToCamera, Is.GreaterThan(fartherFromCamera));
        }

        [Test]
        public void StaminaDrainsAtTwentyPerSecondAndExhaustionDisablesSprint()
        {
            var stamina = new StaminaMeter();

            Assert.That(stamina.Tick(true, 1f), Is.True);
            Assert.That(stamina.Current, Is.EqualTo(80f).Within(0.001f));

            Assert.That(stamina.Tick(true, 4f), Is.True);
            Assert.That(stamina.Current, Is.EqualTo(0f).Within(0.001f));
            Assert.That(stamina.Tick(true, 0.1f), Is.False);
        }

        [Test]
        public void StaminaRecoversAtTwelvePerSecondAsSoonAsShiftIsReleased()
        {
            var stamina = new StaminaMeter();
            stamina.Tick(true, 1f);

            stamina.Tick(false, 0.25f);
            Assert.That(stamina.Current, Is.EqualTo(83f).Within(0.001f));

            stamina.Tick(false, 0.5f);
            Assert.That(stamina.Current, Is.EqualTo(89f).Within(0.001f));
        }

        [Test]
        public void ReleasingInTheRedZoneWaitsBeforeRecovering()
        {
            var stamina = new StaminaMeter();
            stamina.Tick(true, 4.2f);   // 16 left: below 22 %, red
            Assert.That(stamina.IsLow, Is.True);

            stamina.Tick(false, 1f);
            Assert.That(stamina.Current, Is.EqualTo(16f).Within(0.001f), "no recovery during the pause");
            stamina.Tick(false, 0.5f);
            Assert.That(stamina.Current, Is.EqualTo(19f).Within(0.001f), "recovers after 1.25 s");

            var green = new StaminaMeter();
            green.Tick(true, 1f);
            Assert.That(green.IsLow, Is.False);
            green.Tick(false, 0.5f);
            Assert.That(green.Current, Is.EqualTo(86f).Within(0.001f), "green zone recovers at once");
        }

        [Test]
        public void ExhaustionAllowsRecoveryButRequiresShiftReleaseBeforeSprintingAgain()
        {
            var stamina = new StaminaMeter();

            Assert.That(stamina.Tick(true, 5f), Is.True);
            Assert.That(stamina.Current, Is.EqualTo(0f));
            Assert.That(stamina.Tick(true, 1.1f), Is.False);
            Assert.That(stamina.Current, Is.EqualTo(0f).Within(0.001f), "an empty bar is red: the pause applies");
            Assert.That(stamina.Tick(true, 0.1f), Is.False);

            stamina.Tick(false, 0.1f);
            Assert.That(stamina.Tick(true, 0.01f), Is.True);
        }
    }
}
