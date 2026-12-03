using System;
using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class QuestPickup : MonoBehaviour, IPlayerInteractable, IInteractionContact, IPersistedWorldState
    {
        [SerializeField] private string persistentId;
        [SerializeField] private string itemId;
        [SerializeField] private string objectiveId;
        [SerializeField] private string prompt = "Pick up";
        [Tooltip("Optional outfit worn when this pickup succeeds, e.g. \"civilian\" for the level 7 clothes.")]
        [SerializeField] private string outfitId;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D pickupCollider;
        [SerializeField] private Vector2 interactionOffset;
        [SerializeField] private bool hideSpriteWhenCollected = true;
        private bool _collected;
        private Coroutine _hideVisual;

        public string StableId => persistentId;
        public string Prompt => prompt;
        public string PersistentId => persistentId;
        public Vector2 InteractionContact => transform.TransformPoint(interactionOffset);

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (pickupCollider == null) pickupCollider = GetComponent<Collider2D>();
        }

        private void OnDisable()
        {
            StopPendingVisual();
            ApplyVisual();
        }

        public bool CanInteract(PlayerInteractor player) => !_collected && player != null && player.Session != null;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            var inventory = player.Session.Inventory;
            if (inventory == null || !inventory.AddQuestItem(itemId)) return false;
            if (string.IsNullOrWhiteSpace(objectiveId))
            {
                SetCollected(true, player);
                player.Session.NotifyInventoryChanged();
                return true;
            }
            if (!player.Session.CompleteObjective(objectiveId))
            {
                inventory.RemoveQuestItem(itemId);
                return false;
            }
            SetCollected(true, string.IsNullOrWhiteSpace(outfitId) ? player : null);
            if (!string.IsNullOrWhiteSpace(outfitId)) player.Session.SetOutfit(outfitId);
            return true;
        }

        public WorldEntityRecord CaptureWorldState() => new WorldEntityRecord { stableId = persistentId, state = _collected ? "collected" : "available" };
        public WorldEntityRecord CaptureBaselineWorldState() => new WorldEntityRecord { stableId = persistentId, state = "available" };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId || (record.state != "collected" && record.state != "available"))
                throw new ArgumentException("Pickup world state does not match this stable ID.", nameof(record));
            SetCollected(record.state == "collected");
        }

        private void SetCollected(bool collected, PlayerInteractor actor = null)
        {
            StopPendingVisual();
            _collected = collected;
            if (pickupCollider != null) pickupCollider.enabled = !collected;
            var actions = actor != null ? actor.GetComponent<PlayerActionAnimator>() : null;
            if (collected && hideSpriteWhenCollected && actions != null && isActiveAndEnabled &&
                Application.isPlaying && actions.TryGetActionDuration("interact", out var duration))
            {
                _hideVisual = StartCoroutine(HideAtContact(duration * 0.5f));
                return;
            }
            ApplyVisual();
        }

        private IEnumerator HideAtContact(float delay)
        {
            yield return new WaitForSeconds(delay);
            _hideVisual = null;
            ApplyVisual();
        }

        private void StopPendingVisual()
        {
            if (_hideVisual == null) return;
            StopCoroutine(_hideVisual);
            _hideVisual = null;
        }

        private void ApplyVisual()
        {
            if (spriteRenderer != null) spriteRenderer.enabled = !_collected || !hideSpriteWhenCollected;
        }
    }
}
