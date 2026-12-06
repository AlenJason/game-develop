using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class HidingSpot : MonoBehaviour, IPlayerInteractable
    {
        private static readonly List<HidingSpot> Active = new List<HidingSpot>();
        [SerializeField] private string persistentId;
        [SerializeField] private string prompt = "Ẩn nấp";
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform interiorPoint;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite[] transitionFrames = Array.Empty<Sprite>();
        private SpriteRenderer _renderer;
        private Sprite _closedSprite;
        public string StableId => persistentId;
        public string Prompt => prompt;
        public Vector2 ExitPosition => exitPoint != null ? (Vector2)exitPoint.position : (Vector2)transform.position;
        public Vector2 InspectionPosition => ExitPosition;
        internal Vector2 InteriorPosition => interiorPoint != null ? (Vector2)interiorPoint.position : (Vector2)transform.position;
        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() => Active.Remove(this);
        public bool CanInteract(PlayerInteractor player)
        {
            var state = player != null ? player.GetComponent<PlayerStealthState>() : null;
            if (state == null || state.IsCaptured || state.IsChangingHidingSpot) return false;
            return state.IsHidden
                ? state.CurrentHidingSpot == this && IsExitClear(player.transform)
                : IsExitClear(player.transform);
        }
        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            var state = player.GetComponent<PlayerStealthState>();
            if (state.IsHidden)
            {
                state.ExitHidingSpot(ExitPosition, animate: true);
                return true;
            }
            var witnessed = GuardBrain.IsPositionObserved(player.transform.position, state);
            GuardBrain.NotifyHidingEntry(state, this, witnessed);
            state.EnterHidingSpot(this, witnessed, animate: true);
            return true;
        }

        internal bool IsExitClear(Transform player)
        {
            if (exitPoint == null) return false;
            foreach (var collider in Physics2D.OverlapCircleAll(ExitPosition, 0.22f))
            {
                if (collider == null || collider.isTrigger || collider.GetComponentInParent<HidingSpot>() == this ||
                    collider.transform == player || collider.transform.IsChildOf(player))
                    continue;
                return false;
            }
            return true;
        }

        internal void SetTransitionVisual(float openness)
        {
            var frameCount = transitionFrames?.Length ?? 0;
            if (frameCount == 0 && openSprite == null) return;
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
                if (_renderer == null) return;
                _closedSprite = _renderer.sprite;
            }
            if (openness <= 0f) _renderer.sprite = _closedSprite;
            else if (frameCount > 1)
                _renderer.sprite = transitionFrames[Mathf.RoundToInt(Mathf.Clamp01(openness) * (frameCount - 1))] ?? _closedSprite;
            else
                _renderer.sprite = openness >= 0.5f && openSprite != null ? openSprite : _closedSprite;
        }
        public static HidingSpot FindNearest(Vector2 position, float radius)
        {
            HidingSpot best = null;
            var bestDistance = radius * radius;
            foreach (var spot in Active)
            {
                if (spot == null) continue;
                var distance = ((Vector2)spot.transform.position - position).sqrMagnitude;
                if (distance > bestDistance) continue;
                best = spot;
                bestDistance = distance;
            }
            return best;
        }
    }
}
