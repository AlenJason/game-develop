using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using NUnit.Framework;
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
