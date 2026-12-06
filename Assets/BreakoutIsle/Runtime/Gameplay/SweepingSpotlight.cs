using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Watchtower searchlight: a lit circle sweeping along authored points. Anyone standing in the light (and not
    /// hidden) is spotted instantly and nearby guards give chase. Cutting its power switches it off.
    /// </summary>
    public sealed class SweepingSpotlight : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private Transform[] sweepPoints = System.Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float speed = 2.2f;
        [SerializeField, Min(0.1f)] private float radius = 1.6f;
        [SerializeField, Min(0f)] private float alertRadius = 14f;
        [SerializeField] private Transform beam;
        [SerializeField] private Behaviour beamLight;
        [SerializeField] private SpriteRenderer beamSprite;
        [SerializeField] private LineRenderer beamLine;
        [SerializeField] private PlayerStealthState player;

        [SerializeField, Min(0)] private int initialSweepPoint;
        private int _target = 1;
        private float _cooldown;
        private bool _powered = true;

        public bool IsPowered => _powered;
        public float Radius => radius;
        public Vector2 BeamPosition => beam != null ? (Vector2)beam.position : (Vector2)transform.position;
        public bool Covers(Vector2 position) => _powered && (position - BeamPosition).sqrMagnitude <= radius * radius;
        public event System.Action<Vector2> PlayerSpotted;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerStealthState>();
            if (sweepPoints.Length > 0)
            {
                initialSweepPoint = Mathf.Clamp(initialSweepPoint, 0, sweepPoints.Length - 1);
                _target = (initialSweepPoint + 1) % sweepPoints.Length;
                if (beam != null && sweepPoints[initialSweepPoint] != null)
                    beam.position = sweepPoints[initialSweepPoint].position;
            }
        }

        public void ConfigureSweep(Vector2[] points, float sweepSpeed, float detectionRadius, int startingPoint)
        {
            if (points == null || points.Length < 2 || sweepPoints == null || sweepPoints.Length != points.Length)
                throw new System.ArgumentException("Sweep points must match the spotlight's authored point count.", nameof(points));
            for (var i = 0; i < points.Length; i++)
                if (sweepPoints[i] != null) sweepPoints[i].position = points[i];
            speed = Mathf.Max(0.1f, sweepSpeed);
            radius = Mathf.Max(0.1f, detectionRadius);
            initialSweepPoint = Mathf.Clamp(startingPoint, 0, points.Length - 1);
            _target = (initialSweepPoint + 1) % points.Length;
            if (beam != null) beam.position = sweepPoints[initialSweepPoint].position;
        }

        public void SetPowered(bool powered)
        {
            _powered = powered;
            if (beamLight != null) beamLight.enabled = powered;
            if (beamSprite != null) beamSprite.enabled = powered;
            if (beamLine != null) beamLine.enabled = powered;
        }

        private void Update()
        {
            if (!_powered || beam == null || sweepPoints.Length < 2) return;
            var goal = sweepPoints[_target];
            if (goal != null)
            {
                beam.position = Vector2.MoveTowards(beam.position, goal.position, speed * Time.deltaTime);
                if (((Vector2)beam.position - (Vector2)goal.position).sqrMagnitude < 0.0025f)
                    _target = (_target + 1) % sweepPoints.Length;
            }
            if (beamLine != null)
            {
                beamLine.SetPosition(0, transform.position);
                beamLine.SetPosition(1, beam.position);
            }

            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            if (_cooldown > 0f || player == null || player.IsHidden || player.IsCaptured) return;
            if (((Vector2)player.transform.position - (Vector2)beam.position).sqrMagnitude > radius * radius) return;
            _cooldown = 2f;
            Vector2 seen = player.transform.position;
            GuardBrain.ChaseFrom(seen, alertRadius);
            PlayerSpotted?.Invoke(seen);
            if (Audio.AudioService.Instance != null) Audio.AudioService.Instance.PlayAt("alert.guard", seen);
        }
    }
}
