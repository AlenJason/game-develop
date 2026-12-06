using System.Collections;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 8 valves: a wrong order closes every opened valve with a clank, and the right order shuts off the
    /// tunnel pipe so its door can be opened.</summary>
    public sealed class Level08ValveTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator WrongValve_ClosesOpenedValves_ThenCorrectOrderStopsPipeWater()
        {
            const string scene = "Level08_Sewer";
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build yet.");
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-08-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-08-start"), Is.True);
            yield return null;
            var session = Object.FindAnyObjectByType<LevelSession>();
            session.Inventory.AddQuestItem("cipher_note");
            var circle = GameObject.Find("Valve Circle").GetComponent<SpriteRenderer>();
            var flowing = GameObject.Find("Tunnel Pipe (flowing)");
            Assert.That(GameObject.Find("Tunnel Pipe (dry)"), Is.Null, "The dry pipe stays hidden while water runs.");
            var noises = new List<Vector2>();
            void OnNoise(Vector2 p, float r) { if (r >= 10f) noises.Add(p); }
            NoiseSystem.Emitted += OnNoise;
            try
            {
                Assert.That(session.CompleteObjective("valve_a_opened"), Is.True);
                yield return new WaitForSeconds(0.8f);
                Assert.That(circle.sprite.name, Does.Contain("valve_pipe_03"));

                Assert.That(session.CompleteObjective("valve_c_opened"), Is.False);
                yield return null;
                Assert.That(circle.sprite.name, Does.Contain("valve_pipe_00"), "Opened valves must close on a wrong order.");
                Assert.That(noises.Count, Is.EqualTo(1));
                Assert.That(Vector2.Distance(noises[0], GameObject.Find("Valve Square").transform.position), Is.LessThan(0.1f));
                Assert.That(flowing.activeSelf, Is.True);

                Assert.That(session.CompleteObjective("valve_a_opened"), Is.True);
                Assert.That(session.CompleteObjective("valve_b_opened"), Is.True);
                Assert.That(session.CompleteObjective("valve_c_opened"), Is.True);
                yield return null;
                Assert.That(flowing.activeSelf, Is.False, "Three valves in order should stop the water.");
                Assert.That(GameObject.Find("Tunnel pipe stream"), Is.Null);
                Assert.That(GameObject.Find("Tunnel Pipe (dry)"), Is.Not.Null);
                Assert.That(session.CompleteObjective("pipe_door_opened"), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Tunnel Pipe (open)"), Is.Not.Null, "The pipe door should open once the water stops.");
            }
            finally
            {
                NoiseSystem.Emitted -= OnNoise;
            }
        }
    }
}
