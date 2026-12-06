using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// A crane hoists a load (the container blocking yard B, with its cable) straight up overhead once an objective is
    /// complete: the colliders drop at once so the way beneath opens, the load eases up over a couple of seconds, then
    /// draws above everything walking under it while a shadow stays on the ground. Restores (Continue / retry) snap the
    /// load to where the objective state says, without replaying the lift. Listens like <see cref="ObjectiveRevealGroup"/>.
    /// </summary>
    public sealed class CraneLift : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private string objectiveId;
        [Tooltip("Moved up by Height; children (the cable) ride along.")]
        [SerializeField] private Transform load;
        [SerializeField] private Collider2D[] blockers = System.Array.Empty<Collider2D>();
        [Tooltip("Sorted over the player while lifted.")]
        [SerializeField] private YSortRenderer[] sorters = System.Array.Empty<YSortRenderer>();
        [Tooltip("Ground shadow, shown while the load is up.")]
        [SerializeField] private GameObject shadow;
        [SerializeField, Min(0f)] private float height = 2.6f;
        [SerializeField, Min(0.01f)] private float seconds = 2f;
        [Tooltip("Extra sorting order while lifted, on top of the height itself.")]
        [SerializeField] private int overheadBoost = 400;

        private Vector3 _ground;
        private int[] _baseOffsets;
        private float _t = -1f;      // < 0: not animating
        private bool _up;
        private bool _subscribed;

        public bool IsUp => _up;
        public bool IsMoving => _t >= 0f;

        /// <summary>Height above the ground <paramref name="elapsed"/> seconds into a lift (smoothstep ease in-out).</summary>
        public static float LiftOffset(float elapsed, float seconds, float height)
        {
            var x = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, seconds));
            return height * x * x * (3f - 2f * x);
        }

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (load == null) load = transform;
            _ground = load.position;
            _baseOffsets = new int[sorters.Length];
            for (var i = 0; i < sorters.Length; i++) _baseOffsets[i] = sorters[i] != null ? sorters[i].OrderOffset : 0;
        }

        private void OnEnable()
        {
            if (!_subscribed && session != null)
            {
                session.ObjectiveCompleted += OnCompleted;
                session.ObjectiveReset += OnReset;
                session.InventoryChanged += Snap;
                _subscribed = true;
            }
            Snap();
        }

        private void OnDisable()
        {
            if (!_subscribed || session == null) return;
            session.ObjectiveCompleted -= OnCompleted;
            session.ObjectiveReset -= OnReset;
            session.InventoryChanged -= Snap;
            _subscribed = false;
        }

        private void Start() => Snap();

        private bool Complete => session != null && session.Progress != null && session.Progress.IsCompleted(objectiveId);

        private void OnCompleted(string id)
        {
            if (id != objectiveId || _up || IsMoving) return;
            SetBlocking(false);
            if (shadow != null) shadow.SetActive(true);
            SetOverhead(true);
            _t = 0f;
        }

        private void OnReset(string id)
        {
            if (id == objectiveId) Snap();
        }

        /// <summary>Jump straight to the objective state (restores); a lift already under way just finishes.</summary>
        private void Snap()
        {
            if (IsMoving) return;
            Place(Complete);
        }

        private void Update()
        {
            if (!IsMoving) return;
            _t += Time.deltaTime;
            load.position = _ground + Vector3.up * LiftOffset(_t, seconds, height);
            if (_t < seconds) return;
            _t = -1f;
            _up = true;
        }

        private void Place(bool up)
        {
            _up = up;
            load.position = _ground + (up ? Vector3.up * height : Vector3.zero);
            SetBlocking(!up);
            SetOverhead(up);
            if (shadow != null) shadow.SetActive(up);
        }

        private void SetBlocking(bool on)
        {
            foreach (var c in blockers) if (c != null) c.enabled = on;
        }

        private void SetOverhead(bool on)
        {
            var boost = on ? Mathf.RoundToInt(height * 100f) + overheadBoost : 0;
            for (var i = 0; i < sorters.Length; i++)
                if (sorters[i] != null) sorters[i].OrderOffset = _baseOffsets[i] + boost;
        }
    }
}
