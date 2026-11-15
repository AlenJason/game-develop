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

        private readonly Vector2[] _route;
        private readonly Vector2 _home;
        private readonly float _speed;
        private int _index;

        public Vector2 Position { get; private set; }
        public bool IsLured => LureRemaining > 0f;
        public float LureRemaining { get; private set; }
        public Vector2 LureTarget { get; private set; }

        public CrowdMotion(Vector2 home, Vector2[] route, float speed)
        {
            _home = home;
            _route = route ?? Array.Empty<Vector2>();
            _speed = Mathf.Max(0f, speed);
            Position = home;
        }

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
                Position = Vector2.MoveTowards(Position, LureTarget, _speed * 2f * deltaTime); // hurry to the bang
                return Position;
            }
            var target = _route.Length > 0 ? _route[_index] : _home;
            Position = Vector2.MoveTowards(Position, target, _speed * deltaTime);
            if (_route.Length > 0 && (Position - target).sqrMagnitude < 0.0025f) _index = (_index + 1) % _route.Length;
            return Position;
        }

        public void Reset()
        {
            Position = _home;
            _index = 0;
            LureRemaining = 0f;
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

        private CrowdMotion _motion;
        private Rigidbody2D _body;

        public CrowdMotion Motion => _motion;
        public float Radius => radius;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _motion = new CrowdMotion(transform.position, route, walkSpeed);
        }

        private void OnEnable() => NoiseSystem.ItemLanded += OnItemLanded;
        private void OnDisable() => NoiseSystem.ItemLanded -= OnItemLanded;

        private void OnItemLanded(Vector2 position, float noiseRadius) => _motion?.Hear(position, noiseRadius);

        private void FixedUpdate()
        {
            if (_motion == null) return;
            _body.MovePosition(_motion.Tick(Time.fixedDeltaTime));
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
