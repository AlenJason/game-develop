using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Completes a bookkeeping objective as soon as its requirements are met, e.g. assembling the map once all
    /// fragments are collected.
    /// </summary>
    public sealed class ObjectiveAutoCompleter : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private string objectiveId;
        [SerializeField] private string completionMessage;

        private bool _subscribed;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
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

        private void OnObjectiveCompleted(string id)
        {
            if (id == objectiveId || session.Progress == null || session.Progress.IsCompleted(objectiveId)) return;
            if (session.Progress.TryComplete(objectiveId) && !string.IsNullOrWhiteSpace(completionMessage))
                session.ShowMessage(completionMessage);
        }
    }
}
