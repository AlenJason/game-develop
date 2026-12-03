using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class SecurityCamera : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private PlayerStealthState player;
        [SerializeField] private Vector2 localForward = Vector2.up;
        [SerializeField, Range(0f, 180f)] private float fieldOfViewDegrees = 60f;
        [SerializeField, Min(0.1f)] private float detectionRange = 6f;
        [SerializeField, Range(0f, 180f)] private float sweepArcDegrees = 60f;
        [SerializeField, Min(0.1f)] private float sweepPeriodSeconds = 4f;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField, Min(0f)] private float guardReportRadius = 15f;
        [SerializeField, Min(0f)] private float reportCooldownSeconds = 2f;
        [SerializeField] private Behaviour statusLight;
        [SerializeField] private Transform rotatingHead;
        [SerializeField] private Vector2 lensOffset;
        [SerializeField] private float headRotationOffset;
        [SerializeField] private Vector2 worldSightOffset;

        private Quaternion _baselineRotation;
        private float _sweepEpoch;
        private float _nextReportTime;
        private bool _initialized;
        private float _poweredSweepTime;

        public bool IsPowered { get; private set; }
        public float DetectionRange => detectionRange;
        public float FieldOfViewDegrees => fieldOfViewDegrees;
        public Vector2 LocalForward => localForward.sqrMagnitude > 0f ? localForward.normalized : Vector2.up;
        public Vector2 ForwardDirection => transform.TransformDirection(LocalForward);
        public Vector2 SightOrigin => (Vector2)transform.position + worldSightOffset;

        private void Awake()
        {
            _baselineRotation = transform.localRotation;
            _sweepEpoch = Time.time;
            _initialized = true;
            if (player == null) player = FindObjectOfType<PlayerStealthState>();
            UpdateSweep(0f);
            if (statusLight != null) statusLight.enabled = IsPowered;
        }

        private void Update()
        {
            if (!IsPowered) return;
            _poweredSweepTime += Time.deltaTime;
            var elapsed = rotatingHead != null ? _poweredSweepTime : Time.time - _sweepEpoch;
            UpdateSweep(Mathf.Sin(elapsed * Mathf.PI * 2f / sweepPeriodSeconds));

            if (Time.time < _nextReportTime || !CanObserve(player)) return;
            // Direct guard-system report: do not emit an audio/noise event for a camera sighting.
            if (GuardBrain.InvestigateNearestNoise(player.transform.position, guardReportRadius))
                _nextReportTime = Time.time + reportCooldownSeconds;
        }

        public void ConfigureSweepVisual(Transform head, Vector2 lens, float rotationOffset, Vector2 sightOffset = default)
        {
            rotatingHead = head;
            lensOffset = lens;
            headRotationOffset = rotationOffset;
            worldSightOffset = sightOffset;
            UpdateSweep(0f);
        }

        private void UpdateSweep(float phase)
        {
            var sweepAngle = phase * sweepArcDegrees * 0.5f;
            if (rotatingHead == null)
            {
                transform.localRotation = _baselineRotation * Quaternion.Euler(0f, 0f, sweepAngle);
                return;
            }

            rotatingHead.localRotation = Quaternion.Euler(0f, 0f, headRotationOffset + sweepAngle);
            transform.localRotation = Quaternion.Euler(0f, 0f, 180f + sweepAngle);
            transform.position = rotatingHead.TransformPoint(lensOffset);
        }

        public void SetPowered(bool powered)
        {
            IsPowered = powered;
            if (statusLight != null) statusLight.enabled = powered;
            if (!powered && _initialized && rotatingHead == null) transform.localRotation = _baselineRotation;
        }

        public bool CanObserve(PlayerStealthState candidate)
        {
            if (!IsPowered || candidate == null || candidate.IsHidden || candidate.IsCaptured) return false;
            var forward = ForwardDirection;
            var target = (Vector2)candidate.transform.position;
            // Like guards: in shadow or inside a crowd the player is only noticed from very close.
            var shadow = candidate.GetComponent<PlayerStealthZone>();
            if (shadow != null && shadow.IsInDarkZone && Vector2.Distance(SightOrigin, target) > GuardDetectionMath.DarkZoneSightRange)
                return false;
            return IsWithinView(SightOrigin, forward, target, detectionRange, fieldOfViewDegrees) &&
                   HasClearLineOfSight(SightOrigin, target, obstacleMask, transform, candidate.transform);
        }

        public static bool IsWithinView(Vector2 origin, Vector2 forward, Vector2 target, float range, float fieldOfViewDegrees)
        {
            var offset = target - origin;
            if (forward.sqrMagnitude < 0.0001f || offset.sqrMagnitude < 0.0001f || offset.magnitude > range) return false;
            return Vector2.Angle(forward, offset) <= Mathf.Clamp(fieldOfViewDegrees, 0f, 180f) * 0.5f;
        }

        public static bool HasClearLineOfSight(Vector2 origin, Vector2 target, LayerMask obstacleMask,
            Transform observer, Transform candidate)
        {
            var offset = target - origin;
            var distance = offset.magnitude;
            if (distance <= 0.001f || obstacleMask.value == 0) return true;
            foreach (var hit in Physics2D.RaycastAll(origin, offset / distance, distance, obstacleMask))
            {
                if (hit.collider == null || hit.collider.isTrigger ||
                    IsSelfOrChild(hit.collider.transform, observer) || IsSelfOrChild(hit.collider.transform, candidate)) continue;
                return false;
            }
            return true;
        }

        private static bool IsSelfOrChild(Transform value, Transform root) =>
            root != null && (value == root || value.IsChildOf(root));
    }
}
