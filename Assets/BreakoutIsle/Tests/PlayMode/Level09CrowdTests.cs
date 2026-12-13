using System.Collections;
using System.Linq;
using BreakoutIsle.Gameplay;
using BreakoutIsle.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 9 crowds: blending in hides the player from cameras (and guards, same shadow rule), sprinting
    /// among the bystanders still gets them shouting, and a firecracker drags the crowd over.</summary>
    public sealed class Level09CrowdTests
    {
        private PlayerStealthState _player;
        private LevelSession _session;

        private IEnumerator Load()
        {
            const string scene = "Level09_NightMarket";
            if (!Application.CanStreamedLevelBeLoaded(scene)) Assert.Ignore(scene + " is not in the build yet.");
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-09-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-09-start"), Is.True);
            yield return null;
            QaGhostMode.Apply(); // guards off so nothing captures; witnesses and crowds stay live
            _player = Object.FindAnyObjectByType<PlayerStealthState>();
            _session = Object.FindAnyObjectByType<LevelSession>();
            _session.SetOutfit("civilian");
        }

        private IEnumerator Put(Vector2 at)
        {
            _player.GetComponent<Rigidbody2D>().position = at;
            _player.transform.position = at;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StandingInCrowd_HidesFromDistantCamera_ButNotOutsideIt()
        {
            yield return Load();
            var crowd = GameObject.Find("Crowd A");
            var camera = Object.FindObjectsByType<SecurityCamera>().First();
            camera.transform.SetPositionAndRotation(new Vector3(12.8f, 20f), Quaternion.Euler(0f, 0f, 90f)); // looks west down the stall lane
            Assert.That(camera.IsPowered, Is.True);

            yield return Put(crowd.transform.position);
            Assert.That(_player.GetComponent<PlayerStealthZone>().IsInDarkZone, Is.True, "Inside the crowd counts as shadow.");
            Assert.That(camera.CanObserve(_player), Is.False, "A camera 5 m away must miss the player in the crowd.");

            yield return Put(new Vector2(10f, 20f));
            Assert.That(_player.GetComponent<PlayerStealthZone>().IsInDarkZone, Is.False);
            Assert.That(camera.CanObserve(_player), Is.True, "Out of the crowd the same camera sees the player.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SprintingInCrowd_InDisguise_StaysUnnoticed()
        {
            yield return Load();
            var crowd = GameObject.Find("Crowd A");
            var witnesses = crowd.GetComponentsInChildren<CivilianWitness>();
            yield return Put(crowd.transform.position);
            var input = _player.GetComponent<PlayerInputReader>();
            var home = (Vector2)crowd.transform.position;
            for (var t = 0f; t < 4f && witnesses.All(w => w.AlarmCount == 0); t += Time.deltaTime)
            {
                var dx = home.x - _player.transform.position.x;
                input.SetScriptedInput(new Vector2(Mathf.Abs(dx) > 0.6f ? Mathf.Sign(dx) : (Mathf.Repeat(t, 0.4f) < 0.2f ? 1f : -1f), 0f), sprint: true);
                yield return null;
            }
            input.ClearScriptedInput();
            Assert.That(witnesses.All(w => w.AlarmCount == 0 && w.SuspicionTimer == 0f), Is.True,
                "Running in civilian clothes no longer draws a \"!\" from bystanders.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Firecracker_PullsCrowd_ThenItWalksBack()
        {
            yield return Load();
            var crowd = GameObject.Find("Crowd A").GetComponent<CrowdCluster>();
            var home = (Vector2)crowd.transform.position;
            var blast = home + new Vector2(4f, 0f);
            NoiseSystem.Land(blast, 3f); // a tin can does not move it
            yield return new WaitForSeconds(1f);
            Assert.That(Vector2.Distance(crowd.transform.position, home), Is.LessThan(0.05f));

            NoiseSystem.Land(blast, CrowdMotion.LureNoiseRadius);
            yield return new WaitForSeconds(3f);
            Assert.That(Vector2.Distance(crowd.transform.position, blast), Is.LessThan(1f), "Firecracker should pull the crowd.");
            yield return new WaitForSeconds(CrowdMotion.LureSeconds + 6f);
            Assert.That(Vector2.Distance(crowd.transform.position, home), Is.LessThan(0.1f), "The crowd returns home afterwards.");
        }
    }
}
