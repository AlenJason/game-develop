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
        public IEnumerator WallBreakersAreReachableFromTheFloorAndControlTheirOwnSearchlights()
        {
            yield return LoadLevel();
            var (player, _, lights) = ResolveScene();
            var breakers = Object.FindObjectsByType<PowerSwitchInteractable>().OrderBy(breaker => breaker.StableId).ToArray();
            Assert.That(breakers.Select(breaker => breaker.StableId), Is.EqualTo(new[] { "tower-a-breaker", "tower-b-breaker" }));

            for (var i = 0; i < breakers.Length; i++)
            {
                var breaker = breakers[i];
                var cabinet = breaker.GetComponentInChildren<SpriteRenderer>();
                Assert.That(cabinet.bounds.center.y, Is.GreaterThan(14f));
                Assert.That(cabinet.sprite.name, Is.EqualTo("breaker_00"));
                player.GetComponent<PlayerMotor>().RestoreAt((Vector2)breaker.transform.position + Vector2.down * 0.9f);
                Physics2D.SyncTransforms();
                yield return null;
                Assert.That(player.Current, Is.SameAs(breaker));
                player.TryInteract();

                var letter = i == 0 ? "A" : "B";
                Assert.That(lights.Single(light => light.name == $"Tower {letter} Searchlight").IsPowered, Is.False);
                Assert.That(lights.Count(light => light.IsPowered), Is.EqualTo(1 - i));
                foreach (var spotlight in lights)
                {
                    var beam = spotlight.transform.Find("Beam");
                    Assert.That(beam.GetComponent<SpriteRenderer>().enabled, Is.EqualTo(spotlight.IsPowered));
                    Assert.That(beam.Find("Detection boundary"), Is.Null);
                }
                yield return new WaitForSeconds(0.35f);
                Assert.That(cabinet.sprite.name, Is.EqualTo("breaker_03"));
            }
        }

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
            var sparks = gate.GetComponentInChildren<ParticleSystem>();
            Assert.That(sparks.isPlaying, Is.True);
            Assert.That(player.GetComponent<PlayerInputReader>().GameplayBlocked, Is.False,
                "The cutting gesture must leave movement available to cancel the cut.");
            var motor = player.GetComponent<PlayerMotor>();
            motor.RestoreAt(gate.InteractionContact + Vector2.right * 0.3f);
            yield return null;
            yield return null;
            Assert.That(sparks.isPlaying, Is.False, "Aborting must stop the contact effect.");
            Assert.That(gate.IsOpen, Is.False);
            Assert.That(player.Session.Inventory.HasQuestItem("wire_cutters"), Is.True);

            motor.RestoreAt(gate.InteractionContact);
            Assert.That(gate.Interact(player), Is.True);
            for (var elapsed = 0f; elapsed < 4f && !gate.IsOpen; elapsed += Time.deltaTime)
                yield return null;
            Assert.That(gate.IsOpen, Is.True);
            Assert.That(sparks.isPlaying, Is.False);
            Assert.That(gate.transform.Find("Worn Fence Ties").gameObject.activeSelf, Is.False);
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
