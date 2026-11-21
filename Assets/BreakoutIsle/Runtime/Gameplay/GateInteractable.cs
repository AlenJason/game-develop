using System;
using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// A blocking door that opens either when the player uses it (completing its objective, which may consume a key)
    /// or automatically when its objective is completed elsewhere (openOnlyOnObjective).
    /// While open the collider is disabled: Physics2D queries hit triggers in this project, so a trigger would still
    /// block guard sight lines and pathfinding through the doorway.
    /// </summary>
    public sealed class GateInteractable : MonoBehaviour, IPlayerInteractable, IPersistedWorldState
    {
        [SerializeField] private string persistentId;
        [SerializeField] private string objectiveId;
        [SerializeField] private string prompt = "Open gate";
        [SerializeField] private string lockedMessage = "Lối này vẫn còn khóa.";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D gateCollider;
        [SerializeField] private SpriteRenderer linkedSpriteRenderer;
        [SerializeField] private Collider2D linkedGateCollider;
        [SerializeField] private Sprite[] openFrames = Array.Empty<Sprite>();
        [SerializeField, Min(1)] private int framesPerSecond = 8;
        [SerializeField] private LevelSession session;
        [SerializeField] private bool openOnlyOnObjective;

        private Coroutine _animation;
        private bool _subscribed;

        public string StableId => persistentId;
        public string PersistentId => persistentId;
        public string Prompt => prompt;
        public string ObjectiveId => objectiveId;
        public bool IsOpen { get; private set; }
        public bool IsPassable => IsOpen && (gateCollider == null || !gateCollider.enabled) &&
                                  (linkedGateCollider == null || !linkedGateCollider.enabled);
        public Bounds ClosedBounds { get; private set; }
        public event Action<bool> OpenChanged;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (gateCollider == null) gateCollider = GetComponent<Collider2D>();
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (gateCollider != null) ClosedBounds = gateCollider.bounds;
        }

        private void OnEnable() => Subscribe();
        private void OnDisable()
        {
            Unsubscribe();
            if (_animation != null) ApplyVisual(IsOpen, false);
        }

        private void Start()
        {
            Subscribe();
            if (!IsOpen && session != null && session.Progress != null && session.Progress.IsCompleted(objectiveId))
                SetOpen(true, false);
            else if (!IsOpen)
                ApplyVisual(false, false);
        }

        public bool CanInteract(PlayerInteractor player) =>
            !openOnlyOnObjective && !IsOpen && player != null && player.Session != null;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            // Completing the objective raises ObjectiveCompleted, which opens the gate via OnObjectiveCompleted.
            if (!player.Session.CompleteObjective(objectiveId))
            {
                player.Session.ShowMessage(lockedMessage);
                return false;
            }
            if (!IsOpen) SetOpen(true, true);
            return true;
        }

        public WorldEntityRecord CaptureWorldState() =>
            new WorldEntityRecord { stableId = persistentId, state = IsOpen ? "open" : "closed" };

        public WorldEntityRecord CaptureBaselineWorldState() =>
            new WorldEntityRecord { stableId = persistentId, state = "closed" };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId || (record.state != "open" && record.state != "closed"))
                throw new ArgumentException("Gate world state does not match this stable ID.", nameof(record));
            SetOpen(record.state == "open", false);
        }

        private void Subscribe()
        {
            if (_subscribed || session == null) return;
            session.ObjectiveCompleted += OnObjectiveCompleted;
            session.ObjectiveReset += OnObjectiveReset;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || session == null) return;
            session.ObjectiveCompleted -= OnObjectiveCompleted;
            session.ObjectiveReset -= OnObjectiveReset;
            _subscribed = false;
        }

        private void OnObjectiveCompleted(string id)
        {
            if (id == objectiveId && !IsOpen) SetOpen(true, true);
        }

        private void OnObjectiveReset(string id)
        {
            if (id == objectiveId && IsOpen) SetOpen(false, false);
        }

        public void SetOpen(bool open, bool animate)
        {
            var changed = IsOpen != open;
            IsOpen = open;
            ApplyVisual(open, animate);
            if (changed) OpenChanged?.Invoke(open);
        }

        private void ApplyVisual(bool open, bool animate)
        {
            if (_animation != null)
            {
                StopCoroutine(_animation);
                _animation = null;
            }
            var hasFrames = spriteRenderer != null && openFrames != null && openFrames.Length > 0;
            if (open && animate && hasFrames && openFrames.Length > 1 && isActiveAndEnabled && Application.isPlaying)
            {
                _animation = StartCoroutine(PlayOpen());
                return;
            }
            if (hasFrames) ShowFrame(open ? openFrames.Length - 1 : 0);
            SetBlockersEnabled(!open);
        }

        private IEnumerator PlayOpen()
        {
            var wait = new WaitForSeconds(1f / Mathf.Max(1, framesPerSecond));
            for (var i = 0; i < openFrames.Length; i++)
            {
                if (openFrames[i] != null) ShowFrame(i);
                if (i == openFrames.Length - 1) SetBlockersEnabled(false);
                yield return wait;
            }
            _animation = null;
        }

        private void ShowFrame(int index)
        {
            spriteRenderer.sprite = openFrames[index];
            if (linkedSpriteRenderer != null) linkedSpriteRenderer.sprite = openFrames[index];
        }

        private void SetBlockersEnabled(bool blocked)
        {
            if (gateCollider != null) gateCollider.enabled = blocked;
            if (linkedGateCollider != null) linkedGateCollider.enabled = blocked;
        }
    }
}
