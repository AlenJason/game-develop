using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Advances to the next campaign level shortly after a finishing objective (climbing the wall, boarding the
    /// skiff, hiding in the truck) so the exit does not need a separate trigger volume.
    /// </summary>
    public sealed class CampaignAutoAdvance : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private CampaignTransitionService transition;
        [SerializeField] private string objectiveId;
        [SerializeField, Min(0f)] private float delaySeconds = 1.2f;
        [SerializeField] private string message;

        private bool _subscribed;
        private Coroutine _pending;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (transition == null) transition = FindAnyObjectByType<CampaignTransitionService>();
        }

        private void OnEnable()
        {
            if (_subscribed || session == null) return;
            session.ObjectiveCompleted += OnObjectiveCompleted;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (_subscribed && session != null) session.ObjectiveCompleted -= OnObjectiveCompleted;
            _subscribed = false;
        }

        private void OnObjectiveCompleted(string id)
        {
            if (id != objectiveId || _pending != null) return;
            if (!string.IsNullOrWhiteSpace(message)) session.ShowMessage(message);
            _pending = StartCoroutine(AdvanceAfterDelay());
        }

        private IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSeconds(delaySeconds);
            _pending = null;
            if (transition != null) transition.TryAdvance();
        }
    }
}
