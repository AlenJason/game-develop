using System.Collections.Generic;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public enum OwnerState { AtCounter, Investigating, Waiting, Returning }

    /// <summary>Pure owner state machine: counter → walk to the noise → look around → walk back.</summary>
    public sealed class PawnshopOwnerLogic
    {
        public const float WaitSeconds = 6f;
        private float _wait;

        public OwnerState State { get; private set; } = OwnerState.AtCounter;
        public Vector2 NoisePoint { get; private set; }

        /// <summary>Returns true when this noise pulls the owner away from the counter.</summary>
        public bool Hear(Vector2 point, bool insideShop)
        {
            if (!insideShop) return false;
            var leftCounter = State == OwnerState.AtCounter;
            NoisePoint = point;
            State = OwnerState.Investigating;
            return leftCounter;
        }

        /// <param name="arrived">True when the owner has reached the end of its current walk.</param>
        public void Tick(bool arrived, float deltaTime)
        {
            switch (State)
            {
                case OwnerState.Investigating when arrived:
                    State = OwnerState.Waiting;
                    _wait = WaitSeconds;
                    break;
                case OwnerState.Waiting:
                    _wait -= deltaTime;
                    if (_wait <= 0f) State = OwnerState.Returning;
                    break;
                case OwnerState.Returning when arrived:
                    State = OwnerState.AtCounter;
                    break;
            }
        }

        public void Reset()
        {
            State = OwnerState.AtCounter;
            _wait = 0f;
        }
    }

    /// <summary>Pawnshop owner: guards the counter, walks over to thrown-item noises in the shop front, and shouts
    /// like any civilian (shared <see cref="CivilianWitness"/> on the same object).</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CivilianWitness))]
    public sealed class PawnshopOwner : MonoBehaviour
    {
        private static readonly List<PawnshopOwner> Active = new List<PawnshopOwner>();

        [SerializeField] private Vector2 post;
        [Tooltip("Walk from the post around the counter to the shop floor, in order.")]
        [SerializeField] private Vector2[] aisle;
        [Tooltip("Shop floor the owner walks on (world rect); a noise there pulls the owner out.")]
        [SerializeField] private Rect hearingArea;
        [Tooltip("Whole shop room: a noise anywhere in it is heard too (e.g. a can stopped by the counter); the owner walks to the nearest point of the floor.")]
        [SerializeField] private Rect shopArea;
        [SerializeField] private string distractedObjectiveId = "pawnshop_owner_distracted";
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private Animator animator;

        private readonly PawnshopOwnerLogic _logic = new PawnshopOwnerLogic();
        private readonly Queue<Vector2> _path = new Queue<Vector2>();
        private Rigidbody2D _body;
        private CivilianWitness _witness;
        private LevelSession _session;
        private bool _onFloor;

        public OwnerState State => _logic.State;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _witness = GetComponent<CivilianWitness>();
            _witness.Steered = true;
            _witness.Facing = Vector2.down;
            _session = FindAnyObjectByType<LevelSession>();
        }

        private void OnEnable()
        {
            Active.Add(this);
            NoiseSystem.ItemLanded += OnItemLanded;
        }

        private void OnDisable()
        {
            Active.Remove(this);
            NoiseSystem.ItemLanded -= OnItemLanded;
        }

        public static void ResetAllTransientState()
        {
            foreach (var owner in Active) owner.ResetToPost();
        }

        private void ResetToPost()
        {
            _logic.Reset();
            _path.Clear();
            _onFloor = false;
            _body.position = post;
            transform.position = post;
            _witness.Facing = Vector2.down;
        }

        private void OnItemLanded(Vector2 point, float radius)
        {
            if (!hearingArea.Contains(point) && !shopArea.Contains(point)) return;
            var floor = new Vector2(Mathf.Clamp(point.x, hearingArea.xMin + 0.3f, hearingArea.xMax - 0.3f),
                Mathf.Clamp(point.y, hearingArea.yMin + 0.3f, hearingArea.yMax - 0.3f));
            _logic.Hear(floor, true);
            _path.Clear();
            // ponytail: a noise heard mid-way back through the aisle walks straight to it (kinematic, may clip the
            // counter); track the aisle index if that ever shows.
            if (!_onFloor) foreach (var p in aisle) _path.Enqueue(p);
            _path.Enqueue(_logic.NoisePoint);
            _onFloor = true;
            // Called on every heard noise: a throw made before the objective was reachable still counts later.
            _session?.CompleteObjective(distractedObjectiveId);
        }

        private void FixedUpdate()
        {
            var before = _logic.State;
            _logic.Tick(_path.Count == 0, Time.fixedDeltaTime);
            if (before == OwnerState.Waiting && _logic.State == OwnerState.Returning)
            {
                for (var i = aisle.Length - 1; i >= 0; i--) _path.Enqueue(aisle[i]);
                _path.Enqueue(post);
            }
            if (before == OwnerState.Returning && _logic.State == OwnerState.AtCounter)
            {
                _onFloor = false;
                _witness.Facing = Vector2.down;
            }

            var walking = _path.Count > 0;
            if (walking)
            {
                var target = _path.Peek();
                var offset = target - _body.position;
                var step = walkSpeed * Time.fixedDeltaTime;
                if (offset.magnitude <= step)
                {
                    _body.MovePosition(target);
                    _path.Dequeue();
                }
                else
                {
                    _body.MovePosition(_body.position + offset.normalized * step);
                    _witness.Facing = offset.normalized;
                }
            }
            if (animator != null) animator.SetFloat("GuardMode", walking ? 1f : 0f);
        }
    }
}
