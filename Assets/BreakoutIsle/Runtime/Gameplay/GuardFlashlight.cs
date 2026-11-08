using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Points a cone light along the guard's facing so night patrols carry a visible torch.</summary>
    public sealed class GuardFlashlight : MonoBehaviour
    {
        [SerializeField] private GuardBrain guard;

        private void Awake()
        {
            if (guard == null) guard = GetComponentInParent<GuardBrain>();
        }

        private void LateUpdate()
        {
            if (guard == null) return;
            var forward = guard.Forward;
            if (forward.sqrMagnitude < 0.0001f) return;
            var angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
