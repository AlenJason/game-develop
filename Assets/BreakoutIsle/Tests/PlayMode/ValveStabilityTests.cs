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
    /// Regression: using a valve (Level 5 dam valve, Level 8 sewer valves) must not move the valve, its drawn sprite or
    /// its colliders, and must not push the player; checked frame by frame for a few seconds after the interaction.
    /// </summary>
    public sealed class ValveStabilityTests
    {
        private const float Tolerance = 0.01f;

        [UnitySetUp]
        public IEnumerator SetUp() { Time.captureFramerate = 30; yield return null; }

        [UnityTearDown]
        public IEnumerator TearDown() { Time.captureFramerate = 0; yield return null; }

        [UnityTest, Timeout(120000)]
        public IEnumerator DamValve_StaysPut_WhenTurned()
        {
            yield return Load("Level05_Swamp", "forest-05-start");
            yield return UseAndWatch("Dam Valve", new Vector2(16.5f, 32.6f), Vector2.up, "dam_gate_lowered");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SewerValve_StaysPut_WhenTurnedAndWhenResetOutOfOrder()
        {
            yield return Load("Level08_Sewer", "city-08-start");
            Object.FindAnyObjectByType<LevelSession>().Inventory.AddQuestItem("cipher_note");
            var circle = GameObject.Find("Valve Circle");
            Assert.That(circle, Is.Not.Null);
            yield return UseAndWatch("Valve Circle", (Vector2)circle.transform.position + new Vector2(0f, -1.1f), Vector2.up, "valve_a_opened");
            // Out of order: the square valve clanks and every opened valve snaps shut — nothing may move either.
            var square = GameObject.Find("Valve Square");
            yield return UseAndWatch("Valve Square", (Vector2)square.transform.position + new Vector2(0f, -1.1f), Vector2.up, null, "Valve Circle");
        }

        private static IEnumerator Load(string scene, string checkpoint)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build.");
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(checkpoint))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame(checkpoint), Is.True);
            yield return null;
            QaGhostMode.Apply();
        }

        private static IEnumerator UseAndWatch(string valveName, Vector2 standAt, Vector2 face, string expectObjective, string alsoWatch = null)
        {
            var valve = GameObject.Find(valveName);
            Assert.That(valve, Is.Not.Null, valveName + " missing");
            var watched = alsoWatch != null ? new[] { valve, GameObject.Find(alsoWatch) } : new[] { valve };
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var body = player.GetComponent<Rigidbody2D>();
            var input = player.GetComponent<PlayerInputReader>();

            body.position = standAt;
            player.transform.position = standAt;
            input.SetScriptedInput(face * 0.2f);
            for (var i = 0; i < 4; i++) yield return null;
            input.ClearScriptedInput();
            for (var i = 0; i < 10; i++) yield return null;

            var pos = new Vector3[watched.Length];
            var bounds = new Bounds[watched.Length];
            for (var i = 0; i < watched.Length; i++)
            {
                pos[i] = watched[i].transform.position;
                bounds[i] = watched[i].GetComponent<SpriteRenderer>().bounds;
            }
            var playerBefore = body.position;

            input.PressScriptedInteract();
            var session = Object.FindAnyObjectByType<LevelSession>();
            var maxValveDrift = 0f;
            var maxSpriteDrift = 0f;
            var maxPlayerDrift = 0f;
            for (var t = 0f; t < 3f; t += Time.deltaTime)
            {
                yield return null;
                for (var i = 0; i < watched.Length; i++)
                {
                    maxValveDrift = Mathf.Max(maxValveDrift, Vector3.Distance(pos[i], watched[i].transform.position));
                    var b = watched[i].GetComponent<SpriteRenderer>().bounds;
                    maxSpriteDrift = Mathf.Max(maxSpriteDrift, Vector3.Distance(bounds[i].center, b.center), Vector3.Distance(bounds[i].size, b.size));
                }
                maxPlayerDrift = Mathf.Max(maxPlayerDrift, Vector2.Distance(playerBefore, body.position));
            }
            if (expectObjective != null)
                Assert.That(session.Progress.IsCompleted(expectObjective), Is.True, valveName + " was not used (" + expectObjective + ")");
            Debug.Log($"[ValveStability] {valveName}: valve drift {maxValveDrift:F4}, sprite drift {maxSpriteDrift:F4}, player drift {maxPlayerDrift:F4}");
            Assert.That(maxValveDrift, Is.LessThan(Tolerance), valveName + " moved after being used");
            Assert.That(maxSpriteDrift, Is.LessThan(Tolerance), valveName + " sprite shifted after being used");
            Assert.That(maxPlayerDrift, Is.LessThan(0.15f), "Player was pushed while using " + valveName);
        }
    }
}
