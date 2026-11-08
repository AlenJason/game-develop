using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    [Serializable]
    public struct ObjectiveCheckpoint
    {
        public string objectiveId;
        public string checkpointId;
    }

    /// <summary>
    /// Requests a checkpoint save when an authored key objective completes.
    /// </summary>
    public sealed class ObjectiveCheckpointRelay : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private CheckpointSaveCoordinator coordinator;
        [SerializeField] private ObjectiveCheckpoint[] checkpoints = Array.Empty<ObjectiveCheckpoint>();

        private bool _subscribed;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (coordinator == null) coordinator = FindAnyObjectByType<CheckpointSaveCoordinator>();
        }

        private void OnEnable()
        {
            if (_subscribed || session == null) return;
            session.ObjectiveCompleted += OnObjectiveCompleted;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed || session == null) return;
            session.ObjectiveCompleted -= OnObjectiveCompleted;
            _subscribed = false;
        }

        private void OnObjectiveCompleted(string objectiveId)
        {
            if (coordinator == null || checkpoints == null) return;
            foreach (var checkpoint in checkpoints)
                if (checkpoint.objectiveId == objectiveId && !string.IsNullOrWhiteSpace(checkpoint.checkpointId))
                    coordinator.RequestSave(checkpoint.checkpointId);
        }
    }
}
