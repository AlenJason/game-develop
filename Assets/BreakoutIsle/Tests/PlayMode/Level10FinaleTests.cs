using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 10 finale: opening the pier gate sets off the alarm and a 60 s clock; running out is a capture and the retry
    /// starts again from after-pier-gate with a full minute and the boat key.</summary>
    public sealed class Level10FinaleTests
    {
        private const string Scene = "Level10_Harbor";
        private CheckpointSaveCoordinator _coordinator;
        private LevelSession _session;
        private readonly List<string> _saved = new List<string>();

        private IEnumerator LoadAndOpenPierGate()
        {
            if (!Application.CanStreamedLevelBeLoaded(Scene)) Assert.Ignore(Scene + " is not in the build yet.");
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return null;
            _coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!_coordinator.StartNewGame("city-10-start"))
                Assert.That(_coordinator.ConfirmRestartAndStartNewGame("city-10-start"), Is.True);
            yield return null;
            _saved.Clear();
            _coordinator.CheckpointSaved += _saved.Add;
            _session = Object.FindAnyObjectByType<LevelSession>();
            _session.Inventory.AddQuestItem("port_pass");
            foreach (var id in new[] { "harbor_access_opened", "pickaxe_found", "container_route_opened", "boat_key_found", "pier_gate_key_found", "pier_gate_opened" })
                Assert.That(_session.CompleteObjective(id), Is.True, id);
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PierGate_SoundsTheAlarm_PierPatrolTurnsOut_LampsFlash()
        {
            yield return LoadAndOpenPierGate();
            var finale = Object.FindAnyObjectByType<FinaleCountdown>();
            Assert.That(finale.Clock.Running, Is.True);
            Assert.That(finale.Clock.Remaining, Is.GreaterThan(59f));
            Assert.That(_saved, Does.Contain("after-pier-gate"));
            var pier = Object.FindObjectsByType<GuardBrain>(FindObjectsInactive.Include).Single(g => g.name == "Pier Patrol");
            Assert.That(pier.gameObject.activeInHierarchy, Is.True, "The pier patrol turns out with the alarm.");
            var gateGuard = Object.FindObjectsByType<GuardBrain>().Single(g => g.name == "Gate Post Guard");
            Assert.That(gateGuard.VisionRange, Is.GreaterThan(6.5f), "Every guard looks harder during the finale.");
            var lamp = GameObject.Find("Pier Alarm West").GetComponent<SpriteRenderer>();
            var seen = new HashSet<string>();
            for (var t = 0f; t < 1.2f; t += Time.deltaTime) { seen.Add(lamp.sprite.name); yield return null; }
            Assert.That(seen.Count, Is.EqualTo(2), "Alarm lamps flash during the finale.");
            var hud = Object.FindAnyObjectByType<UI.GameHudController>();
            Assert.That(hud.FinaleClockText, Is.Not.Null, "The HUD shows the finale clock.");
            Assert.That(hud.FinaleClockText.text, Does.Match(@"^0:5\d$"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator StandingStill_RunsOutTheClock_ThenRetryRestoresKeyAndFullMinute()
        {
            yield return LoadAndOpenPierGate();
            var finale = Object.FindAnyObjectByType<FinaleCountdown>();
            var player = Object.FindAnyObjectByType<PlayerStealthState>();
            foreach (var guard in Object.FindObjectsByType<GuardBrain>()) guard.gameObject.SetActive(false); // only the clock may catch us
            Time.timeScale = 8f;
            try
            {
                var started = Time.unscaledTime;
                while (!player.IsCaptured && Time.unscaledTime - started < 30f) yield return null;
            }
            finally { Time.timeScale = 1f; }
            Assert.That(player.IsCaptured, Is.True, "Running out of time counts as being caught.");
            Assert.That(finale.Clock.Expired, Is.True);

            Assert.That(_coordinator.RetryFromCheckpoint(), Is.True, "Retry from checkpoint failed.");
            yield return null;
            yield return null;
            Assert.That(player.IsCaptured, Is.False);
            Assert.That(_session.Inventory.HasQuestItem("boat_key"), Is.True);
            Assert.That(finale.Clock.Running, Is.True, "The clock restarts on retry.");
            Assert.That(finale.Clock.Remaining, Is.GreaterThan(59f), "The retry gets a full minute.");
            Assert.That(Vector2.Distance(player.transform.position, new Vector2(37.5f, 33.6f)), Is.LessThan(0.6f), "Retry starts at after-pier-gate.");
        }
    }
}
