using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class SupportItemPickup : MonoBehaviour, IPlayerInteractable, IPersistedWorldState
    {
        [SerializeField] private string persistentId;
        [SerializeField] private string itemId;
        [SerializeField] private string prompt = "Pick up";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D pickupCollider;
        [Tooltip("Stolen goods (Level 9 butcher's meat): only taken while the player sneaks; otherwise the owner would notice.")]
        [SerializeField] private bool requiresSneak;
        [SerializeField] private string notSneakingMessage = "Người bán đang để ý — bấm Ctrl đi nhẹ rồi mới lén lấy.";
        private bool _collected;

        public string StableId => persistentId;
        public string PersistentId => persistentId;
        public string Prompt => prompt;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (pickupCollider == null) pickupCollider = GetComponent<Collider2D>();
        }

        public bool CanInteract(PlayerInteractor player) => !_collected && player != null && player.Session != null;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            var motor = player.GetComponent<PlayerMotor>();
            if (!CanTake(requiresSneak, motor != null && motor.IsSneaking))
            {
                player.Session.ShowMessage(notSneakingMessage);   // ponytail: no detection yet, the owner reaction comes later
                return false;
            }
            if (!player.Session.TryAddSupportItem(itemId, out _)) return false;
            SetCollected(true);
            return true;
        }

        public static bool CanTake(bool requiresSneak, bool sneaking) => !requiresSneak || sneaking;

        public WorldEntityRecord CaptureWorldState() => new WorldEntityRecord
        {
            stableId = persistentId,
            state = _collected ? "collected" : "available"
        };

        public WorldEntityRecord CaptureBaselineWorldState() => new WorldEntityRecord
        {
            stableId = persistentId,
            state = "available"
        };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId ||
                (record.state != "collected" && record.state != "available"))
                throw new ArgumentException("Support pickup state does not match this stable ID.", nameof(record));
            SetCollected(record.state == "collected");
        }

        private void SetCollected(bool collected)
        {
            _collected = collected;
            if (spriteRenderer != null) spriteRenderer.enabled = !collected;
            if (pickupCollider != null) pickupCollider.enabled = !collected;
        }
    }
}
