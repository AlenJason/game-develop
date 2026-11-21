using System;
using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class PlayerStealthState : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Collider2D _collider;
        private PlayerMotor _motor;
        private Rigidbody2D _body;
        private PlayerActionAnimator _actions;
        private Coroutine _hidingTransition;
        private HidingSpot _transitionSpot;

        public bool IsHidden { get; private set; }
        public bool HidingEntryWitnessed { get; private set; }
        public bool IsCaptured { get; private set; }
        public HidingSpot CurrentHidingSpot { get; private set; }
        public bool IsChangingHidingSpot => _hidingTransition != null;
        public event Action Captured;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<Collider2D>();
            _motor = GetComponent<PlayerMotor>();
            _body = GetComponent<Rigidbody2D>();
            _actions = GetComponent<PlayerActionAnimator>();
        }

        public void EnterHidingSpot(HidingSpot spot, bool witnessed, bool animate = false)
        {
            if (spot == null || IsCaptured || IsHidden || IsChangingHidingSpot)
                return;
            IsHidden = true;
            HidingEntryWitnessed = witnessed;
            CurrentHidingSpot = spot;
            SetPlayerMovement(false);
            if (!animate || !StartHidingMotion(spot, spot.InteriorPosition, entering: true))
                FinishHidingMotion(spot, spot.InteriorPosition, entering: true);
        }

        public void ExitHidingSpot(Vector2 exitPosition, bool animate = false)
        {
            if (!IsHidden || IsCaptured || IsChangingHidingSpot)
                return;
            if (!animate || !StartHidingMotion(CurrentHidingSpot, exitPosition, entering: false))
                FinishHidingMotion(CurrentHidingSpot, exitPosition, entering: false);
        }

        public void Capture()
        {
            if (IsCaptured)
                return;
            StopHidingMotion();
            IsCaptured = true;
            IsHidden = false;
            HidingEntryWitnessed = false;
            CurrentHidingSpot = null;
            if (_renderer != null)
                _renderer.enabled = true;
            if (_collider != null)
                _collider.enabled = false;
            if (_motor != null)
                _motor.enabled = false;
            GetComponent<PlayerInputReader>()?.SetGameplayBlocked(true);
            Captured?.Invoke();
        }

        public void ResetTransientState(Vector3 position)
        {
            StopHidingMotion();
            IsCaptured = false;
            IsHidden = false;
            HidingEntryWitnessed = false;
            CurrentHidingSpot = null;
            transform.position = position;
            if (_renderer != null) _renderer.enabled = true;
            if (_collider != null) _collider.enabled = true;
            if (_motor != null) _motor.enabled = true;
            GetComponent<PlayerInputReader>()?.SetGameplayBlocked(false);
        }

        private bool StartHidingMotion(HidingSpot spot, Vector2 destination, bool entering)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || _actions == null || spot == null) return false;
            var action = entering ? "hide-enter" : "hide-exit";
            var direction = destination - (Vector2)transform.position;
            if (!_actions.TryGetActionDuration(action, out var duration) || duration <= 0f ||
                !_actions.PlayAction(action, direction))
                return false;

            if (_renderer != null) _renderer.enabled = true;
            _transitionSpot = spot;
            _hidingTransition = StartCoroutine(PlayHidingMotion(spot, destination, entering, duration));
            return true;
        }

        private IEnumerator PlayHidingMotion(HidingSpot spot, Vector2 destination, bool entering, float duration)
        {
            Vector2 start = transform.position;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                var progress = elapsed / duration;
                var openness = Mathf.Min(Mathf.InverseLerp(0f, 0.25f, progress), Mathf.InverseLerp(1f, 0.78f, progress));
                if (spot != null) spot.SetTransitionVisual(openness);
                var offset = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.14f, 0.90f, progress));
                SetPosition(Vector2.Lerp(start, destination, offset));
                yield return null;
            }

            _hidingTransition = null;
            _transitionSpot = null;
            if (!entering && spot != null && !spot.IsExitClear(transform))
            {
                // A moving obstacle may have entered the exit after the animation started.
                FinishHidingMotion(spot, spot.InteriorPosition, entering: true);
                yield break;
            }
            FinishHidingMotion(spot, destination, entering);
        }

        private void FinishHidingMotion(HidingSpot spot, Vector2 destination, bool entering)
        {
            SetPosition(destination);
            if (spot != null) spot.SetTransitionVisual(0f);
            if (_renderer != null) _renderer.enabled = !entering;
            if (!entering)
            {
                IsHidden = false;
                HidingEntryWitnessed = false;
                CurrentHidingSpot = null;
                SetPlayerMovement(true);
            }
        }

        private void StopHidingMotion()
        {
            if (_hidingTransition != null) StopCoroutine(_hidingTransition);
            if (_transitionSpot != null) _transitionSpot.SetTransitionVisual(0f);
            _hidingTransition = null;
            _transitionSpot = null;
        }

        private void SetPlayerMovement(bool enabled)
        {
            if (_body != null) _body.linearVelocity = Vector2.zero;
            if (_collider != null) _collider.enabled = enabled;
            if (_motor == null) return;
            _motor.ResetMovementOrigin(transform.position);
            _motor.enabled = enabled;
        }

        private void SetPosition(Vector2 position)
        {
            if (_body != null) _body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
