using System.Collections;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>
    /// Acceptance: every built level can be finished from a new game by following its authored route, and the
    /// finishing action loads the next campaign scene. "Ghost" runs verify the objective chain with guards switched
    /// off; "stealth" runs play the same route against live guards, dogs, cameras and searchlights.
    /// </summary>
    public sealed class LevelAcceptanceTests
    {
        private const float LevelTimeout = 420f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            // Fixed 30 fps game time: deterministic, matches the demo-video recorder and runs faster than real time.
            Time.captureFramerate = 30;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            yield return null;
        }

        private static IEnumerable Levels()
        {
            for (var i = 0; i < QaRoutes.SceneOrder.Length; i++)
                if (Application.CanStreamedLevelBeLoaded(QaRoutes.SceneOrder[i]) && QaRoutes.For(QaRoutes.SceneOrder[i]).Count > 0)
                    yield return i;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level01() => RunLevel(0, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level02() => RunLevel(1, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level03() => RunLevel(2, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level04() => RunLevel(3, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level05() => RunLevel(4, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level06() => RunLevel(5, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Switch0607() => RunLevel(6, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level07() => RunLevel(7, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level08() => RunLevel(8, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level09() => RunLevel(9, ghost: true);
        [UnityTest, Timeout(600000)]
        public IEnumerator Ghost_Level10() => RunLevel(10, ghost: true);

        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level01() => RunLevel(0, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level02() => RunLevel(1, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level03() => RunLevel(2, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level04() => RunLevel(3, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level05() => RunLevel(4, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level06() => RunLevel(5, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level07() => RunLevel(7, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level08() => RunLevel(8, ghost: false, QaRoutes.Level08(wrongValve: false));
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level09() => RunLevel(9, ghost: false);
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level10() => RunLevel(10, ghost: false, QaRoutes.Level10Stealth());
        [UnityTest, Timeout(600000)]
        public IEnumerator Stealth_Level07_BackDoor() => RunLevel(7, ghost: false, QaRoutes.Level07BackDoor());

        [UnityTest]
        public IEnumerator Level01OfficeKeycardDisappearsWhenCollected()
        {
            SceneManager.LoadScene("Level01_Prison");
            yield return null;
            yield return null;

            QaGhostMode.Apply();
            Object.FindAnyObjectByType<ObjectiveCheckpointRelay>().enabled = false;

            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var session = player.Session;
            Assert.That(session.Progress.TryRestoreCompleted(new[] { "find-spoon", "open-vent" }), Is.True);

            var pickup = GameObject.Find("Office Keycard").GetComponent<QuestPickup>();
            var artwork = pickup.GetComponentInChildren<SpriteRenderer>();
            var collider = pickup.GetComponent<Collider2D>();
            Assert.That(artwork.enabled, Is.True);
            Assert.That(artwork.sprite.name, Is.EqualTo("office_keycard"));
            Assert.That(artwork.sprite.rect.size, Is.EqualTo(new Vector2(22f, 16f)));

            Assert.That(collider.isTrigger, Is.True);
            player.GetComponent<PlayerMotor>().RestoreAt(new Vector2(29.2f, 14.3f));
            Physics2D.SyncTransforms();
            player.TryInteract();

            Assert.That(session.Inventory.HasQuestItem("keycard"), Is.True);
            Assert.That(session.Progress.IsCompleted("find-keycard"), Is.True);
            Assert.That(collider.enabled, Is.False);

            var action = player.GetComponent<PlayerActionAnimator>();
            Assert.That(action.CurrentAction, Is.EqualTo("interact"));
            Assert.That(action.TryGetActionDuration("interact", out var duration), Is.True);
            yield return new WaitForSeconds(duration);
            Assert.That(artwork.enabled, Is.False, "The card sprite must disappear after the pickup animation.");

            var collectedState = pickup.CaptureWorldState();
            pickup.RestoreWorldState(pickup.CaptureBaselineWorldState());
            Assert.That(artwork.enabled, Is.True);
            pickup.RestoreWorldState(collectedState);
            Assert.That(artwork.enabled, Is.False, "Restoring a collected card must not redraw it.");
            Assert.That(collider.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator Level02LaundryPatrolsStayClearOfEachOther()
        {
            SceneManager.LoadScene("Level02_DiningLaundry");
            yield return null;
            yield return null;

            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[1]))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[1]), Is.True);

            var laundryGuard = GameObject.Find("Laundry Guard").GetComponent<GuardBrain>();
            var yardWatch = GameObject.Find("Yard Watch").GetComponent<GuardBrain>();
            var laundryStart = (Vector2)laundryGuard.transform.position;
            var yardStart = (Vector2)yardWatch.transform.position;
            var laundryTravel = 0f;
            var yardTravel = 0f;
            var minimumSeparation = float.PositiveInfinity;
            var end = Time.time + 24f;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                var laundryPosition = (Vector2)laundryGuard.transform.position;
                var yardPosition = (Vector2)yardWatch.transform.position;
                minimumSeparation = Mathf.Min(minimumSeparation, Vector2.Distance(laundryPosition, yardPosition));
                laundryTravel = Mathf.Max(laundryTravel, Vector2.Distance(laundryStart, laundryPosition));
                yardTravel = Mathf.Max(yardTravel, Vector2.Distance(yardStart, yardPosition));
            }

            Assert.That(minimumSeparation, Is.GreaterThan(0.9f), "Laundry patrols should pass with room between their colliders.");
            Assert.That(laundryTravel, Is.GreaterThan(6f), "The laundry guard should cover its patrol.");
            Assert.That(yardTravel, Is.GreaterThan(1f), "The yard watch should cover its patrol.");
        }

        [UnityTest]
        public IEnumerator Level02CamerasSweepOnFixedMountsAndStopAtCutoff()
        {
            SceneManager.LoadScene("Level02_DiningLaundry");
            yield return null;
            yield return null;

            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[1]))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[1]), Is.True);

            var cameras = Object.FindObjectsByType<SecurityCamera>();
            Assert.That(cameras, Has.Length.EqualTo(2));
            Assert.That(GameObject.Find("Camera Cutoff Pictogram"), Is.Null);
            foreach (var camera in cameras)
            {
                var mount = camera.transform.parent;
                var head = mount.Find("Camera Head").GetComponent<SpriteRenderer>();
                var cone = camera.GetComponentInChildren<SecurityCameraCone>();
                var mesh = cone.GetComponent<MeshFilter>().sharedMesh;
                var renderer = cone.GetComponent<MeshRenderer>();
                var mountPosition = mount.position;
                var previousHeading = Vector2.SignedAngle(Vector2.down, camera.ForwardDirection);
                var minHeading = previousHeading;
                var maxHeading = previousHeading;
                for (var frame = 0; frame < 125; frame++)
                {
                    yield return null;
                    var heading = Vector2.SignedAngle(Vector2.down, camera.ForwardDirection);
                    var headHeading = Mathf.DeltaAngle(33f, head.transform.localEulerAngles.z);
                    Assert.That(heading, Is.EqualTo(headHeading).Within(0.1f));
                    Assert.That(Mathf.Abs(heading - previousHeading), Is.LessThan(3.5f),
                        "The cone must turn continuously between rendered frames.");
                    previousHeading = heading;
                    minHeading = Mathf.Min(minHeading, heading);
                    maxHeading = Mathf.Max(maxHeading, heading);
                    var lensPosition = head.transform.TransformPoint(new Vector2(-13.5f, 2f) / 32f);
                    Assert.That(Vector3.Distance(camera.transform.position, lensPosition), Is.LessThan(0.001f));
                    Assert.That(mount.position, Is.EqualTo(mountPosition));
                    Assert.That(cone.transform.position, Is.EqualTo(camera.transform.position));
                    Assert.That(renderer.enabled, Is.True);
                    Assert.That(mesh.bounds.size.sqrMagnitude, Is.GreaterThan(1f), "The cone starts inside a wall.");
                }

                Assert.That(mountPosition.y, Is.EqualTo(14.03f).Within(0.01f));
                Assert.That(maxHeading - minHeading, Is.GreaterThan(85f));
            }

            var cutoff = GameObject.Find("Security Camera Cutoff").GetComponent<PowerSwitchInteractable>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            player.GetComponent<PlayerMotor>().RestoreAt(cutoff.transform.position + Vector3.down * 0.9f);
            Physics2D.SyncTransforms();
            player.TryInteract();
            Assert.That(cutoff.IsPowered, Is.False);
            Assert.That(player.GetComponent<PlayerActionAnimator>().CurrentAction, Is.EqualTo("interact"));
            foreach (var camera in cameras)
            {
                var stoppedRotation = camera.transform.rotation;
                var stoppedPosition = camera.transform.position;
                yield return new WaitForSeconds(0.35f);
                Assert.That(camera.IsPowered, Is.False);
                Assert.That(camera.transform.rotation, Is.EqualTo(stoppedRotation));
                Assert.That(camera.transform.position, Is.EqualTo(stoppedPosition));
                Assert.That(camera.GetComponentInChildren<SecurityCameraCone>().GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(camera.transform.Find(camera.name + " Status Light").GetComponent<Behaviour>().enabled, Is.False);
            }
            Assert.That(cutoff.GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("camera_cutoff_housing"));
            Assert.That(cutoff.transform.Find("Camera Switch Face").GetComponent<SpriteRenderer>().sprite.name,
                Is.EqualTo("breaker_03"));
        }

        [UnityTest]
        public IEnumerator Level02ExplainsQuestPrerequisitesAndKeepsChestReachable()
        {
            SceneManager.LoadScene("Level02_DiningLaundry");
            yield return null;
            yield return null;

            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[1]))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[1]), Is.True);

            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var motor = player.GetComponent<PlayerMotor>();
            var session = player.Session;
            var messages = new List<string>();
            session.MessageShown += messages.Add;
            var savedCheckpoint = string.Empty;
            coordinator.CheckpointSaved += id => savedCheckpoint = id;

            foreach (var name in new[] { "Laundry Chest Key", "Cafeteria Stone", "Laundry Tin Can" })
                Assert.That(GameObject.Find(name).GetComponent<CircleCollider2D>().isTrigger, Is.True, name);

            InteractAt(new Vector2(27f, 4.05f));
            Assert.That(messages, Does.Contain("Hãy tắt cầu dao chính ở phòng kỹ thuật trước."));
            Assert.That(session.Inventory.HasQuestItem("laundry_chest_key"), Is.False);

            InteractAt(new Vector2(5f, 20.35f));
            Assert.That(session.Progress.IsCompleted("power_cut"), Is.True);
            Assert.That(messages, Does.Contain("Khóa hòm ở nhà ăn đã nhả. Tìm chìa hòm trong phòng giặt."));

            var recess = GameObject.Find("Cafeteria Storage Recess").GetComponent<BoxCollider2D>();
            Assert.That(recess.isTrigger, Is.False);
            Assert.That(recess.OverlapPoint(new Vector2(10.5f, 5.9f)), Is.True);
            InteractAt(new Vector2(10.5f, 4.55f));
            Assert.That(messages, Does.Contain("Cần chìa khóa hòm trong phòng giặt."));
            Assert.That(session.Progress.IsCompleted("yard_gate_key_found"), Is.False);

            InteractAt(new Vector2(27f, 4.05f));
            InteractAt(new Vector2(10.5f, 4.55f));
            Assert.That(session.Inventory.HasQuestItem("yard_gate_key"), Is.True);
            Assert.That(Object.FindAnyObjectByType<AnimatedQuestChest>().IsOpened, Is.True);
            Assert.That(messages, Does.Contain("Đã lấy chìa cổng sân. Qua phòng giặt, men tường phải tới cổng."));

            yield return null;
            Assert.That(savedCheckpoint, Is.EqualTo("after-chest"));
            Assert.That(coordinator.RetryFromCheckpoint(), Is.True);
            Assert.That(Vector2.Distance(player.transform.position, new Vector2(17.2f, 3.4f)), Is.LessThan(0.2f));
            Assert.That(session.Inventory.HasQuestItem("yard_gate_key"), Is.True);
            Assert.That(Object.FindAnyObjectByType<AnimatedQuestChest>().IsOpened, Is.True);
            var stealth = player.GetComponent<PlayerStealthState>();
            var until = Time.time + 7f;
            while (Time.time < until)
            {
                Assert.That(stealth.IsCaptured, Is.False, "The after-chest checkpoint should be safe while the guard patrols.");
                yield return null;
            }

            void InteractAt(Vector2 position)
            {
                motor.RestoreAt(position);
                Physics2D.SyncTransforms();
                player.TryInteract();
            }
        }

        private static IEnumerator RunLevel(int index, bool ghost, List<QaAutopilot.Step> routeOverride = null)
        {
            var sceneName = QaRoutes.SceneOrder[index];
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
                Assert.Ignore(sceneName + " is not in the build yet.");
            var route = routeOverride ?? QaRoutes.For(sceneName);
            if (route.Count == 0) Assert.Ignore(sceneName + " has no route yet.");

            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            Assert.That(coordinator, Is.Not.Null, "Level is missing its checkpoint coordinator.");
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[index]))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[index]), Is.True, "New game could not start.");
            yield return null;
            if (ghost) QaGhostMode.Apply();

            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().gameObject;
            var pilot = QaAutopilot.Attach(player, route);
            pilot.MaxRetries = ghost ? 0 : 8;
            var expectedNext = index + 1 < QaRoutes.SceneOrder.Length ? QaRoutes.SceneOrder[index + 1] : null;
            var nextAvailable = expectedNext != null && Application.CanStreamedLevelBeLoaded(expectedNext);
            var started = Time.unscaledTime;
            while (Time.unscaledTime - started < LevelTimeout)
            {
                if (SceneManager.GetActiveScene().name != sceneName) break;
                if (pilot == null) break;
                if (pilot.Failed) Assert.Fail(sceneName + (ghost ? " [ghost]" : " [stealth]") + ": " + pilot.FailureReason);
                if (pilot.Finished && session != null && session.Progress != null && session.Progress.Current == null && !nextAvailable) break;
                yield return null;
            }

            if (pilot != null && pilot.Captures > 0) Debug.Log(sceneName + " finished after " + pilot.Captures + " capture(s) and checkpoint retries.");
            if (nextAvailable)
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(expectedNext),
                    sceneName + " did not hand over to " + expectedNext + " (last step: " + (pilot != null ? pilot.CurrentLabel : "?") + ")");
            else
            {
                Assert.That(session.Progress.Current, Is.Null, sceneName + " objectives were not all completed (stuck at '" + pilot.CurrentLabel + "').");
            }
        }
    }
}
