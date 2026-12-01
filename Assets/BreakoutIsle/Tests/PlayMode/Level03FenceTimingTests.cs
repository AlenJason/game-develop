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
    public sealed class Level03FenceTimingTests
    {
        [UnityTest]
        public IEnumerator BothPoweredSearchlightsBlockStartingTheCutWhenEitherCoversRook()
        {
            yield return LoadLevel();
            var (player, gate, lights) = ResolveScene();
            PrepareAtCut(player, gate);
            foreach (var light in lights) light.SetPowered(true);
            foreach (var light in lights) SetBeam(light, gate.InteractionContact);
            Assert.That(gate.Interact(player), Is.False);
            Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.True);
            Assert.That(gate.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator EitherRemainingSearchlightInterruptsTheCutButLeavingTheOtherOffAllowsRetry()
        {
            yield return LoadLevel();
            var (player, gate, lights) = ResolveScene();
            PrepareAtCut(player, gate);

            for (var activeIndex = 0; activeIndex < lights.Length; activeIndex++)
            {
                foreach (var light in lights) light.SetPowered(false);
                lights[activeIndex].SetPowered(true);
                SetBeam(lights[activeIndex], gate.InteractionContact + Vector2.left * 8f);
                Assert.That(gate.Interact(player), Is.True, $"Tower {activeIndex} should allow a cut while its beam is away.");
                SetBeam(lights[activeIndex], gate.InteractionContact);
                yield return null;
                yield return null;
                Assert.That(gate.IsOpen, Is.False, "A beam hit during cutting must cancel rather than open the gate.");
                Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.True, "The interrupted attempt retains the cutters.");
            }

            foreach (var light in lights) light.SetPowered(false);
            Assert.That(gate.Interact(player), Is.True, "Both disabled lights should allow a retry.");
            for (var elapsed = 0f; elapsed < 4f && !gate.IsOpen; elapsed += Time.deltaTime)
                yield return null;
            Assert.That(gate.IsOpen, Is.True, "The retry should complete after its authored duration.");
            Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.False, "Cutters are consumed only on successful completion.");
        }

        [UnityTest]
        public IEnumerator BothDisabledSearchlightsAllowTheCutToFinish()
        {
            yield return LoadLevel();
            var (player, gate, lights) = ResolveScene();
            PrepareAtCut(player, gate);
            foreach (var light in lights) light.SetPowered(false);

            Assert.That(gate.Interact(player), Is.True);
            Assert.That(gate.Prompt, Does.Contain("["), "The current interaction prompt shows the cut progress bar.");
            for (var elapsed = 0f; elapsed < 4f && !gate.IsOpen; elapsed += Time.deltaTime)
                yield return null;
            Assert.That(gate.IsOpen, Is.True);
            Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.False);
        }

        [UnityTest]
        public IEnumerator NaturalStaggerLeavesEnoughDarkTimeToCutWithBothLightsPowered()
        {
            yield return LoadLevel();
            var (player, gate, lights) = ResolveScene();
            PrepareAtCut(player, gate);
            foreach (var light in lights) light.SetPowered(true);
            var contact = gate.InteractionContact;
            player.GetComponent<PlayerMotor>().RestoreAt(contact);
            Physics2D.SyncTransforms();

            var sawFirstPass = false;
            var observedPass = new bool[lights.Length];
            var wait = 0f;
            while (!sawFirstPass && wait < 5f)
            {
                for (var i = 0; i < lights.Length; i++)
                {
                    observedPass[i] |= lights[i].Covers(contact);
                    sawFirstPass |= observedPass[i];
                }
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.That(sawFirstPass, Is.True, "A live searchlight must sweep through the actual cut contact.");

            var dark = false;
            wait = 0f;
            while (!dark && wait < 2f)
            {
                for (var i = 0; i < lights.Length; i++) observedPass[i] |= lights[i].Covers(contact);
                dark = lights.All(light => !light.Covers(contact));
                if (dark) break;
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.That(dark, Is.True, "The staggered live sweeps must leave a visible gap at the contact point.");
            player.TryInteract();
            Assert.That(gate.Prompt, Does.Contain("["), "Rook's actual interaction should start the live progress prompt.");

            wait = 0f;
            while (!gate.IsOpen && wait < 3.2f)
            {
                for (var i = 0; i < lights.Length; i++) observedPass[i] |= lights[i].Covers(contact);
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.That(gate.IsOpen, Is.True, "The dark gap should last through the complete timed cut.");
            Assert.That(player.Session.Progress.IsCompleted("tower_power_a_off"), Is.False);
            Assert.That(player.Session.Progress.IsCompleted("tower_power_b_off"), Is.False);

            wait = 0f;
            while (observedPass.Any(pass => !pass) && wait < 6f)
            {
                for (var i = 0; i < lights.Length; i++) observedPass[i] |= lights[i].Covers(contact);
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.That(observedPass, Is.All.True, "Both live beams should visibly cross the cut contact at staggered times.");
        }

        private static IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync("Level03_PrisonYard");
            yield return null;
            QaGhostMode.Apply();
            foreach (var coordinator in Object.FindObjectsByType<CheckpointSaveCoordinator>()) coordinator.enabled = false;
            foreach (var relay in Object.FindObjectsByType<ObjectiveCheckpointRelay>()) relay.enabled = false;
            foreach (var spotlight in Object.FindObjectsByType<SweepingSpotlight>()) spotlight.enabled = true;
        }

        private static (PlayerInteractor player, GateInteractable gate, SweepingSpotlight[] lights) ResolveScene()
        {
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var gate = Object.FindObjectsByType<GateInteractable>().Single(candidate => candidate.StableId == "yard-fence");
            var lights = Object.FindObjectsByType<SweepingSpotlight>();
            Assert.That(lights, Has.Length.EqualTo(2));
            Assert.That(gate.RequiresContactRange, Is.True, "The checked-in scene must receive the shared builder configuration.");
            return (player, gate, lights);
        }

        private static void PrepareAtCut(PlayerInteractor player, GateInteractable gate)
        {
            Assert.That(player.Session.CompleteObjective("wirecutters_found"), Is.True);
            player.GetComponent<PlayerMotor>().RestoreAt(gate.InteractionContact);
            Physics2D.SyncTransforms();
        }

        private static void SetBeam(SweepingSpotlight light, Vector2 position)
        {
            var beam = light.transform.Find("Beam");
            Assert.That(beam, Is.Not.Null);
            beam.position = position;
        }
    }
}
