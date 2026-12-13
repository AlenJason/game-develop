using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    public sealed class PrisonPatrolTests
    {
        private static readonly FieldInfo PatrolPoints = typeof(GuardBrain)
            .GetField("patrolPoints", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo WaypointPause = typeof(GuardBrain)
            .GetField("waypointPauseSeconds", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnityTest]
        public IEnumerator Level01Patrols() => CheckPatrols("Level01_Prison", 2);

        [UnityTest]
        public IEnumerator Level02Patrols() => CheckPatrols("Level02_DiningLaundry", 3);

        [UnityTest]
        public IEnumerator Level03Patrols() => CheckPatrols("Level03_PrisonYard", 4);

        private static IEnumerator CheckPatrols(string scene, int guardCount)
        {
            var previousFramerate = Time.captureFramerate;
            var previousTimeScale = Time.timeScale;
            try
            {
                Time.captureFramerate = 50;
                Time.timeScale = 1f;
                yield return SceneManager.LoadSceneAsync(scene);
                var player = Object.FindAnyObjectByType<PlayerStealthState>();
                player.EnterHidingSpot(Object.FindAnyObjectByType<HidingSpot>(), witnessed: false);
                Assert.That(player.IsHidden, Is.True);
                GuardBrain.ResetAllToBaseline();

                var guards = Object.FindObjectsByType<GuardBrain>();
                Assert.That(guards, Has.Length.EqualTo(guardCount));
                var routes = guards.Select(guard => (Transform[])PatrolPoints.GetValue(guard)).ToArray();
                var bodies = guards.Select(guard => guard.GetComponent<Rigidbody2D>()).ToArray();
                var previousPositions = bodies.Select(body => body.position).ToArray();
                var visited = new int[guardCount];
                var stationary = new float[guardCount];
                var longestPause = new float[guardCount];
                var end = Time.fixedTime + 65f;

                while (Time.fixedTime < end)
                {
                    yield return new WaitForFixedUpdate();
                    for (var i = 0; i < guards.Length; i++)
                    {
                        var position = bodies[i].position;
                        if ((position - previousPositions[i]).sqrMagnitude < 0.000025f)
                            stationary[i] += Time.fixedDeltaTime;
                        else
                            stationary[i] = 0f;
                        longestPause[i] = Mathf.Max(longestPause[i], stationary[i]);
                        previousPositions[i] = position;

                        var route = routes[i];
                        if (Vector2.Distance(position, route[visited[i] % route.Length].position) <= 0.12f)
                            visited[i]++;
                    }
                }

                var failures = new List<string>();
                for (var i = 0; i < guards.Length; i++)
                {
                    var allowedPause = 0.35f + (float)WaypointPause.GetValue(guards[i]);
                    if (visited[i] < 2 * routes[i].Length || longestPause[i] >= allowedPause)
                        failures.Add($"{guards[i].name}: visited {visited[i]}/{2 * routes[i].Length} required waypoints, " +
                            $"longest pause {longestPause[i]:F2}s, final position {previousPositions[i]:F2}.");
                }
                Assert.That(failures, Is.Empty, string.Join("\n", failures));
            }
            finally
            {
                Time.captureFramerate = previousFramerate;
                Time.timeScale = previousTimeScale;
            }
        }
    }
}
