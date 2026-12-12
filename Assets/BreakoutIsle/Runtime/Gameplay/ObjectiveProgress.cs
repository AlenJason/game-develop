using System;
using System.Collections.Generic;

namespace BreakoutIsle.Gameplay
{
    public enum ObjectiveStatus { Locked, Available, Completed }

    public sealed class ObjectiveProgress
    {
        private readonly LevelObjectiveSet _definition;
        private readonly QuestInventory _inventory;
        private readonly List<string> _completed = new List<string>();

        public IReadOnlyList<string> CompletedIds => _completed;
        public event Action<ObjectiveStepDefinition> Completed;
        public event Action<string> ObjectiveReset;
        /// <summary>A step was attempted out of order: (sequence group, attempted objective). Raised once per attempt,
        /// after the group's completed steps have been reset.</summary>
        public event Action<string, string> SequenceReset;

        public ObjectiveProgress(LevelObjectiveSet definition, QuestInventory inventory)
        {
            _definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            ValidateDefinition();
        }

        public ObjectiveStepDefinition Current
        {
            get
            {
                if (_definition.steps == null)
                    return null;
                foreach (var step in _definition.steps)
                    if (!step.optional && !_completed.Contains(step.id))
                        return step;
                return null;
            }
        }

        public bool IsCompleted(string objectiveId) => _completed.Contains(objectiveId);

        /// <summary>Every non-optional objective is done.</summary>
        public bool IsLevelComplete
        {
            get
            {
                if (_definition.steps != null)
                    foreach (var step in _definition.steps)
                        if (!step.optional && !_completed.Contains(step.id)) return false;
                return true;
            }
        }

        /// <summary>Needs nothing: no earlier objective, no item and not part of an order puzzle.</summary>
        public static bool IsFree(ObjectiveStepDefinition step) =>
            step != null && !Requires(step).GetEnumerator().MoveNext() &&
            string.IsNullOrEmpty(step.requiredQuestItemId) && string.IsNullOrEmpty(step.sequenceGroupId);

        public ObjectiveStatus Status(string objectiveId)
        {
            var step = Find(objectiveId) ?? throw new ArgumentException("Unknown objective " + objectiveId, nameof(objectiveId));
            if (_completed.Contains(step.id)) return ObjectiveStatus.Completed;
            return MissingObjectives(step).Count == 0 && MissingItem(step) == null ? ObjectiveStatus.Available : ObjectiveStatus.Locked;
        }

        /// <summary>Objectives still to do before this one: unmet requirements, or the earlier step of its order puzzle.</summary>
        public List<string> MissingObjectives(ObjectiveStepDefinition step)
        {
            var missing = new List<string>();
            foreach (var id in Requires(step))
                if (!_completed.Contains(id) && !missing.Contains(id)) missing.Add(id);
            if (!string.IsNullOrEmpty(step.sequenceGroupId))
            {
                var next = NextSequenceStep(step.sequenceGroupId);
                if (next != null && !ReferenceEquals(next, step) && !missing.Contains(next.id)) missing.Add(next.id);
            }
            return missing;
        }

        /// <summary>The quest item this objective needs and Rook does not carry, or null.</summary>
        public string MissingItem(ObjectiveStepDefinition step) =>
            !string.IsNullOrEmpty(step.requiredQuestItemId) && !_inventory.HasQuestItem(step.requiredQuestItemId) ? step.requiredQuestItemId : null;

        // ponytail: also reads the legacy prerequisite fields until the assets are migrated to `requires`.
        private static IEnumerable<string> Requires(ObjectiveStepDefinition step)
        {
            if (step.requires != null)
                foreach (var id in step.requires) if (!string.IsNullOrEmpty(id)) yield return id;
            if (!string.IsNullOrEmpty(step.prerequisiteId)) yield return step.prerequisiteId;
            if (step.requiredCompletedObjectiveIds != null)
                foreach (var id in step.requiredCompletedObjectiveIds) if (!string.IsNullOrEmpty(id)) yield return id;
        }

        public bool TryComplete(string objectiveId)
        {
            var step = Find(objectiveId);
            if (step == null || _completed.Contains(step.id))
                return false;
            if (!string.IsNullOrEmpty(step.sequenceGroupId) && !ReferenceEquals(step, NextSequenceStep(step.sequenceGroupId)))
            {
                ResetSequence(step.sequenceGroupId);
                SequenceReset?.Invoke(step.sequenceGroupId, step.id);
                return false;
            }
            if (!HasPrerequisites(step) ||
                (!string.IsNullOrEmpty(step.requiredQuestItemId) && !_inventory.HasQuestItem(step.requiredQuestItemId)))
                return false;

            if (step.consumeRequiredItem && !_inventory.RemoveQuestItem(step.requiredQuestItemId))
                return false;
            _completed.Add(step.id);
            if (!string.IsNullOrEmpty(step.rewardQuestItemId))
                _inventory.AddQuestItem(step.rewardQuestItemId);
            Completed?.Invoke(step);
            return true;
        }

        public bool TryRestoreCompleted(IReadOnlyList<string> objectiveIds)
        {
            if (!CanRestoreCompleted(objectiveIds)) return false;
            _completed.Clear();
            for (var i = 0; i < objectiveIds.Count; i++)
                _completed.Add(objectiveIds[i]);
            return true;
        }

        public bool CanRestoreCompleted(IReadOnlyList<string> objectiveIds)
        {
            if (objectiveIds == null) return false;
            var candidate = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in objectiveIds)
                if (Find(id) == null || !candidate.Add(id)) return false;
            foreach (var step in _definition.steps)
                if (candidate.Contains(step.id) && !HasPrerequisites(step, candidate)) return false;
            foreach (var group in SequenceGroups())
            {
                var missingSeen = false;
                foreach (var step in group)
                {
                    if (!candidate.Contains(step.id)) missingSeen = true;
                    else if (missingSeen) return false;
                }
            }
            return true;
        }

        private void VisitForCycle(ObjectiveStepDefinition step, Dictionary<string, int> state)
        {
            state.TryGetValue(step.id, out var mark);
            if (mark == 2) return;
            if (mark == 1) throw new ArgumentException("Objective requirements form a cycle through " + step.id + ".", nameof(_definition));
            state[step.id] = 1;
            foreach (var id in Requires(step)) VisitForCycle(Find(id), state);
            state[step.id] = 2;
        }

        private bool HasPrerequisites(ObjectiveStepDefinition step, HashSet<string> completed = null)
        {
            foreach (var id in Requires(step))
                if (completed != null ? !completed.Contains(id) : !_completed.Contains(id)) return false;
            return true;
        }

        private ObjectiveStepDefinition NextSequenceStep(string groupId)
        {
            ObjectiveStepDefinition next = null;
            foreach (var step in _definition.steps)
                if (step.sequenceGroupId == groupId && !_completed.Contains(step.id) &&
                    (next == null || step.sequenceIndex < next.sequenceIndex)) next = step;
            return next;
        }

        private void ResetSequence(string groupId)
        {
            var resetIds = new List<string>();
            _completed.RemoveAll(id =>
            {
                var step = Find(id);
                var reset = step != null && step.sequenceGroupId == groupId;
                if (reset) resetIds.Add(id);
                return reset;
            });
            foreach (var id in resetIds) ObjectiveReset?.Invoke(id);
        }

        private IEnumerable<List<ObjectiveStepDefinition>> SequenceGroups()
        {
            var groups = new Dictionary<string, List<ObjectiveStepDefinition>>(StringComparer.Ordinal);
            foreach (var step in _definition.steps)
            {
                if (string.IsNullOrEmpty(step.sequenceGroupId)) continue;
                if (!groups.TryGetValue(step.sequenceGroupId, out var group))
                    groups.Add(step.sequenceGroupId, group = new List<ObjectiveStepDefinition>());
                group.Add(step);
            }
            foreach (var group in groups.Values)
                group.Sort((a, b) => a.sequenceIndex.CompareTo(b.sequenceIndex));
            return groups.Values;
        }

        public ObjectiveStepDefinition Find(string objectiveId)
        {
            if (_definition.steps == null)
                return null;
            foreach (var step in _definition.steps)
                if (step.id == objectiveId)
                    return step;
            return null;
        }

        private void ValidateDefinition()
        {
            if (_definition.steps == null)
                throw new ArgumentException("Objective definitions are missing.", nameof(_definition));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sequenceIndices = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            foreach (var step in _definition.steps)
            {
                if (step == null || string.IsNullOrWhiteSpace(step.id) || !ids.Add(step.id))
                    throw new ArgumentException("Objective steps must have nonempty unique IDs.", nameof(_definition));
                if (step.consumeRequiredItem && string.IsNullOrWhiteSpace(step.requiredQuestItemId))
                    throw new ArgumentException("A consuming objective must require an item.", nameof(_definition));
                if (!string.IsNullOrEmpty(step.rewardQuestItemId) && string.IsNullOrWhiteSpace(step.rewardQuestItemId))
                    throw new ArgumentException("A reward item ID cannot be whitespace.", nameof(_definition));
                if (!string.IsNullOrEmpty(step.sequenceGroupId))
                {
                    if (string.IsNullOrWhiteSpace(step.sequenceGroupId))
                        throw new ArgumentException("Sequence group IDs cannot be whitespace.", nameof(_definition));
                    if (step.sequenceIndex < 0) throw new ArgumentException("Sequence indices cannot be negative.", nameof(_definition));
                    if (!sequenceIndices.TryGetValue(step.sequenceGroupId, out var indices))
                        sequenceIndices.Add(step.sequenceGroupId, indices = new HashSet<int>());
                    if (!indices.Add(step.sequenceIndex)) throw new ArgumentException("Sequence indices must be unique within a group.", nameof(_definition));
                }
            }
            foreach (var step in _definition.steps)
            {
                if (!string.IsNullOrEmpty(step.prerequisiteId) && (string.IsNullOrWhiteSpace(step.prerequisiteId) || !ids.Contains(step.prerequisiteId)))
                    throw new ArgumentException("Objective prerequisite references an unknown objective.", nameof(_definition));
                foreach (var requiredId in Requires(step))
                {
                    if (!ids.Contains(requiredId)) throw new ArgumentException("Objective requirement references an unknown objective.", nameof(_definition));
                    if (requiredId == step.id) throw new ArgumentException("Objective " + step.id + " requires itself.", nameof(_definition));
                }
                if (!string.IsNullOrEmpty(step.sequenceGroupId) && Requires(step).GetEnumerator().MoveNext())
                    throw new ArgumentException("Order-puzzle objective " + step.id + " cannot also have requirements.", nameof(_definition));
            }
            var state = new Dictionary<string, int>(StringComparer.Ordinal);   // 1 = visiting, 2 = done
            foreach (var step in _definition.steps) VisitForCycle(step, state);
        }
    }
}
