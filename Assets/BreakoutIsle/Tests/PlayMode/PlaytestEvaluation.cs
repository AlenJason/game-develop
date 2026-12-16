using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>
    /// Explicit (not part of the normal suite): plays every level twice with live guards — a careful player on the QA stealth
    /// route and an impatient one that skips every wait — logging time, distance, detections and captures, with camera
    /// shots at each objective, into Logs/playtest/ (docs/PlaytestEvaluation-Plan.md).
    /// </summary>
    [Explicit]
    public sealed class PlaytestEvaluation
    {
        private const float RealTimeout = 300f;
        private static readonly string OutDir = Path.Combine("Logs", "playtest");

        [UnityTest, Timeout(7200000)]
        public IEnumerator PlayAllLevels()
        {
            LogAssert.ignoreFailingMessages = true;   // captures are logged as errors; here they are data, not failures
            Directory.CreateDirectory(OutDir);
            var report = new StringBuilder("# Playtest metrics\n\n");
            report.Append("| Level | Player | Result | Game time (s) | Distance | Captures | Suspicious | Chases | Objectives (s) |\n|---|---|---|---|---|---|---|---|---|\n");
            var layout = new StringBuilder("\n# Level contents\n\n| Level | Guards | Dogs | Cameras | Spotlights | Hiding spots | Pickups | Civilians | Objectives |\n|---|---|---|---|---|---|---|---|---|\n");
            for (var i = 0; i < QaRoutes.SceneOrder.Length; i++)
            {
                var scene = QaRoutes.SceneOrder[i];
                if (!Application.CanStreamedLevelBeLoaded(scene)) continue;
                foreach (var careful in new[] { true, false })
                {
                    var route = Route(scene, careful);
                    if (route.Count == 0) continue;
                    yield return PlayOne(i, scene, route, careful, report, careful ? layout : null);
                }
            }
            File.WriteAllText(Path.Combine(OutDir, "metrics.md"), report.ToString() + layout);
            Time.captureFramerate = 0;
            Assert.Pass();
        }

        private static List<QaAutopilot.Step> Route(string scene, bool careful)
        {
            var route = scene == "Level08_Sewer" ? QaRoutes.Level08(wrongValve: false)
                : scene == "Level10_Harbor" ? QaRoutes.Level10Stealth() : QaRoutes.For(scene);
            if (careful) return route;
            // The impatient player never waits for a guard to turn — every timing step is dropped.
            return route.Where(s => !(s is QaAutopilot.WaitFor || s is QaAutopilot.WaitClear || s is QaAutopilot.Wait)).ToList();
        }

        private static IEnumerator PlayOne(int index, string scene, List<QaAutopilot.Step> route, bool careful,
            StringBuilder report, StringBuilder layout)
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 30;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[index]))
                coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[index]);
            yield return null;

            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().gameObject;
            var guards = Object.FindObjectsByType<GuardBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var tag = scene.Split('_')[0] + (careful ? "_careful" : "_impatient");
            var shotDir = Path.Combine(OutDir, tag);
            Directory.CreateDirectory(shotDir);

            if (layout != null)
                layout.Append($"| {scene} | {guards.Length} | {Object.FindObjectsByType<PoliceDogBrain>(FindObjectsSortMode.None).Length} | " +
                              $"{Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None).Length} | " +
                              $"{Object.FindObjectsByType<SweepingSpotlight>(FindObjectsSortMode.None).Length} | " +
                              $"{Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length} | " +
                              $"{Object.FindObjectsByType<SupportItemPickup>(FindObjectsSortMode.None).Length} | " +
                              $"{Object.FindObjectsByType<CivilianWitness>(FindObjectsSortMode.None).Length} | " +
                              $"{(session != null && session.Objectives != null ? session.Objectives.steps.Length : 0)} |\n");

            var suspicious = 0;
            var chases = 0;
            foreach (var g in guards)
                g.StateChanged += s => { if (s == GuardState.Suspicious) suspicious++; else if (s == GuardState.Chase) chases++; };
            var objectives = new List<string>();
            var started = Time.time;
            var shot = 0;
            var pendingShots = new Queue<string>();
            pendingShots.Enqueue("start");
            if (session != null)
                session.ObjectiveCompleted += id => { objectives.Add($"{id}@{Time.time - started:F0}"); if (careful) pendingShots.Enqueue(id); };

            var pilot = QaAutopilot.Attach(player, route);
            pilot.MaxRetries = careful ? 8 : 5;
            pilot.EvasionEnabled = careful;
            QaAutopilot.TraceEnabled = false;
            var firstCaptureShot = false;
            var distance = 0f;
            var last = (Vector2)player.transform.position;
            var realStart = Time.unscaledTime;
            string result = null;
            while (result == null)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name != scene) { result = "qua màn"; break; }
                if (pilot == null || player == null) { result = "qua màn"; break; }
                var pos = (Vector2)player.transform.position;
                var step = (pos - last).magnitude;
                if (step < 2f) distance += step;   // door transitions teleport: not walked
                last = pos;
                if (!careful && !firstCaptureShot && pilot.Captures > 0) { firstCaptureShot = true; pendingShots.Enqueue("first-capture"); }
                while (pendingShots.Count > 0) Shoot(Path.Combine(shotDir, $"{shot++:00}_{pendingShots.Dequeue()}.png"));
                if (pilot.Failed) result = "HỎNG: " + pilot.FailureReason;
                else if (pilot.Finished && session != null && session.Progress != null && session.Progress.Current == null &&
                         index == QaRoutes.SceneOrder.Length - 1) result = "qua màn (kết thúc game)";
                else if (Time.unscaledTime - realStart > RealTimeout) result = "HỎNG: quá giờ ở bước " + pilot.CurrentLabel;
            }
            var captures = pilot != null ? pilot.Captures : 0;
            QaAutopilot.TraceEnabled = true;
            var line = $"| {scene} | {(careful ? "cẩn thận" : "vội vàng")} | {result} | {Time.time - started:F0} | {distance:F0} | {captures} | {suspicious} | {chases} | {string.Join(", ", objectives)} |";
            Debug.Log("[Eval] " + line);
            report.Append(line).Append('\n');
        }

        private static void Shoot(string path)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rt = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
