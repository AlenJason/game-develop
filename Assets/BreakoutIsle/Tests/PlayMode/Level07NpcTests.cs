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
    /// <summary>Level 7 bystanders in the real scene: on-sight alarm in prison clothes, disguise, and the pawnshop owner's walk.</summary>
    public sealed class Level07NpcTests
    {
        private const string Scene = "Level07_ShantyTown";

        [UnityTest, Timeout(120000)]
        public IEnumerator Civilians_ShoutOnSightOfPrisonClothes_AndPoliceRunOver_ButNotInDisguise()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<LevelSession>();
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            var witnesses = Object.FindObjectsByType<CivilianWitness>(FindObjectsSortMode.None);
            var west = witnesses.Single(w => w.name == "Stall Vendor West");
            var east = witnesses.Single(w => w.name == "Stall Vendor East");
            // Ghost mode switched every guard off; bring back the square patrol to answer the shout.
            var patrol = Object.FindObjectsByType<GuardBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(g => g.name == "Square Patrol");
            patrol.gameObject.SetActive(true);
            patrol.enabled = true;
            yield return null;

            session.SetOutfit("prison");
            yield return StandInFrontOf(west, motor);
            yield return Seconds(0.2f);
            Assert.That(west.AlarmCount, Is.EqualTo(1), "Prison clothes in view raise the alarm at once.");
            Assert.That(patrol.State, Is.EqualTo(GuardState.Chase), "The nearby patrol runs to the shout.");
            Assert.That(west.transform.Find("Alert").gameObject.activeSelf, Is.True, "The witness shows a \"!\".");
            patrol.gameObject.SetActive(false);

            session.SetOutfit("civilian");
            yield return StandInFrontOf(east, motor);
            yield return Seconds(3f);
            Assert.That(east.AlarmCount, Is.Zero, "Walking past in civilian clothes stays unnoticed.");
            Assert.That(east.SuspicionTimer, Is.Zero);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PawnshopOwner_LeavesCounterForThrownItem_AndReturns()
        {
            yield return Load();
            var owner = Object.FindAnyObjectByType<PawnshopOwner>();
            var post = (Vector2)owner.transform.position;

            NoiseSystem.Land(new Vector2(30f, 20f), 6f);
            yield return null;
            Assert.That(owner.State, Is.EqualTo(OwnerState.AtCounter), "Noise outside the shop is ignored.");

            NoiseSystem.Land(new Vector2(69.6f, 17.4f), 6f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Investigating));
            yield return Until(() => owner.State == OwnerState.Waiting, 10f);
            Assert.That(Vector2.Distance(owner.transform.position, new Vector2(69.6f, 17.4f)), Is.LessThan(0.2f));
            yield return Until(() => owner.State == OwnerState.AtCounter, 15f);
            Assert.That(Vector2.Distance(owner.transform.position, post), Is.LessThan(0.2f), "Owner walks back to the post.");

            // A can stopped by the counter's front (just off the floor strip) is still heard; the owner walks to the floor.
            NoiseSystem.Land(new Vector2(72f, 20.2f), 6f);
            Assert.That(owner.State, Is.EqualTo(OwnerState.Investigating), "Noise against the counter is heard.");
            yield return Until(() => owner.State == OwnerState.Waiting, 10f);
            Assert.That(owner.transform.position.y, Is.LessThan(19.8f), "Owner stays on the shop floor.");
        }

        private static IEnumerator Load()
        {
            if (!Application.CanStreamedLevelBeLoaded(Scene)) Assert.Ignore(Scene + " is not in the build yet.");
            Time.captureFramerate = 30;
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return null;
            var coordinator = Object.FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (!coordinator.StartNewGame("city-07-start"))
                Assert.That(coordinator.ConfirmRestartAndStartNewGame("city-07-start"), Is.True);
            yield return null;
            QaGhostMode.Apply();
        }

        private static IEnumerator StandInFrontOf(CivilianWitness witness, PlayerMotor motor)
        {
            witness.Steered = true;
            witness.Facing = Vector2.down;
            motor.RestoreAt(witness.transform.position + new Vector3(0f, -2.6f, 0f));
            yield return new WaitForFixedUpdate();
        }

        private static IEnumerator Seconds(float s)
        {
            var end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float timeout)
        {
            var end = Time.time + timeout;
            while (!condition() && Time.time < end) yield return null;
            Assert.That(condition(), Is.True, "Timed out after " + timeout + " s.");
        }
    }
}
