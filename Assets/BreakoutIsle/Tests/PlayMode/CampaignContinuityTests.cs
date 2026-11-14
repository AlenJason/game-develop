using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>
    /// Acceptance: a single new game plays continuously from Level 1 to the last built level (currently Level 7)
    /// through the real campaign transitions (save carry-over between scenes), ending on the chapter-complete screen.
    /// Threats are switched off so the run validates the campaign wiring rather than autopilot stealth skill.
    /// </summary>
    public sealed class CampaignContinuityTests
    {
        [UnityTest, Timeout(1800000)]
        public IEnumerator NewGame_PlaysThroughEveryBuiltLevel_Continuously()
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

            Assert.That(chapterCompleted, Is.True, "Finishing the last built level should end the playable chapter.");
            var victory = GameObject.Find("Victory Screen");
            Assert.That(victory != null && victory.activeInHierarchy, Is.True, "The chapter-complete screen should be visible.");
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
        }
        /// <summary>Level 7: the after-cipher checkpoint restores the civilian outfit, the cipher note, the opened safe and
        /// the consumed key; the hand-over to Level 8 carries only the cipher note among quest items.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Level07_AfterCipherCheckpoint_RestoresProgressAndCarriesOnlyCipher()
        {
            const string scene = "Level07_ShantyTown";
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-07-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-07-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
            var saved = new List<string>();
            coordinator.CheckpointSaved += saved.Add;

            // Play the real route up to and including the safe.
            var route = QaRoutes.Level07();
            var cut = route.FindIndex(step => step is QaAutopilot.Mark mark && mark.CheckpointId == "after-cipher");
            var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, route.GetRange(0, cut));
            var started = Time.unscaledTime;
            while ((!pilot.Finished || !saved.Contains("after-cipher")) && Time.unscaledTime - started < 300f)
            {
                if (pilot.Failed) Assert.Fail("Route failed: " + pilot.FailureReason);
                yield return null;
            }
            Assert.That(saved, Does.Contain("after-cipher"), "Opening the safe should save the after-cipher checkpoint.");
            Object.Destroy(pilot);

            // Disturb the live state, then retry from the checkpoint.
            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().transform;
            session.SetOutfit("prison");
            session.Inventory.RemoveQuestItem("cipher_note");
            player.position = new Vector3(4.5f, 4.5f, 0f);
            Assert.That(coordinator.RetryFromCheckpoint(), Is.True, "Retry from checkpoint failed.");
            yield return null;
            yield return null;

            Assert.That(session.OutfitId, Is.EqualTo("civilian"));
            Assert.That(session.Inventory.HasQuestItem("cipher_note"), Is.True);
            Assert.That(session.Inventory.HasQuestItem("pawnshop_safe_key"), Is.False, "The safe key is consumed by the safe.");
            Assert.That(session.Progress.IsCompleted("cipher_note_found"), Is.True);
            var safe = GameObject.Find("Pawnshop Safe").GetComponent<AnimatedQuestChest>();
            Assert.That(safe.CaptureWorldState().state, Is.EqualTo("open"));
            Assert.That(Vector2.Distance(player.position, new Vector2(41.5f, 29.4f)), Is.LessThan(0.6f), "Player should respawn at the after-cipher anchor.");

            // Level 8 hand-over: only the cipher note is carried among quest items, together with the outfit.
            session.Inventory.AddQuestItem("civilian_clothes");
            var transition = Object.FindAnyObjectByType<CampaignTransitionService>();
            var carryover = (CampaignCarryoverData)typeof(CampaignTransitionService)
                .GetMethod("CaptureCarryover", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(transition, new object[] { "city-08" });
            Assert.That(carryover.questItemIds, Is.EqualTo(new[] { "cipher_note" }));
            Assert.That(carryover.outfitId, Is.EqualTo("civilian"));
            Time.captureFramerate = 0;
        }
    }
}
