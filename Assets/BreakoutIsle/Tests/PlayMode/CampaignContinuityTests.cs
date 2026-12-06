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
    /// Acceptance: a single new game plays continuously from Level 1 to the last built level (currently Level 8)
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
                transition.CampaignCompleted += () => chapterCompleted = true;   // the final level ends the game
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

            Assert.That(chapterCompleted, Is.True, "Finishing the last built level should end the playable chapter (or the campaign).");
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
            Assert.That(Vector2.Distance(player.position, new Vector2(71.5f, 29.4f)), Is.LessThan(0.6f), "Player should respawn at the after-cipher anchor.");

            // Level 8 hand-over: only the cipher note is carried among quest items, together with the outfit.
            session.Inventory.AddQuestItem("civilian_clothes");
            var transition = Object.FindAnyObjectByType<CampaignTransitionService>();
            var carryover = (CampaignCarryoverData)typeof(CampaignTransitionService)
                .GetMethod("CaptureCarryover", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(transition, new object[] { "city-08" });
            Assert.That(carryover.questItemIds, Is.EqualTo(new[] { "cipher_note" }));
            Assert.That(carryover.outfitId, Is.EqualTo("civilian"));
            Time.captureFramerate = 0;
        }
    
        /// <summary>Level 7 → 8 through the real transition: Level 8 starts with the cipher note and the civilian outfit,
        /// and Level 8 carries no quest items on to Level 9.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator Level07To08_CarriesCipherAndOutfit_AndLevel08CarriesNothing()
        {
            if (!Application.CanStreamedLevelBeLoaded("Level08_Sewer")) Assert.Ignore("Level 8 is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene("Level07_ShantyTown");
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-07-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-07-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
            var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, QaRoutes.Level07());
            var started = Time.unscaledTime;
            while (SceneManager.GetActiveScene().name != "Level08_Sewer" && Time.unscaledTime - started < 300f)
            {
                if (pilot != null && pilot.Failed) Assert.Fail("Level 7 route failed: " + pilot.FailureReason);
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level08_Sewer"));
            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<LevelSession>();
            Assert.That(session.Inventory.HasQuestItem("cipher_note"), Is.True, "Level 8 needs the cipher note from Level 7.");
            Assert.That(session.OutfitId, Is.EqualTo("civilian"));

            session.Inventory.AddQuestItem("market_exit_key");
            var transition = Object.FindAnyObjectByType<CampaignTransitionService>();
            var carryover = (CampaignCarryoverData)typeof(CampaignTransitionService)
                .GetMethod("CaptureCarryover", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(transition, new object[] { "city-09" });
            Assert.That(carryover.questItemIds, Is.Empty, "Level 8 carries no quest items into Level 9.");
            Time.captureFramerate = 0;
        }

        /// <summary>Level 8: the after-chest checkpoint restores the market exit key, the open buried chest, the open tunnel
        /// pipe and all three valves.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Level08_AfterChestCheckpoint_RestoresKeyChestPipeAndValves()
        {
            const string scene = "Level08_Sewer";
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-08-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-08-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
            var saved = new List<string>();
            coordinator.CheckpointSaved += saved.Add;

            var route = QaRoutes.Level08();
            var cut = route.FindIndex(step => step is QaAutopilot.Mark mark && mark.CheckpointId == "after-chest");
            var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, route.GetRange(0, cut));
            var started = Time.unscaledTime;
            while ((!pilot.Finished || !saved.Contains("after-chest")) && Time.unscaledTime - started < 300f)
            {
                if (pilot.Failed) Assert.Fail("Route failed: " + pilot.FailureReason);
                yield return null;
            }
            Assert.That(saved, Does.Contain("after-chest"), "Opening the chest should save the after-chest checkpoint.");
            Object.Destroy(pilot);

            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().transform;
            session.Inventory.RemoveQuestItem("market_exit_key");
            player.position = new Vector3(5.5f, 4.5f, 0f);
            Assert.That(coordinator.RetryFromCheckpoint(), Is.True, "Retry from checkpoint failed.");
            yield return null;
            yield return null;

            Assert.That(session.Inventory.HasQuestItem("market_exit_key"), Is.True);
            Assert.That(session.Inventory.HasQuestItem("pickaxe"), Is.True);
            Assert.That(GameObject.Find("Buried Chest").GetComponent<AnimatedQuestChest>().CaptureWorldState().state, Is.EqualTo("open"));
            Assert.That(GameObject.Find("Tunnel Pipe (open)"), Is.Not.Null, "The tunnel pipe should stay open.");
            Assert.That(GameObject.Find("Cracked Earth"), Is.Null, "The dug earth should stay dug.");
            foreach (var valve in new[] { "Valve Circle", "Valve Triangle", "Valve Square" })
                Assert.That(GameObject.Find(valve).GetComponent<SpriteRenderer>().sprite.name, Does.Contain("valve_pipe_03"), valve + " should stay open");
            foreach (var id in new[] { "valve_a_opened", "valve_b_opened", "valve_c_opened" })
                Assert.That(session.Progress.IsCompleted(id), Is.True);
            Assert.That(Vector2.Distance(player.position, new Vector2(24.5f, 35f)), Is.LessThan(0.6f), "Player should respawn at the after-chest anchor.");
            Time.captureFramerate = 0;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Level08To09_StartsWithoutQuestItems_AndLevel09CarriesOnlyPortPass()
        {
            if (!Application.CanStreamedLevelBeLoaded("Level09_NightMarket")) Assert.Ignore("Level 9 is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene("Level08_Sewer");
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-08-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-08-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
            var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, QaRoutes.Level08());
            var started = Time.unscaledTime;
            while (SceneManager.GetActiveScene().name != "Level09_NightMarket" && Time.unscaledTime - started < 300f)
            {
                if (pilot != null && pilot.Failed) Assert.Fail("Level 8 route failed: " + pilot.FailureReason);
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level09_NightMarket"));
            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<LevelSession>();
            Assert.That(session.Inventory.QuestItems, Is.Empty, "Level 9 starts with no quest items.");
            session.Inventory.AddQuestItem("port_pass");
            var transition = Object.FindAnyObjectByType<CampaignTransitionService>();
            var carryover = (CampaignCarryoverData)typeof(CampaignTransitionService)
                .GetMethod("CaptureCarryover", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(transition, new object[] { "city-10" });
            Assert.That(carryover.questItemIds, Is.EqualTo(new[] { "port_pass" }), "Only the port pass goes on to Level 10.");
            Time.captureFramerate = 0;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Level09_AfterPassCheckpoint_KeepsPassAndCamerasOff()
        {
            const string scene = "Level09_NightMarket";
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-09-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-09-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
            var saved = new List<string>();
            coordinator.CheckpointSaved += saved.Add;

            var route = QaRoutes.Level09();
            var cut = route.FindIndex(step => step is QaAutopilot.Mark mark && mark.CheckpointId == "after-pass");
            var pilot = QaAutopilot.Attach(Object.FindAnyObjectByType<PlayerInteractor>().gameObject, route.GetRange(0, cut));
            var started = Time.unscaledTime;
            while ((!pilot.Finished || !saved.Contains("after-pass")) && Time.unscaledTime - started < 300f)
            {
                if (pilot.Failed) Assert.Fail("Route failed: " + pilot.FailureReason);
                yield return null;
            }
            Assert.That(saved, Does.Contain("after-pass"), "Taking the pass should save the after-pass checkpoint.");
            Object.Destroy(pilot);

            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().transform;
            session.Inventory.RemoveQuestItem("port_pass");
            player.position = new Vector3(5f, 4f, 0f);
            Assert.That(coordinator.RetryFromCheckpoint(), Is.True, "Retry from checkpoint failed.");
            yield return null;
            yield return null;

            Assert.That(session.Inventory.HasQuestItem("port_pass"), Is.True);
            Assert.That(session.Progress.IsCompleted("market_cameras_disabled"), Is.True);
            foreach (var camera in Object.FindObjectsByType<SecurityCamera>())
                Assert.That(camera.IsPowered, Is.False, camera.name + " should stay off after the retry");
            Assert.That(Vector2.Distance(player.position, new Vector2(79.5f, 19.5f)), Is.LessThan(0.6f), "Player should respawn at the after-pass anchor.");
            Time.captureFramerate = 0;
        }
    }
}
