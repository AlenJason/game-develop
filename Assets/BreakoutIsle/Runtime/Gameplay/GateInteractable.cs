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
    public sealed class GateInteractable : MonoBehaviour, IPlayerInteractable, IInteractionContact, IPersistedWorldState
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
        [SerializeField, Min(0f)] private float interactionDuration;
        [SerializeField] private SweepingSpotlight[] interruptingLights = Array.Empty<SweepingSpotlight>();
        [SerializeField] private Transform interactionContact;

        [SerializeField] private GameObject cutGuide;
        [SerializeField] private ParticleSystem cutSparks;

        private Coroutine _animation;
        private Coroutine _interaction;
        private bool _interacting;
        private float _interactionProgress;
        private PlayerStealthState _cuttingStealth;
        private PlayerActionAnimator _cuttingAnimator;
        private Vector2 _interactionStartPosition;
        private bool _subscribed;

        public string StableId => persistentId;
        public string PersistentId => persistentId;
        public string Prompt => _interacting ? CutProgressPrompt() : prompt;
        public string ObjectiveId => objectiveId;
        public bool RequiresContactRange => interactionDuration > 0f;
        public bool IsOpen { get; private set; }
        public bool IsPassable => IsOpen && (gateCollider == null || !gateCollider.enabled) &&
                                  (linkedGateCollider == null || !linkedGateCollider.enabled);
        public Bounds ClosedBounds { get; private set; }
        public event Action<bool> OpenChanged;

        private string CutProgressPrompt()
        {
            var filled = Mathf.Clamp(Mathf.RoundToInt(_interactionProgress * 10f), 0, 10);
            return $"Cắt hàng rào [{new string('#', filled)}{new string('-', 10 - filled)}] {_interactionProgress:P0}";
        }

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
            CancelInteraction(false);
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
        public Vector2 InteractionContact => interactionContact != null ? (Vector2)interactionContact.position : (Vector2)transform.position;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            if (_interacting) return false;
            if (interactionDuration > 0f)
            {
                if (!player.Session.Inventory.HasQuestItem("wire_cutters"))
                {
                    player.Session.ShowMessage("Cần có kìm cắt để phá hàng rào.");
                    return false;
                }
                var position = (Vector2)player.transform.position;
                foreach (var light in interruptingLights)
                {
                    if (light == null || !light.Covers(position)) continue;
                    player.Session.ShowMessage("Đèn pha đang rọi vào hàng rào. Chờ nó quét qua rồi thử lại.");
                    return false;
                }
                _interacting = true;
                _interactionProgress = 0f;
                _cuttingStealth = player.GetComponent<PlayerStealthState>();
                _interactionStartPosition = position;
                if (_cuttingStealth != null) _cuttingStealth.Captured += OnPlayerCaptured;
                _cuttingAnimator = player.GetComponent<PlayerActionAnimator>();
                PlayCutGesture(position);
                if (cutSparks != null) cutSparks.Play();
                _interaction = StartCoroutine(CutFence(player, interactionDuration));
                return true;
            }
            // Completing the objective raises ObjectiveCompleted, which opens the gate via OnObjectiveCompleted.
            if (!player.Session.CompleteObjective(objectiveId))
            {
                player.Session.ShowMessage(lockedMessage);
                return false;
            }
            if (!IsOpen) SetOpen(true, true);
            return true;
        }

        private System.Collections.IEnumerator CutFence(PlayerInteractor player, float duration)
        {
            foreach (var light in interruptingLights)
                if (light != null) light.PlayerSpotted += OnPlayerSpotted;
            var elapsed = 0f;
            while (elapsed < duration && player != null && !IsOpen)
            {
                yield return null;
                if (player == null) { CancelInteraction(false); yield break; }
                if (_cuttingStealth != null && (_cuttingStealth.IsHidden || _cuttingStealth.IsChangingHidingSpot || _cuttingStealth.IsCaptured) ||
                    ((Vector2)player.transform.position - _interactionStartPosition).sqrMagnitude > 0.04f)
                {
                    CancelInteraction(true, "Cắt hàng rào bị gián đoạn. Hãy đứng yên và thử lại.");
                    yield break;
                }
                foreach (var light in interruptingLights)
                {
                    if (light == null || !light.Covers(player.transform.position)) continue;
                    CancelInteraction(true, "Đèn pha phát hiện bạn! Hãy trốn rồi thử cắt lại.");
                    yield break;
                }
                elapsed += Time.deltaTime;
                _interactionProgress = Mathf.Clamp01(elapsed / duration);
                if (elapsed < duration && _cuttingAnimator != null && !_cuttingAnimator.IsPlayingAction)
                    PlayCutGesture(player.transform.position);
            }
            UnsubscribeInterruptingLights();
            _interaction = null;
            _interacting = false;
            UnsubscribeCuttingPlayer();
            if (player == null || IsOpen) yield break;
            if (!player.Session.CompleteObjective(objectiveId))
            {
                player.Session.ShowMessage("Không thể cắt hàng rào lúc này.");
                yield break;
            }
            if (!IsOpen) SetOpen(true, true);
            player.Session.ShowMessage("Đã cắt xong hàng rào.");
        }

        private void OnPlayerSpotted(Vector2 position)
        {
            if (!_interacting) return;
            if (_cuttingStealth == null || Vector2.Distance(position, _cuttingStealth.transform.position) > 0.2f) return;
            CancelInteraction(true, "Đèn pha phát hiện bạn! Hãy trốn rồi thử cắt lại.");
        }

        private void OnPlayerCaptured() => CancelInteraction(true, "Bị phát hiện! Hãy trốn rồi thử cắt lại.");

        private void CancelInteraction(bool showMessage, string message = null)
        {
            if (_interaction != null)
            {
                StopCoroutine(_interaction);
                _interaction = null;
            }
            UnsubscribeInterruptingLights();
            var wasInteracting = _interacting;
            var cuttingSession = _cuttingStealth != null
                ? _cuttingStealth.GetComponent<PlayerInteractor>()?.Session
                : session;
            _interacting = false;
            _interactionProgress = 0f;
            UnsubscribeCuttingPlayer();
            if (showMessage && wasInteracting)
            {
                if (cuttingSession != null) cuttingSession.ShowMessage(message ?? "Cắt hàng rào bị gián đoạn.");
            }
        }

        public void ConfigureTimedCut(SweepingSpotlight[] lights, float duration)
        {
            CancelInteraction(false);
            interruptingLights = lights ?? Array.Empty<SweepingSpotlight>();
            interactionDuration = Mathf.Max(0f, duration);
            if (interactionContact == null)
            {
                var contact = transform.Find("Fence Cut Contact");
                if (contact == null)
                {
                    contact = new GameObject("Fence Cut Contact").transform;
                    contact.SetParent(transform, true);
                }
                contact.position = transform.position + Vector3.down * 1.2f;
                contact.gameObject.layer = LayerMask.NameToLayer("Interactable");
                var area = contact.GetComponent<CircleCollider2D>();
                if (area == null) area = contact.gameObject.AddComponent<CircleCollider2D>();
                area.radius = 1.35f;
                area.isTrigger = true;
                interactionContact = contact;
            }
        }

        private void PlayCutGesture(Vector2 position)
        {
            // The interaction contact sits in front of the fence. Face the visible mesh.
            _cuttingAnimator?.PlayAction("pry", (Vector2)transform.position - position, blockGameplayInput: false);
        }

        private void UnsubscribeCuttingPlayer()
        {
            if (cutSparks != null) cutSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_cuttingAnimator != null && _cuttingAnimator.CurrentAction == "pry")
                _cuttingAnimator.StopAction();
            _cuttingAnimator = null;
            if (_cuttingStealth != null) _cuttingStealth.Captured -= OnPlayerCaptured;
            _cuttingStealth = null;
        }

        private void UnsubscribeInterruptingLights()
        {
            if (interruptingLights == null) return;
            foreach (var light in interruptingLights)
                if (light != null) light.PlayerSpotted -= OnPlayerSpotted;
        }

        public WorldEntityRecord CaptureWorldState() =>
            new WorldEntityRecord { stableId = persistentId, state = IsOpen ? "open" : "closed" };

        public WorldEntityRecord CaptureBaselineWorldState() =>
            new WorldEntityRecord { stableId = persistentId, state = "closed" };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId || (record.state != "open" && record.state != "closed"))
                throw new ArgumentException("Gate world state does not match this stable ID.", nameof(record));
            CancelInteraction(false);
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
            if (cutGuide != null) cutGuide.SetActive(!open);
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
