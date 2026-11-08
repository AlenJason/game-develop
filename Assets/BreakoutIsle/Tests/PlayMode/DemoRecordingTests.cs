using System.Collections;
using System.IO;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>
    /// Explicit (not part of the normal suite): plays each level with live guards via the QA autopilot while recording
    /// 1280x720 frames for the demo videos. Run with graphics: -testFilter "Record_Level0X".
    /// </summary>
    [Explicit]
    public sealed class DemoRecordingTests
    {
        public static string OutputRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../qa-logs/frames"));

        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level01() => Record(0);
        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level02() => Record(1);
        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level03() => Record(2);
        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level04() => Record(3);
        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level05() => Record(4);
        [UnityTest, Timeout(1800000)] public IEnumerator Record_Level06() => Record(5);

        private static IEnumerator Record(int index)
        {
            var sceneName = QaRoutes.SceneOrder[index];
            var folder = Path.Combine(OutputRoot, sceneName);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            LogAssert.ignoreFailingMessages = true;
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame(QaRoutes.InitialCheckpoints[index]))
                coordinator.ConfirmRestartAndStartNewGame(QaRoutes.InitialCheckpoints[index]);
            var recorder = QaFrameRecorder.Begin(folder);
            yield return new WaitForSecondsRealtime(0.1f);
            for (var i = 0; i < 45; i++) yield return null; // ~1.5 s establishing shot

            var session = Object.FindAnyObjectByType<LevelSession>();
            var player = Object.FindAnyObjectByType<PlayerInteractor>().gameObject;
            var pilot = QaAutopilot.Attach(player, QaRoutes.For(sceneName));
            pilot.MaxRetries = 12;
            var frames = 0;
            while (frames++ < 30 * 400)
            {
                if (SceneManager.GetActiveScene().name != sceneName) break;
                if (pilot == null || pilot.Failed) break;
                if (pilot.Finished && session.Progress.Current == null)
                {
                    for (var i = 0; i < 90; i++) yield return null; // let the exit / victory screen play
                    break;
                }
                yield return null;
            }
            var completed = session == null || session.Progress == null || session.Progress.Current == null || SceneManager.GetActiveScene().name != sceneName;
            recorder.Stop();
            Object.Destroy(recorder.gameObject);
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(folder, "result.txt"),
                $"scene={sceneName}\ncompleted={completed}\ncaptures={(pilot != null ? pilot.Captures : -1)}\nframes={recorder.FrameCount}\nfailure={(pilot != null ? pilot.FailureReason : "")}\n");
            Assert.That(completed, Is.True, sceneName + " demo did not complete: " + (pilot != null ? pilot.FailureReason : "?"));
        }
    }
}
