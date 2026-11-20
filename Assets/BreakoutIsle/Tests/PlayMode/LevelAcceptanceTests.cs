using System.Collections;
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

        private static IEnumerator RunLevel(int index, bool ghost, System.Collections.Generic.List<QaAutopilot.Step> routeOverride = null)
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
