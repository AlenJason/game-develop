using System.Collections;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 8 valves: a wrong order closes every opened valve with a clank, and the right order still opens the barrier.</summary>
    public sealed class Level08ValveTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator WrongValve_ClosesOpenedValves_ThenCorrectOrderOpensBarrier()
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
            var barrier = GameObject.Find("Sewer Barrier").GetComponent<GateInteractable>();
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
                Assert.That(barrier.IsOpen, Is.False);

                Assert.That(session.CompleteObjective("valve_a_opened"), Is.True);
                Assert.That(session.CompleteObjective("valve_b_opened"), Is.True);
                Assert.That(session.CompleteObjective("valve_c_opened"), Is.True);
                yield return null;
                Assert.That(barrier.IsOpen, Is.True, "Three valves in order should raise the barrier.");
            }
            finally
            {
                NoiseSystem.Emitted -= OnNoise;
            }
        }
    }
}
