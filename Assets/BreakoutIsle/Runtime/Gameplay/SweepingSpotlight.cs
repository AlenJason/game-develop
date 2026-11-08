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

        private int _target = 1;
        private float _cooldown;
        private bool _powered = true;

        public bool IsPowered => _powered;
        public float Radius => radius;
        public Vector2 BeamPosition => beam != null ? (Vector2)beam.position : (Vector2)transform.position;
        public event System.Action<Vector2> PlayerSpotted;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerStealthState>();
            if (beam != null && sweepPoints.Length > 0 && sweepPoints[0] != null) beam.position = sweepPoints[0].position;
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
