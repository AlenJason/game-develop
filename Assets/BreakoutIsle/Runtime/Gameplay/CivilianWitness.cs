using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Pure witness rules: what looks suspicious and how long it must be seen before a shout.</summary>
    public static class WitnessMath
    {
        public const float AlarmSeconds = 2f;
        public const float ThrowMemorySeconds = 1.5f;
        public const string DisguiseOutfit = "civilian";

        /// <summary>Running past bystanders is not suspicious on its own; prison clothes or a throw are.</summary>
        public static bool IsSuspicious(string outfitId, bool threwRecently) =>
            outfitId != DisguiseOutfit || threwRecently;

        /// <summary>An escaped convict is recognised on sight; anything else needs a second look.</summary>
        public static bool IsRecognised(string outfitId) => outfitId != DisguiseOutfit;

        /// <summary>Continuous-sight timer: grows while suspicion is seen, drops to zero the moment it is not.</summary>
        public static float Tick(float timer, bool seesSuspicion, float deltaTime) => seesSuspicion ? timer + deltaTime : 0f;

        /// <summary>Prison clothes: the first frame in sight. Sprinting / throwing in disguise: 2 s straight.</summary>
        public static bool ShouldAlarm(float timer, bool recognised = false) =>
            recognised ? timer > 0f : timer >= AlarmSeconds;
    }

    /// <summary>A bystander who shouts for the police: on sight of Rook in prison clothes (guards run to him), or after
    /// watching him sprint / throw in disguise for 2 s straight (guards come to look).</summary>
    public sealed class CivilianWitness : MonoBehaviour
    {
        [SerializeField] private PlayerStealthState player;
        [SerializeField] private LayerMask lineOfSightObstacles;
        [SerializeField] private float visionRange = 5f;
        [SerializeField] private float visionAngle = 120f;
        [SerializeField] private float alarmRadius = 15f;
        [SerializeField] private float cooldownSeconds = 6f;
        [SerializeField] private Vector2[] lookDirections = { Vector2.down };
        [SerializeField] private float lookSeconds = 3f;
        [SerializeField] private GameObject alertIcon;
        [SerializeField] private Animator animator;
        [SerializeField] private string shoutMessage = "Có người hô hoán gọi cảnh sát!";

        private LevelSession _session;
        private SupportItemController _support;
        private const float ShoutIconSeconds = 2f;   // the "!" stays up after the shout so the player sees who called

        private float _timer;
        private float _cooldown;
        private float _shoutIconTimer;
        private float _lastThrowTime = float.NegativeInfinity;
        private float _lookTimer;
        private int _lookIndex;

        /// <summary>Where the witness is looking. Owners that walk steer it; idle civilians cycle lookDirections.</summary>
        public Vector2 Facing { get; set; } = Vector2.down;
        public bool Steered { get; set; }
        public float SuspicionTimer => _timer;
        public int AlarmCount { get; private set; }

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerStealthState>();
            if (player != null)
            {
                _support = player.GetComponent<SupportItemController>();
                _session = player.GetComponent<PlayerInteractor>()?.Session;
            }
            if (_session == null) _session = FindAnyObjectByType<LevelSession>();
            if (lookDirections != null && lookDirections.Length > 0) Facing = lookDirections[0].normalized;
            if (alertIcon != null) alertIcon.SetActive(false);
        }

        private void OnEnable() { if (_support != null) _support.ProjectileLaunched += OnThrow; }
        private void OnDisable() { if (_support != null) _support.ProjectileLaunched -= OnThrow; }
        private void OnThrow(Vector2 _) => _lastThrowTime = Time.time;

        private void Update()
        {
            var dt = Time.deltaTime;
            if (!Steered) CycleLook(dt);
            if (animator != null)
            {
                animator.SetFloat("FacingX", Facing.x);
                animator.SetFloat("FacingY", Facing.y);
            }

            _cooldown = Mathf.Max(0f, _cooldown - dt);
            _shoutIconTimer = Mathf.Max(0f, _shoutIconTimer - dt);
            var outfit = _session != null ? _session.OutfitId : null;
            var suspicious = WitnessMath.IsSuspicious(outfit, Time.time - _lastThrowTime < WitnessMath.ThrowMemorySeconds);
            _timer = WitnessMath.Tick(_timer, _cooldown <= 0f && suspicious && CanSeePlayer(), dt);
            if (alertIcon != null) alertIcon.SetActive(_timer > 0f || _shoutIconTimer > 0f);
            var recognised = WitnessMath.IsRecognised(outfit);
            if (!WitnessMath.ShouldAlarm(_timer, recognised)) return;

            if (recognised) GuardBrain.ChaseFrom(player.transform.position, alarmRadius);
            else GuardBrain.TriggerAlarm(player.transform.position, alarmRadius);
            _shoutIconTimer = ShoutIconSeconds;
            _session?.ShowMessage(shoutMessage);
            AlarmCount++;
            _timer = 0f;
            _cooldown = cooldownSeconds;
        }

        private void CycleLook(float dt)
        {
            if (lookDirections == null || lookDirections.Length < 2) return;
            _lookTimer += dt;
            if (_lookTimer < lookSeconds) return;
            _lookTimer = 0f;
            _lookIndex = (_lookIndex + 1) % lookDirections.Length;
            Facing = lookDirections[_lookIndex].normalized;
        }

        private bool CanSeePlayer()
        {
            if (player == null || player.IsCaptured || player.IsHidden) return false;
            var offset = (Vector2)player.transform.position - (Vector2)transform.position;
            var distance = offset.magnitude;
            if (distance > visionRange || distance <= 0.001f) return false;
            if (Vector2.Angle(Facing, offset) > visionAngle * 0.5f) return false;
            return !Physics2D.Raycast(transform.position, offset / distance, distance, lineOfSightObstacles);
        }
    }
}
