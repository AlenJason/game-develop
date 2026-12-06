using System;
using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class QuestActionInteractable : MonoBehaviour, IPlayerInteractable, IPersistedWorldState
    {
        [SerializeField] private string persistentId;
        [SerializeField] private string objectiveId;
        [SerializeField] private string prompt = "Interact";
        [SerializeField] private Animator animator;
        [SerializeField] private string animationTrigger = "Open";
        [SerializeField] private string completedAnimatorState;
        [SerializeField] private LevelSession session;
        [SerializeField] private Collider2D interactionCollider;
        [Tooltip("Optional Rook action played on success, e.g. climb.")]
        [SerializeField] private string playerAction;
        [SerializeField] private Transform traversalApproach;
        [SerializeField] private Transform traversalCrest;
        [SerializeField] private Transform traversalLanding;
        private bool _completed;
        private Coroutine _traversal;
        private PlayerActionAnimator _traversalAnimator;
        private PlayerStealthState _traversalStealth;
        private Collider2D _traversalCollider;
        private SpriteRenderer _traversalRenderer;
        private YSortRenderer _traversalSort;
        private SpriteRenderer _climbProp;
        private bool _colliderWasEnabled;
        private bool _rendererWasEnabled;

        public string StableId => persistentId;
        public string PersistentId => persistentId;
        public string Prompt => prompt;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (interactionCollider == null) interactionCollider = GetComponent<Collider2D>();
            if (session == null) session = FindObjectOfType<LevelSession>();
        }

        private void OnEnable() { if (session != null) session.ObjectiveReset += OnObjectiveReset; }
        private void OnDisable()
        {
            if (session != null) session.ObjectiveReset -= OnObjectiveReset;
            CancelTraversal();
        }

        public bool CanInteract(PlayerInteractor player) =>
            !_completed && _traversal == null && player != null && player.Session != null;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return false;
            if (traversalApproach != null && traversalCrest != null && traversalLanding != null)
                return StartTraversal(player);
            if (!player.Session.CompleteObjective(objectiveId))
                return false;
            SetCompleted(true, true);
            if (!string.IsNullOrWhiteSpace(playerAction))
                player.GetComponent<PlayerActionAnimator>()?.PlayAction(playerAction,
                    (Vector2)(transform.position - player.transform.position));
            return true;
        }

        private bool StartTraversal(PlayerInteractor player)
        {
            if (player.Session.Progress?.Current?.id != objectiveId)
            {
                player.Session.ShowMessage("Hãy mở lối qua hàng rào trước.");
                return false;
            }

            var actions = player.GetComponent<PlayerActionAnimator>();
            if (actions == null || !actions.TryGetActionDuration(playerAction, out var duration) ||
                !actions.PlayAction(playerAction, (Vector2)(traversalCrest.position - traversalApproach.position),
                    returnToLocomotion: false))
                return false;

            _traversalAnimator = actions;
            _traversalStealth = player.GetComponent<PlayerStealthState>();
            _traversalCollider = player.GetComponent<Collider2D>();
            _traversalRenderer = player.GetComponent<SpriteRenderer>();
            _traversalSort = player.GetComponent<YSortRenderer>();
            _climbProp = GetComponent<SpriteRenderer>();
            _colliderWasEnabled = _traversalCollider != null && _traversalCollider.enabled;
            _rendererWasEnabled = _traversalRenderer != null && _traversalRenderer.enabled;
            if (_traversalCollider != null)
                _traversalCollider.enabled = false;
            _traversal = StartCoroutine(Traverse(player, duration));
            return true;
        }

        private IEnumerator Traverse(PlayerInteractor player, float duration)
        {
            var body = player.GetComponent<Rigidbody2D>();
            var motor = player.GetComponent<PlayerMotor>();
            var start = (Vector2)player.transform.position;
            var approach = (Vector2)traversalApproach.position;
            var crest = (Vector2)traversalCrest.position;
            var landing = (Vector2)traversalLanding.position;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                if (player == null || (_traversalStealth != null && _traversalStealth.IsCaptured))
                {
                    _traversal = null;
                    ReleaseTraversal();
                    yield break;
                }

                elapsed += Time.deltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                if (progress < 0.24f)
                    MovePlayer(player.transform, body, Vector2.Lerp(start, approach, progress / 0.24f));
                else if (progress < 0.76f)
                {
                    if (_traversalSort != null && _climbProp != null && _traversalRenderer != null &&
                        _climbProp.sortingLayerID == _traversalRenderer.sortingLayerID)
                        _traversalSort.MinimumSortingOrder = _climbProp.sortingOrder + 1;
                    MovePlayer(player.transform, body, Vector2.Lerp(approach, crest, (progress - 0.24f) / 0.52f));
                }
                else
                {
                    // The outer wall tilemap renders behind actors for normal play. Hide Rook once
                    // he passes the crest so the wall edge occludes the crossing instead of showing
                    // the climb animation floating over the outside wall.
                    if (_traversalRenderer != null) _traversalRenderer.enabled = false;
                    MovePlayer(player.transform, body, Vector2.Lerp(crest, landing, (progress - 0.76f) / 0.24f));
                }
                motor?.ResetMovementOrigin(player.transform.position);
            }

            _traversal = null;
            SetCompleted(true, true);
            if (!player.Session.CompleteObjective(objectiveId))
            {
                SetCompleted(false, false);
                MovePlayer(player.transform, body, approach);
            }
            ReleaseTraversal();
        }

        private static void MovePlayer(Transform player, Rigidbody2D body, Vector2 position)
        {
            player.position = new Vector3(position.x, position.y, player.position.z);
            if (body == null)
                return;
            body.linearVelocity = Vector2.zero;
            body.position = position;
        }

        private void CancelTraversal()
        {
            if (_traversal == null)
                return;
            StopCoroutine(_traversal);
            _traversal = null;
            ReleaseTraversal();
        }

        private void ReleaseTraversal()
        {
            var captured = _traversalStealth != null && _traversalStealth.IsCaptured;
            if (!captured && _traversalCollider != null)
                _traversalCollider.enabled = _colliderWasEnabled;
            if (_traversalRenderer != null)
                _traversalRenderer.enabled = _rendererWasEnabled;
            if (!captured && _traversalAnimator != null)
                _traversalAnimator.StopAction();
            _traversalAnimator = null;
            _traversalCollider = null;
            _traversalRenderer = null;
            _traversalStealth = null;
            if (_traversalSort != null) _traversalSort.MinimumSortingOrder = null;
            _traversalSort = null;
            _climbProp = null;
        }

        public WorldEntityRecord CaptureWorldState() => new WorldEntityRecord { stableId = persistentId, state = _completed ? "completed" : "available" };
        public WorldEntityRecord CaptureBaselineWorldState() => new WorldEntityRecord { stableId = persistentId, state = "available" };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId || (record.state != "completed" && record.state != "available"))
                throw new ArgumentException("Interactable world state does not match this stable ID.", nameof(record));
            CancelTraversal();
            SetCompleted(record.state == "completed", false);
        }

        private void SetCompleted(bool completed, bool playTransition)
        {
            _completed = completed;
            if (interactionCollider != null) interactionCollider.enabled = !completed;
            if (animator == null) return;
            if (completed && playTransition && !string.IsNullOrEmpty(animationTrigger))
                animator.SetTrigger(animationTrigger);
            else if (completed && !string.IsNullOrWhiteSpace(completedAnimatorState))
            {
                animator.Play(completedAnimatorState, 0, 1f);
                animator.Update(0f);
            }
            else if (!completed)
                animator.Rebind();
        }

        private void OnObjectiveReset(string id)
        {
            if (id != objectiveId)
                return;
            CancelTraversal();
            SetCompleted(false, false);
        }
    }
}
