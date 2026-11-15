using System;
using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Visual and audible feedback for one step of an ordered sequence (a sewer valve): plays the open frames when its
    /// objective completes, returns to the closed frame when the group resets or a checkpoint restores it, and makes a
    /// loud clank (noise for guards) plus a HUD message when it is the step that was used out of order.
    /// </summary>
    public sealed class SequenceResetFeedback : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private string objectiveId;
        [SerializeField] private string symbol;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] openFrames = Array.Empty<Sprite>();
        [SerializeField, Min(1)] private int framesPerSecond = 8;
        [SerializeField, Min(0f)] private float noiseRadius = 10f;
        [SerializeField] private string resetMessage = "Sai thứ tự! Các van đã khoá lại.";

        private bool _subscribed;
        private Coroutine _animation;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (!_subscribed && session != null)
            {
                session.ObjectiveCompleted += OnCompleted;
                session.ObjectiveReset += OnReset;
                session.SequenceReset += OnSequenceReset;
                session.InventoryChanged += Sync;
                _subscribed = true;
            }
            Sync();
        }

        private void OnDisable()
        {
            if (!_subscribed || session == null) return;
            session.ObjectiveCompleted -= OnCompleted;
            session.ObjectiveReset -= OnReset;
            session.SequenceReset -= OnSequenceReset;
            session.InventoryChanged -= Sync;
            _subscribed = false;
        }

        private void Start() => Sync();

        private bool IsOpen => session != null && session.Progress != null && session.Progress.IsCompleted(objectiveId);

        private void OnCompleted(string id)
        {
            if (id != objectiveId) return;
            if (isActiveAndEnabled && Application.isPlaying && openFrames.Length > 0)
            {
                if (_animation != null) StopCoroutine(_animation);
                _animation = StartCoroutine(PlayOpen());
            }
            else Sync();
            session.ShowMessage("Van " + symbol + " đã mở (" + OpenedInGroup() + "/" + GroupSize() + ")");
        }

        private void OnReset(string id)
        {
            if (id == objectiveId) Sync();
        }

        private void OnSequenceReset(string group, string attemptedId)
        {
            if (attemptedId != objectiveId) return;
            NoiseSystem.Emit(transform.position, noiseRadius);
            session.ShowMessage(resetMessage);
        }

        /// <summary>Snap to the frame matching the objective state (after reset or checkpoint restore).</summary>
        public void Sync()
        {
            if (_animation != null && !IsOpen)
            {
                StopCoroutine(_animation);
                _animation = null;
            }
            if (_animation != null || spriteRenderer == null || openFrames.Length == 0) return;
            spriteRenderer.sprite = openFrames[IsOpen ? openFrames.Length - 1 : 0];
        }

        private IEnumerator PlayOpen()
        {
            var wait = new WaitForSeconds(1f / framesPerSecond);
            foreach (var frame in openFrames)
            {
                spriteRenderer.sprite = frame;
                yield return wait;
            }
            _animation = null;
            Sync();
        }

        private string GroupOf()
        {
            foreach (var step in session.Objectives.steps) if (step.id == objectiveId) return step.sequenceGroupId;
            return null;
        }

        private int GroupSize()
        {
            var group = GroupOf();
            var n = 0;
            foreach (var step in session.Objectives.steps) if (step.sequenceGroupId == group) n++;
            return n;
        }

        private int OpenedInGroup()
        {
            var group = GroupOf();
            var n = 0;
            foreach (var step in session.Objectives.steps)
                if (step.sequenceGroupId == group && session.Progress.IsCompleted(step.id)) n++;
            return n;
        }
    }
}
