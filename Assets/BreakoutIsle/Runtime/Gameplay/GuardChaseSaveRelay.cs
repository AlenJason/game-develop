using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Defers checkpoint saves while any listed guard is chasing, so a save never captures a chase in progress.
    /// </summary>
    public sealed class GuardChaseSaveRelay : MonoBehaviour
    {
        [SerializeField] private CheckpointSaveCoordinator coordinator;
        [SerializeField] private GuardBrain[] guards = System.Array.Empty<GuardBrain>();

        private bool _lastReported;

        private void Awake()
        {
            if (coordinator == null) coordinator = FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (guards == null || guards.Length == 0) guards = FindObjectsByType<GuardBrain>();
        }

        private void OnEnable()
        {
            foreach (var guard in guards)
                if (guard != null) guard.StateChanged += OnGuardStateChanged;
            Report(force: true);
        }

        private void OnDisable()
        {
            foreach (var guard in guards)
                if (guard != null) guard.StateChanged -= OnGuardStateChanged;
            if (coordinator != null && _lastReported) coordinator.SetChaseActive(false);
            _lastReported = false;
        }

        private void OnGuardStateChanged(GuardState _) => Report(force: false);

        public bool AnyGuardChasing()
        {
            foreach (var guard in guards)
                if (guard != null && guard.isActiveAndEnabled && guard.State == GuardState.Chase) return true;
            return false;
        }

        private void Report(bool force)
        {
            if (coordinator == null) return;
            var chasing = AnyGuardChasing();
            if (!force && chasing == _lastReported) return;
            _lastReported = chasing;
            coordinator.SetChaseActive(chasing);
        }
    }
}
