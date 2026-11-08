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
    /// Acceptance: a single new game plays continuously from Level 1 to the end of Map 2 (Level 6) through the
    /// real campaign transitions (save carry-over between scenes), ending on the "Map 1-2 complete" screen.
    /// Threats are switched off so the run validates the campaign wiring rather than autopilot stealth skill.
    /// </summary>
    public sealed class CampaignContinuityTests
    {
        [UnityTest, Timeout(1800000)]
        public IEnumerator NewGame_PlaysThroughMap1AndMap2_Continuously()
        {
            Time.captureFramerate = 30;
            SceneManager.LoadScene(QaRoutes.SceneOrder[0]);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[0]))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[0]), Is.True);

            var chapterCompleted = false;
            for (var level = 0; level < QaRoutes.SceneOrder.Length; level++)
            {
                var sceneName = QaRoutes.SceneOrder[level];
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName), "Campaign did not arrive at " + sceneName);
                yield return null;
                QaGhostMode.Apply();
                var session = Object.FindAnyObjectByType<LevelSession>();
                Assert.That(session.Objectives.levelId, Is.Not.Empty);
                Assert.That(session.Progress.CompletedIds.Count, Is.EqualTo(0), sceneName + " should start with no objectives completed.");
                var transition = Object.FindAnyObjectByType<CampaignTransitionService>();
                transition.ChapterCompleted += _ => chapterCompleted = true;
                var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, QaRoutes.For(sceneName));
                var started = Time.unscaledTime;
                while (SceneManager.GetActiveScene().name == sceneName && !chapterCompleted && Time.unscaledTime - started < 400f)
                {
                    if (pilot != null && pilot.Failed) Assert.Fail(sceneName + ": " + pilot.FailureReason);
                    yield return null;
                }
                // The new scene's Start() applies the carried-over save; give it a frame.
                yield return null;
                yield return null;
            }

            Assert.That(chapterCompleted, Is.True, "Finishing Level 6 should end the playable chapter.");
            var victory = GameObject.Find("Victory Screen");
            Assert.That(victory != null && victory.activeInHierarchy, Is.True, "The 'Map 1-2 complete' screen should be visible.");
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
        }
    }
}
