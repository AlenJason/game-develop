using System;
using System.Collections;
using BreakoutIsle.Audio;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
public sealed class BearTrapHazard : MonoBehaviour, IPersistedWorldState
    {
        public const int ArmedFrame = 0, ClosingFrame = 1, ShutFrame = 2, SpentFrame = 3;
        private const float SnapFps = 16f;

        [SerializeField] private string persistentId;
        [SerializeField] private SpriteRenderer hiddenTrapSprite;
        [SerializeField] private Collider2D trapTrigger;
        [SerializeField] private bool startsRevealed;
        [Tooltip("Armed, closing, shut, spent.")]
        [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
        [SerializeField, Min(0f)] private float noiseRadius = 10f;
        [Tooltip("A thrown item landing this close to the trap springs it.")]
        [SerializeField, Min(0.1f)] private float itemSpringRadius = 0.5f;
        private bool _triggered;
        private bool _revealed;
        private Coroutine _snap;
        private string _groundLayer;
        private int _groundOrder;

        public string PersistentId => persistentId;
        public bool IsTriggered => _triggered;

        private void Awake()
        {
            if (hiddenTrapSprite != null)
            {
                _groundLayer = hiddenTrapSprite.sortingLayerName;
                _groundOrder = hiddenTrapSprite.sortingOrder;
            }
            SetRevealed(startsRevealed);
        }

        public void Reveal() => SetRevealed(true);

        /// <summary>Rook stepped on the armed trap: the jaws snap shut on the leg until the escape bar is filled.</summary>
        public void Activate(Collider2D other)
        {
            if (_triggered || !_revealed) return;
            var player = other.GetComponentInParent<PlayerMovementModifiers>();
            if (player == null) return;
            Spring();
            var escape = player.GetComponent<BearTrapEscape>();
            if (escape == null) escape = player.gameObject.AddComponent<BearTrapEscape>();
            escape.Begin(this);
        }

        /// <summary>A thrown item landed at <paramref name="position"/>: springs the nearest armed trap in reach (hidden ones too),
        /// and the snap draws guards like any noise.</summary>
        public static bool SpringAt(Vector2 position)
        {
            BearTrapHazard nearest = null;
            var best = float.PositiveInfinity;
            foreach (var trap in FindObjectsByType<BearTrapHazard>())
            {
                if (trap == null || trap._triggered) continue;
                var distance = Vector2.Distance(trap.transform.position, position);
                if (distance > trap.itemSpringRadius || distance >= best) continue;
                nearest = trap;
                best = distance;
            }
            if (nearest == null) return false;
            nearest.SetRevealed(true);
            nearest.Spring();
            return true;
        }

        private void Spring()
        {
            _triggered = true;
            if (trapTrigger != null) trapTrigger.enabled = false;
            NoiseSystem.Emit(transform.position, noiseRadius);
            if (AudioService.Instance != null) AudioService.Instance.PlayAt("hazard.bear_trap.snap", transform.position);
            StopSnap();
            if (isActiveAndEnabled) _snap = StartCoroutine(PlaySnap());
            else SetFrame(ShutFrame);
        }

        private IEnumerator PlaySnap()
        {
            for (var frame = ArmedFrame; frame <= ShutFrame; frame++)
            {
                SetFrame(frame);
                yield return new WaitForSeconds(1f / SnapFps);
            }
            _snap = null;
        }

        /// <summary>While a leg is caught the shut jaws draw over Rook's feet.</summary>
        internal void DrawAbove(int playerSortingOrder)
        {
            if (hiddenTrapSprite == null) return;
            hiddenTrapSprite.sortingLayerName = "Actors";
            hiddenTrapSprite.sortingOrder = playerSortingOrder + 1;
        }

        internal void EndHold(bool escaped)
        {
            if (hiddenTrapSprite != null)
            {
                hiddenTrapSprite.sortingLayerName = _groundLayer;
                hiddenTrapSprite.sortingOrder = _groundOrder;
            }
            if (escaped)
            {
                StopSnap();
                SetFrame(SpentFrame);
            }
        }

        private void StopSnap()
        {
            if (_snap == null) return;
            StopCoroutine(_snap);
            _snap = null;
        }

        private void SetFrame(int index)
        {
            if (hiddenTrapSprite != null && frames != null && index < frames.Length && frames[index] != null)
                hiddenTrapSprite.sprite = frames[index];
        }

        public void SetRevealed(bool revealed)
        {
            _revealed = revealed;
            if (hiddenTrapSprite != null) hiddenTrapSprite.enabled = revealed;
            if (trapTrigger != null) trapTrigger.enabled = revealed && !_triggered;
        }

        public WorldEntityRecord CaptureWorldState() => new WorldEntityRecord
        {
            stableId = persistentId,
            state = _triggered ? "triggered" : _revealed ? "revealed" : "hidden"
        };

        public WorldEntityRecord CaptureBaselineWorldState() => new WorldEntityRecord
        {
            stableId = persistentId,
            state = startsRevealed ? "revealed" : "hidden"
        };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId ||
                (record.state != "hidden" && record.state != "revealed" && record.state != "triggered"))
                throw new ArgumentException("Bear trap state does not match this stable ID.", nameof(record));
            StopSnap();
            _triggered = record.state == "triggered";
            SetFrame(_triggered ? ShutFrame : ArmedFrame);
            SetRevealed(record.state != "hidden");
        }
    }
}
