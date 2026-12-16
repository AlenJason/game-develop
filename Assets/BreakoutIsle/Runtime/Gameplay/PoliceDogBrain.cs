using System.Collections.Generic;
using BreakoutIsle.Audio;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PoliceDogBrain : MonoBehaviour
    {
        private static readonly List<PoliceDogBrain> Active = new List<PoliceDogBrain>();

        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private Animator animator;
        [SerializeField, Min(0.1f)] private float moveSpeed = 7f;
        [SerializeField, Min(0.1f)] private float smellRadius = ScentTrailSystem.SmellRadius;
        [SerializeField, Min(0.1f)] private float arrivalDistance = 0.22f;
        [SerializeField, Min(0f)] private float guardAlertRadius = 15f;
        [SerializeField, Min(0f)] private float barkNoiseRadius = 10f;
        [Tooltip("Optional handler patrol walked while no scent or food is detected.")]
        [SerializeField] private Transform[] patrolPoints = System.Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float patrolSpeed = 2.4f;
        [Header("Eyes")]
        [SerializeField] private PlayerStealthState player;
        [Tooltip("Blocks the dog's sight (walls). Water is left out: the dog sees across it.")]
        [SerializeField] private LayerMask sightObstacles;
        [SerializeField, Min(0.1f)] private float visionRange = 4f;
        [SerializeField, Range(1f, 360f)] private float visionAngle = 100f;
        [Tooltip("Seconds without seeing Rook before the dog gives up the chase and goes back to its nose.")]
        [SerializeField, Min(0f)] private float loseSightSeconds = 3f;
        [SerializeField] private GuardVisionIndicator visionIndicator;
        [Header("Bite (holds Rook for the guards, never catches him itself)")]
        [SerializeField, Min(0.1f)] private float biteRange = 0.6f;
        [SerializeField, Min(0f)] private float biteRootSeconds = 1.5f;
        [Tooltip("Seconds the dog stands over Rook after a bite before chasing again.")]
        [SerializeField, Min(0f)] private float biteRecoverSeconds = 3f;
        [SerializeField, Min(0f)] private float biteCooldownSeconds = 5f;

        private Rigidbody2D _body;
        private CapsuleCollider2D _capsule;
        private Vector2 _baselinePosition;
        private readonly List<Vector2> _path = new List<Vector2>();
        private int _pathIndex;
        private float _pathRefreshTimer;
        private Vector2 _plannedGoal;
        private Vector2 _facing = Vector2.down;
        private MeatDistractionSource _foodSource;
        private bool _hasScentTarget;
        private ScentTrailSystem.Breadcrumb _scentTarget;
        private long _lastReachedScentId;
        private long _pendingScentId;
        private float _lastBarkAt = float.NegativeInfinity;
        private float _barkUntil;
        private float _sniffUntil;
        private int _patrolIndex;
        private float _currentSpeed;
        private DogState _state;
        private Vector2 _lastSeenPosition;
        private float _lastSeenAt = float.NegativeInfinity;
        private HidingSpot _watchedHidingSpot;
        private float _biteEndsAt;
        private float _nextBiteAt;

        public float SmellRadius => smellRadius;
        public DogState State => _state;
        public bool IsEating => _foodSource != null && _foodSource.IsEating(this, Time.time);
        public Vector2 Facing => _facing;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _capsule = GetComponent<CapsuleCollider2D>();
            _baselinePosition = _body.position;
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            if (animator == null) animator = GetComponent<Animator>();
            if (player == null) player = FindAnyObjectByType<PlayerStealthState>();
            // Scenes built before the dog had eyes: fall back to the walking mask so walls still block sight.
            if (sightObstacles.value == 0) sightObstacles = obstacleMask;
            if (visionIndicator == null) visionIndicator = GetComponentInChildren<GuardVisionIndicator>();
            if (visionIndicator != null) visionIndicator.SetObstacleMask(sightObstacles);
        }

        /// <summary>Shows the dog's sight cone with the guard indicator: calm while roaming, red while chasing or biting.</summary>
        private void LateUpdate()
        {
            if (visionIndicator == null) return;
            var shownAs = _state == DogState.Chase ? GuardState.Chase : _state == DogState.Bite ? GuardState.Alert : GuardState.Patrol;
            visionIndicator.SetView(_facing, visionRange, visionAngle, shownAs, _state == DogState.Roam ? 0f : 1f);
        }

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
            if (_foodSource != null) _foodSource.ReleaseClaim(this);
            _foodSource = null;
            StopMoving();
        }

        private void Update()
        {
            _pathRefreshTimer -= Time.deltaTime;
            if (_foodSource != null && _foodSource.IsExpired(Time.time))
                _foodSource = null;
            if (_foodSource != null && _foodSource.IsEating(this, Time.time))
            {
                StopMoving();
                SetMode(5f); // generated PoliceDog eat state
                return;
            }

            UpdateEyes();
            if (_state == DogState.Bite)
            {
                StopMoving();
                SetMode(4f); // stands over Rook, barking
                return;
            }

            if (Time.time < _barkUntil)
            {
                StopMoving();
                SetMode(4f); // bark
                return;
            }
            if (Time.time < _sniffUntil)
            {
                StopMoving();
                SetMode(3f); // sniff
                return;
            }

            if (_foodSource == null && MeatDistractionSource.TryClaimNearest(this, _body.position, smellRadius,
                    Time.time, out var foodSource))
            {
                _foodSource = foodSource;
                _hasScentTarget = false;
                LeaveChase();
                StopMoving();
            }
            if (_foodSource != null)
            {
                if (Arrived(_foodSource.Position))
                {
                    StopMoving();
                    if (_foodSource.TryStartEating(this, Time.time))
                    {
                        SetMode(5f);
                        return;
                    }
                    _foodSource.ReleaseClaim(this);
                    _foodSource = null;
                }
                else
                {
                    MoveToward(_foodSource.Position);
                    SetMode(2f);
                    return;
                }
            }

            if (_state == DogState.Chase)
            {
                ChaseRook();
                return;
            }

            if (_hasScentTarget && Time.time - _scentTarget.createdAt > ScentTrailSystem.LifetimeSeconds)
                _hasScentTarget = false;
            if (_hasScentTarget)
            {
                if (Arrived(_scentTarget.position))
                {
                    _lastReachedScentId = _pendingScentId;
                    _hasScentTarget = false;
                }
                else
                {
                    MoveToward(_scentTarget.position);
                    SetMode(2f);
                    return;
                }
            }

            if (ScentTrailSystem.TryGetNext(_lastReachedScentId, _body.position, smellRadius, Time.time,
                    out var nextBreadcrumb))
            {
                // Sniff only when picking a trail up; the next crumb of a trail already followed is run to at once
                // (crumbs are 0.4 m apart, so a sniff at each one froze the dog every few centimetres).
                var pickingUp = nextBreadcrumb.id != _lastReachedScentId + 1;
                _scentTarget = nextBreadcrumb;
                _pendingScentId = nextBreadcrumb.id;
                _hasScentTarget = true;
                // Point guards at where Rook most recently passed, not at the dog trailing behind him.
                BarkAndAlertGuards(ScentTrailSystem.TryGetNewest(_body.position, smellRadius, Time.time, out var newest)
                    ? newest.position : nextBreadcrumb.position);
                if (!pickingUp) return;
                _sniffUntil = Time.time + 0.7f;
                SetMode(3f);
                return;
            }

            if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[_patrolIndex % patrolPoints.Length] != null)
            {
                var point = (Vector2)patrolPoints[_patrolIndex % patrolPoints.Length].position;
                if (Vector2.Distance(_body.position, point) < 0.36f) _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
                MoveToward(point, patrolSpeed);
                SetMode(1f);
                return;
            }
            StopMoving();
            SetMode(0f);
        }

        private void FixedUpdate()
        {
            if (_body == null || _pathIndex >= _path.Count) return;
            var waypoint = _path[_pathIndex];
            var delta = waypoint - _body.position;
            if (delta.sqrMagnitude <= 0.04f)
            {
                _pathIndex++;
                if (_pathIndex >= _path.Count) return;
                waypoint = _path[_pathIndex];
                delta = waypoint - _body.position;
            }
            if (delta.sqrMagnitude <= 0.0001f) return;
            _facing = delta.normalized;
            _body.MovePosition(_body.position + _facing * ((_currentSpeed > 0f ? _currentSpeed : moveSpeed) * Time.fixedDeltaTime));
            if (animator != null)
            {
                animator.SetFloat("FacingX", _facing.x);
                animator.SetFloat("FacingY", _facing.y);
            }
        }

        private void MoveToward(Vector2 destination, float speed = -1f)
        {
            _currentSpeed = speed > 0f ? speed : moveSpeed;
            if (_pathRefreshTimer > 0f && (destination - _plannedGoal).sqrMagnitude < 0.16f) return;
            _plannedGoal = destination;
            _pathRefreshTimer = 0.2f;
            _pathIndex = 0;
            // Capsule search ends on the exact destination (the plain grid search stops at a cell centre up to 0.55 m off).
            GuardPathfinding.FindPath(_body.position, destination, obstacleMask, _capsule, _path);
        }

        /// <summary>At the target, or as close as the path gets when it lies against a wall (path walked, within 0.6 m).</summary>
        private bool Arrived(Vector2 target)
        {
            var distance = Vector2.Distance(_body.position, target);
            return distance <= arrivalDistance || (distance <= 0.6f && _pathIndex >= _path.Count);
        }

        private void StopMoving()
        {
            _path.Clear();
            _pathIndex = 0;
            _pathRefreshTimer = 0f;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }

        /// <summary>Eyes run every frame the dog is not busy with food; they decide whether it chases Rook.</summary>
        private void UpdateEyes()
        {
            if (_foodSource != null) return; // a claimed snack beats everything, as before
            var sees = CanSeeRook();
            if (sees)
            {
                _lastSeenPosition = player.transform.position;
                _lastSeenAt = Time.time;
            }
            var lostFor = sees ? 0f : Time.time - _lastSeenAt;
            // Rook ducked into a hiding spot in front of the chasing dog: it runs there and points the guards at it.
            if (_state == DogState.Chase && _watchedHidingSpot == null && player != null && player.IsHidden &&
                player.CurrentHidingSpot != null && lostFor < 0.25f)
            {
                _watchedHidingSpot = player.CurrentHidingSpot;
                GuardBrain.TriggerAlarm(_watchedHidingSpot.InspectionPosition, guardAlertRadius);
            }
            var canBite = _state == DogState.Chase && player != null && PoliceDogSenses.ShouldBite(
                Vector2.Distance(_body.position, player.transform.position), biteRange, player.IsHidden, player.IsCaptured,
                Time.time, _nextBiteAt);
            var next = PoliceDogSenses.NextState(_state, sees, lostFor, loseSightSeconds, canBite, Time.time >= _biteEndsAt);
            if (next == _state) return;
            if (next == DogState.Roam)
            {
                LeaveChase();
                return;
            }
            if (next == DogState.Bite)
            {
                Bite();
                return;
            }
            var wasRoaming = _state == DogState.Roam;
            _state = DogState.Chase;
            if (!wasRoaming) return; // back on Rook's heels after a bite
            _sniffUntil = 0f;
            _hasScentTarget = false;
            _watchedHidingSpot = null;
            if (Time.time - _lastBarkAt >= 3f) Bark();
            GuardBrain.TriggerAlarm(_lastSeenPosition, guardAlertRadius);
        }

        /// <summary>C2: the bite pins Rook briefly and brings every guard in range running. Only guards ever catch him.</summary>
        private void Bite()
        {
            _state = DogState.Bite;
            _biteEndsAt = Time.time + biteRecoverSeconds;
            _nextBiteAt = Time.time + biteCooldownSeconds;
            _watchedHidingSpot = null;
            StopMoving();
            var rook = (Vector2)player.transform.position;
            _lastSeenPosition = rook;
            if (player.TryGetComponent<PlayerMovementModifiers>(out var modifiers)) modifiers.ApplyRoot(biteRootSeconds);
            GuardBrain.ChaseFrom(rook, guardAlertRadius);
            _lastBarkAt = Time.time;
            if (AudioService.Instance != null) AudioService.Instance.PlayAt("animal.dog.bark", rook);
            SetMode(4f);
        }

        private bool CanSeeRook()
        {
            if (GuardBrain.SensesDisabled || player == null || player.IsCaptured) return false;
            var rook = (Vector2)player.transform.position;
            var offset = rook - _body.position;
            var distance = offset.magnitude;
            if (distance > visionRange) return false;
            var inDark = player.TryGetComponent<PlayerStealthZone>(out var zone) && zone.IsInDarkZone;
            var blocked = distance > 0.001f && Physics2D.Raycast(_body.position, offset / distance, distance, sightObstacles);
            return PoliceDogSenses.CanSee(_body.position, _facing, rook, visionRange, visionAngle, player.IsHidden, inDark, blocked);
        }

        private void ChaseRook()
        {
            if (_watchedHidingSpot != null)
            {
                var spot = _watchedHidingSpot.InspectionPosition;
                if (Vector2.Distance(_body.position, spot) <= 0.7f)
                {
                    if (Time.time - _lastBarkAt >= 3f) Bark();
                    LeaveChase();
                    return;
                }
                MoveToward(spot);
                SetMode(2f);
                return;
            }

            if (Arrived(_lastSeenPosition))
            {
                StopMoving(); // at the last spot Rook was seen; wait for the lost-sight timer
                SetMode(0f);
                return;
            }
            MoveToward(_lastSeenPosition);
            SetMode(2f);
        }

        /// <summary>Back to the nose: resume from the newest breadcrumb nearby rather than the start of the trail.</summary>
        private void LeaveChase()
        {
            if (_state == DogState.Roam) return;
            _state = DogState.Roam;
            _watchedHidingSpot = null;
            _hasScentTarget = false;
            StopMoving();
            if (ScentTrailSystem.TryGetNewest(_body.position, smellRadius, Time.time, out var newest))
                _lastReachedScentId = newest.id - 1;
        }

        /// <summary>Throttled bark while tracking: guards hear the dog and are sent to <paramref name="alertAt"/>.</summary>
        private void BarkAndAlertGuards(Vector2 alertAt)
        {
            if (Time.time - _lastBarkAt < 3f) return;
            Bark();
            GuardBrain.TriggerAlarm(alertAt, guardAlertRadius);
        }

        private void Bark()
        {
            _lastBarkAt = Time.time;
            _barkUntil = Time.time + 0.4f;
            NoiseSystem.Emit(_body.position, barkNoiseRadius);
            if (AudioService.Instance != null) AudioService.Instance.PlayAt("animal.dog.bark", _body.position);
            SetMode(4f);
        }

        private void SetMode(float value)
        {
            if (animator == null) return;
            animator.SetFloat("DogMode", value); // 0 idle, 1 walk, 2 run, 3 sniff, 4 bark, 5 eat
            animator.SetFloat("FacingX", _facing.x);
            animator.SetFloat("FacingY", _facing.y);
        }

        public void ResetTransientState()
        {
            if (_foodSource != null) _foodSource.ReleaseClaim(this);
            _foodSource = null;
            StopMoving();
            if (_body != null)
            {
                _body.position = _baselinePosition;
                _body.linearVelocity = Vector2.zero;
                _body.angularVelocity = 0f;
                transform.position = _baselinePosition;
            }
            _hasScentTarget = false;
            _scentTarget = default;
            _lastReachedScentId = 0;
            _pendingScentId = 0;
            _lastBarkAt = float.NegativeInfinity;
            _barkUntil = 0f;
            _sniffUntil = 0f;
            _patrolIndex = 0;
            _currentSpeed = 0f;
            _state = DogState.Roam;
            _lastSeenPosition = default;
            _lastSeenAt = float.NegativeInfinity;
            _watchedHidingSpot = null;
            _biteEndsAt = 0f;
            _nextBiteAt = 0f;
            if (animator != null)
            {
                _facing = Vector2.down;
                SetMode(0f);
            }
        }

        public static void ResetAllTransientState()
        {
            foreach (var dog in Active)
                if (dog != null) dog.ResetTransientState();
        }
    }
}
