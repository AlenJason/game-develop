using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Shows or hides authored objects depending on whether an objective is complete. Re-evaluates after
    /// completion, objective reset and snapshot restore (which raises InventoryChanged), so Continue stays consistent.
    /// </summary>
    public sealed class ObjectiveRevealGroup : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private string objectiveId;
        [Tooltip("Optional: the reveal ends (objects revert) once this later objective is complete.")]
        [SerializeField] private string untilObjectiveId;
        [SerializeField] private GameObject[] showWhenComplete = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] hideWhenComplete = System.Array.Empty<GameObject>();

        private bool _subscribed;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
        }

        private void OnEnable()
        {
            if (!_subscribed && session != null)
            {
                session.ObjectiveCompleted += OnObjectiveChanged;
                session.ObjectiveReset += OnObjectiveChanged;
                session.InventoryChanged += Refresh;
                _subscribed = true;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (!_subscribed || session == null) return;
            session.ObjectiveCompleted -= OnObjectiveChanged;
            session.ObjectiveReset -= OnObjectiveChanged;
            session.InventoryChanged -= Refresh;
            _subscribed = false;
        }

        private void Start() => Refresh();

        private void OnObjectiveChanged(string id)
        {
            if (id == objectiveId || id == untilObjectiveId) Refresh();
        }

        public bool IsComplete => session != null && session.Progress != null && session.Progress.IsCompleted(objectiveId) &&
                                  (string.IsNullOrEmpty(untilObjectiveId) || !session.Progress.IsCompleted(untilObjectiveId));

        public void Refresh()
        {
            var complete = IsComplete;
            foreach (var go in showWhenComplete)
                if (go != null && go.activeSelf != complete) go.SetActive(complete);
            foreach (var go in hideWhenComplete)
                if (go != null && go.activeSelf == complete) go.SetActive(!complete);
        }
    }
}
