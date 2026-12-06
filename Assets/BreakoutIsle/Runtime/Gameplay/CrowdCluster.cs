using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Pure movement of a crowd cluster: walks a loop of waypoints (or stays home), and a firecracker landing within its
    /// radius pulls it to the blast for <see cref="LureSeconds"/> before it walks back. Kept free of Unity components so
    /// EditMode tests can drive it.
    /// </summary>
    public sealed class CrowdMotion
    {
        public const float LureNoiseRadius = 12f; // firecracker; cans, stones and bottles are quieter and do not move crowds
        public const float LureSeconds = 8f;

        public const float MinPause = 0.6f, MaxPause = 3.5f;

        private readonly Vector2[] _route;
        private readonly Vector2 _home;
        private readonly float _speed;
        private readonly Rect _wander;
        private readonly int _seed;
        private System.Random _rng;
        private int _index;
        private float _pause;
        private Vector2 _wanderTarget;

        public Vector2 Position { get; private set; }
        public bool IsLured => LureRemaining > 0f;
        public float LureRemaining { get; private set; }
        public Vector2 LureTarget { get; private set; }

        /// <summary>True while walking (not paused, not at its spot).</summary>
        public bool IsMoving { get; private set; }

        /// <param name="wander">Non-empty: ignore the route and stroll to random points inside this area, pausing a random
        /// moment at each. Seeded, so a checkpoint retry (and the QA routes) replay the same walk.</param>
        public CrowdMotion(Vector2 home, Vector2[] route, float speed, Rect wander = default, int seed = 0)
        {
            _home = home;
            _route = route ?? Array.Empty<Vector2>();
            _speed = Mathf.Max(0f, speed);
            _wander = wander;
            _seed = seed;
            Reset();
        }

        private bool Wanders => _wander.width > 0f && _wander.height > 0f;

        private float Next(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

        private Vector2 NextWanderTarget() => new Vector2(Next(_wander.xMin, _wander.xMax), Next(_wander.yMin, _wander.yMax));

        public static bool HearsFirecracker(Vector2 crowd, Vector2 blast, float noiseRadius) =>
            noiseRadius >= LureNoiseRadius && Vector2.Distance(crowd, blast) <= noiseRadius;

        /// <summary>Returns true when the noise lured the crowd.</summary>
        public bool Hear(Vector2 blast, float noiseRadius)
        {
            if (!HearsFirecracker(Position, blast, noiseRadius)) return false;
            LureTarget = blast;
            LureRemaining = LureSeconds;
            return true;
        }

        public Vector2 Tick(float deltaTime)
        {
            if (IsLured)
            {
                LureRemaining = Mathf.Max(0f, LureRemaining - deltaTime);
                var from = Position;
                Position = Vector2.MoveTowards(Position, LureTarget, _speed * 2f * deltaTime); // hurry to the bang
                IsMoving = Position != from;
                return Position;
            }
            if (Wanders)
            {
                if (_pause > 0f)
                {
                    _pause = Mathf.Max(0f, _pause - deltaTime);
                    IsMoving = false;
                    return Position;
                }
                Position = Vector2.MoveTowards(Position, _wanderTarget, _speed * deltaTime);
                IsMoving = true;
                if ((Position - _wanderTarget).sqrMagnitude < 0.0025f)
                {
                    _pause = Next(MinPause, MaxPause);
                    _wanderTarget = NextWanderTarget();
                }
                return Position;
            }
            var target = _route.Length > 0 ? _route[_index] : _home;
            var before = Position;
            Position = Vector2.MoveTowards(Position, target, _speed * deltaTime);
            IsMoving = Position != before;
            if (_route.Length > 0 && (Position - target).sqrMagnitude < 0.0025f) _index = (_index + 1) % _route.Length;
            return Position;
        }

        public void Reset()
        {
            Position = _home;
            _index = 0;
            LureRemaining = 0f;
            IsMoving = false;
            _rng = new System.Random(_seed);
            _pause = Wanders ? Next(0f, MaxPause) : 0f;   // stagger the first steps
            _wanderTarget = Wanders ? NextWanderTarget() : _home;
        }
    }

    /// <summary>
    /// A cluster of bystanders the player can blend into: a trigger <see cref="DarkZone"/> (guards and cameras see the
    /// player inside only from very close) that never blocks movement. Its civilians stay witnesses, so sprinting or
    /// throwing inside the cluster still raises the alarm. Optionally walks a loop; a firecracker pulls it over.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CrowdCluster : MonoBehaviour
    {
        [SerializeField] private float radius = 2f;
        [SerializeField] private float walkSpeed = 0.6f;
        [SerializeField] private Vector2[] route = Array.Empty<Vector2>();
        [Tooltip("Non-empty: wander to random points in this world rect instead of walking the route.")]
        [SerializeField] private Rect wanderArea;
        [SerializeField] private int seed;

        private CrowdMotion _motion;
        private Rigidbody2D _body;
        private CivilianWitness[] _members = Array.Empty<CivilianWitness>();
        private Animator[] _animators = Array.Empty<Animator>();

        public CrowdMotion Motion => _motion;
        public float Radius => radius;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _motion = new CrowdMotion(transform.position, route, walkSpeed, wanderArea, seed);
            _members = GetComponentsInChildren<CivilianWitness>();
            _animators = new Animator[_members.Length];
            for (var i = 0; i < _members.Length; i++) _animators[i] = _members[i].GetComponent<Animator>();
        }

        private void OnEnable() => NoiseSystem.ItemLanded += OnItemLanded;
        private void OnDisable() => NoiseSystem.ItemLanded -= OnItemLanded;

        private void OnItemLanded(Vector2 position, float noiseRadius) => _motion?.Hear(position, noiseRadius);

        private void FixedUpdate()
        {
            if (_motion == null) return;
            var from = _motion.Position;
            var to = _motion.Tick(Time.fixedDeltaTime);
            _body.MovePosition(to);
            // Members face where they walk and play the walk cycle; standing still, they glance around again.
            var moving = _motion.IsMoving && (to - from).sqrMagnitude > 1e-8f;
            for (var i = 0; i < _members.Length; i++)
            {
                if (_members[i] == null) continue;
                _members[i].Steered = moving;
                if (moving) _members[i].Facing = (to - from).normalized;
                if (_animators[i] != null) _animators[i].SetFloat("GuardMode", moving ? 1f : 0f);
            }
        }

        /// <summary>Checkpoint retry: back to the authored spot.</summary>
        public void ResetToHome()
        {
            if (_motion == null) return;
            _motion.Reset();
            transform.position = _motion.Position;
            if (_body != null) _body.position = _motion.Position;
        }
    }
}
