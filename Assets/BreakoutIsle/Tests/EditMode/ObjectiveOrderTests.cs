using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using BreakoutIsle.UI;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    public sealed class ObjectiveOrderTests
    {
        private readonly List<Object> _assets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [Test]
        public void FreeObjective_IsAvailableAtOnce()
        {
            var progress = Progress(out _, new ObjectiveStepDefinition { id = "free" });
            Assert.That(ObjectiveProgress.IsFree(progress.Find("free")), Is.True);
            Assert.That(progress.Status("free"), Is.EqualTo(ObjectiveStatus.Available));
        }

        [Test]
        public void ChainedObjective_IsLocked_UntilItsRequirementsAreDone()
        {
            var progress = Progress(out _,
                new ObjectiveStepDefinition { id = "a" },
                new ObjectiveStepDefinition { id = "b" },
                new ObjectiveStepDefinition { id = "c", requires = new[] { "a", "b" } });
            var c = progress.Find("c");
            Assert.That(ObjectiveProgress.IsFree(c), Is.False);
            Assert.That(progress.Status("c"), Is.EqualTo(ObjectiveStatus.Locked));
            Assert.That(progress.MissingObjectives(c), Is.EqualTo(new[] { "a", "b" }));

            Assert.That(progress.TryComplete("a"), Is.True);
            Assert.That(progress.MissingObjectives(c), Is.EqualTo(new[] { "b" }));
            Assert.That(progress.TryComplete("b"), Is.True);
            Assert.That(progress.Status("c"), Is.EqualTo(ObjectiveStatus.Available));
            Assert.That(progress.TryComplete("c"), Is.True);
            Assert.That(progress.Status("c"), Is.EqualTo(ObjectiveStatus.Completed));
        }

        [Test]
        public void MissingItem_LocksTheObjective_UntilPickedUp()
        {
            var progress = Progress(out var inventory, new ObjectiveStepDefinition { id = "gate", requiredQuestItemId = "key" });
            var gate = progress.Find("gate");
            Assert.That(ObjectiveProgress.IsFree(gate), Is.False);
            Assert.That(progress.MissingItem(gate), Is.EqualTo("key"));
            Assert.That(progress.Status("gate"), Is.EqualTo(ObjectiveStatus.Locked));

            inventory.AddQuestItem("key");
            Assert.That(progress.MissingItem(gate), Is.Null);
            Assert.That(progress.Status("gate"), Is.EqualTo(ObjectiveStatus.Available));
        }

        [Test]
        public void LevelComplete_IgnoresOptionalObjectives()
        {
            var progress = Progress(out _,
                new ObjectiveStepDefinition { id = "main" },
                new ObjectiveStepDefinition { id = "extra", optional = true });
            Assert.That(progress.IsLevelComplete, Is.False);
            Assert.That(progress.TryComplete("main"), Is.True);
            Assert.That(progress.IsLevelComplete, Is.True);
        }

        [Test]
        public void FreeObjectives_CompleteInAnyOrder_RegardlessOfListPosition()
        {
            var progress = Progress(out _,
                new ObjectiveStepDefinition { id = "first" },
                new ObjectiveStepDefinition { id = "second" },
                new ObjectiveStepDefinition { id = "last", requires = new[] { "first", "second" } });
            Assert.That(progress.TryComplete("last"), Is.False, "chained step waits for its requirements");
            Assert.That(progress.TryComplete("second"), Is.True, "a free step later in the list is doable first");
            Assert.That(progress.TryComplete("first"), Is.True);
            Assert.That(progress.TryComplete("last"), Is.True);
        }

        [Test]
        public void Restore_AcceptsFreeStepsDoneOutOfListOrder_RejectsMissingRequirements()
        {
            var progress = Progress(out _,
                new ObjectiveStepDefinition { id = "a" },
                new ObjectiveStepDefinition { id = "b" },
                new ObjectiveStepDefinition { id = "c", requires = new[] { "a" } });
            Assert.That(progress.CanRestoreCompleted(new[] { "b" }), Is.True);
            Assert.That(progress.CanRestoreCompleted(new[] { "b", "c" }), Is.False, "c without a");
            Assert.That(progress.CanRestoreCompleted(new[] { "a", "c" }), Is.True);
        }

        [Test]
        public void Validate_RejectsUnknownSelfAndCyclicRequirements_AndRequirementsOnPuzzleSteps()
        {
            Assert.Throws<System.ArgumentException>(() => Progress(out _, new ObjectiveStepDefinition { id = "a", requires = new[] { "ghost" } }));
            Assert.Throws<System.ArgumentException>(() => Progress(out _, new ObjectiveStepDefinition { id = "a", requires = new[] { "a" } }));
            Assert.Throws<System.ArgumentException>(() => Progress(out _,
                new ObjectiveStepDefinition { id = "a", requires = new[] { "b" } },
                new ObjectiveStepDefinition { id = "b", requires = new[] { "a" } }));
            Assert.Throws<System.ArgumentException>(() => Progress(out _,
                new ObjectiveStepDefinition { id = "a" },
                new ObjectiveStepDefinition { id = "v", sequenceGroupId = "valves", requires = new[] { "a" } }));
        }

        [Test]
        public void BlockedReason_NamesTheMissingItemOrTheObjectiveToDoFirst()
        {
            var progress = Progress(out var inventory,
                new ObjectiveStepDefinition { id = "power", description = "Tắt điện" },
                new ObjectiveStepDefinition { id = "chest", requires = new[] { "power" }, requiredQuestItemId = "laundry_chest_key" },
                new ObjectiveStepDefinition { id = "door", requires = new[] { "power" }, blockedMessage = "Cửa kẹt." });
            var chest = progress.Find("chest");
            Assert.That(QuestText.BlockedReason(progress, chest), Is.EqualTo("Cần: Chìa khóa hòm giặt"));
            inventory.AddQuestItem("laundry_chest_key");
            Assert.That(QuestText.BlockedReason(progress, chest), Is.EqualTo("Cần làm trước: Tắt điện"));
            Assert.That(QuestText.BlockedReason(progress, progress.Find("door")), Is.EqualTo("Cửa kẹt."), "own message wins");
            progress.TryComplete("power");
            Assert.That(QuestText.BlockedReason(progress, chest), Is.Null);
        }

        // Free (doable any time) objectives per level, as approved in Docs/_specs/objective-order.md.
        [TestCase("Level01_Objectives", "find-spoon")]
        [TestCase("Level02_Objectives", "power_cut", "laundry_chest_key_found")]
        [TestCase("Level03_Objectives", "wirecutters_found", "tower_power_a_off", "tower_power_b_off")]
        [TestCase("Level04_Objectives", "map_piece_a_found", "map_piece_b_found", "map_piece_c_found")]
        [TestCase("Level05_Objectives", "dam_gate_lowered")]
        [TestCase("Level06_Objectives", "electric_fence_disabled")]
        [TestCase("Level07_Objectives", "civilian_clothes_found")]
        [TestCase("Level08_Objectives", "pickaxe_found")]
        [TestCase("Level09_Objectives", "market_cameras_disabled", "port_pass_found")]
        [TestCase("Level10_Objectives")]
        [TestCase("Switch0607_Objectives", "city_edge_reached")]
        public void LevelAsset_IsValid_AndHasTheApprovedFreeObjectives(string asset, params string[] free)
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>("Assets/BreakoutIsle/Data/" + asset + ".asset");
            Assert.That(set, Is.Not.Null, asset);
            Assert.DoesNotThrow(() => new ObjectiveProgress(set, new QuestInventory()), "requirements validate");
            Assert.That(set.steps.Where(ObjectiveProgress.IsFree).Select(step => step.id), Is.EquivalentTo(free));
        }

        [Test]
        public void Checklist_TicksFreeObjectives_AndNumbersTheMainQuestSteps()
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>("Assets/BreakoutIsle/Data/Level02_Objectives.asset");
            var inventory = new QuestInventory();
            var progress = new ObjectiveProgress(set, inventory);
            Assert.That(progress.TryComplete("power_cut"), Is.True);
            Assert.That(progress.TryComplete("laundry_chest_key_found"), Is.True);
            inventory.AddQuestItem("laundry_chest_key");
            Assert.That(progress.TryComplete("yard_gate_key_found"), Is.True);

            Assert.That(ObjectiveChecklistText.Build(progress, set), Is.EqualTo(
                "NHIỆM VỤ\n" +
                "✓  Tắt điện ở phòng kỹ thuật\n" +
                "✓  Tìm chìa khóa hòm trong phòng giặt\n" +
                "Mở cổng ra sân tù bằng chìa trong hòm:\n" +
                "<color=#8C8C8C>    1. Mở hòm lấy chìa khóa cổng sân  ✓</color>\n" +
                "    2. Qua phòng giặt, mở cổng sân"));
        }

        [Test]
        public void Checklist_WithoutFreeObjectives_ShowsOnlyTheMainQuest()
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>("Assets/BreakoutIsle/Data/Level10_Objectives.asset");
            var text = ObjectiveChecklistText.Build(new ObjectiveProgress(set, new QuestInventory()), set);
            Assert.That(text, Does.StartWith("NHIỆM VỤ\nTrốn thoát bằng ca nô:\n    1. Quẹt thẻ mở cổng cảng\n"));
            Assert.That(text, Does.Contain("    7. "));
            Assert.That(text, Does.Not.Contain("□"));
        }

        private ObjectiveProgress Progress(out QuestInventory inventory, params ObjectiveStepDefinition[] steps)
        {
            var set = ScriptableObject.CreateInstance<LevelObjectiveSet>();
            set.steps = steps;
            _assets.Add(set);
            inventory = new QuestInventory();
            return new ObjectiveProgress(set, inventory);
        }
    }
}
