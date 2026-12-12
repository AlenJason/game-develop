using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    [Serializable]
    public sealed class ObjectiveStepDefinition
    {
        public string id;
        [TextArea] public string description;
        [Tooltip("Objectives that must be completed first. Empty + no item + no sequence = free (doable any time).")]
        public string[] requires;
        public string prerequisiteId;
        public string[] requiredCompletedObjectiveIds;
        public bool canCompleteOutOfOrder;
        [Tooltip("Optional objectives do not block the main objective chain or campaign completion.")]
        public bool optional;
        public string sequenceGroupId;
        public int sequenceIndex;
        public string requiredQuestItemId;
        public bool consumeRequiredItem;
        public string rewardQuestItemId;
        public string blockedMessage;
        public string completedMessage;
    }
}
