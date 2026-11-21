using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Keeps Rook low and slow between the hatch and outlet once the grille has opened.
    /// </summary>
    [RequireComponent(typeof(GateInteractable))]
    public sealed class VentCrawlTrigger : MonoBehaviour
    {
        private const float Padding = 0.25f;
        private const float CrawlSpeedMultiplier = 0.65f;

        [SerializeField] private BoxCollider2D crawlArea;
        [SerializeField] private BoxCollider2D[] approaches = System.Array.Empty<BoxCollider2D>();

        private GateInteractable _gate;
        private PlayerActionAnimator _actions;
        private PlayerMovementModifiers _movement;
        private int _surfaceKey;
        private bool _crawling;

        private void Awake()
        {
            _gate = GetComponent<GateInteractable>();
            _surfaceKey = GetEntityId().GetHashCode();
        }

        private void Update()
        {
            if (_actions == null)
            {
                _actions = FindAnyObjectByType<PlayerActionAnimator>();
                if (_actions == null) return;
                _movement = _actions.GetComponent<PlayerMovementModifiers>();
            }
            var area = crawlArea != null ? crawlArea.bounds : _gate.ClosedBounds;
            if (crawlArea == null) area.Expand(Padding * 2f);
            var position = (Vector2)_actions.transform.position;
            var inside = _gate.IsPassable && IsInCrawlArea(area, position);
            if (!inside || !_actions.UpdateCrawl())
            {
                EndCrawl();
                return;
            }
            if (_crawling) return;
            _crawling = true;
            if (_movement != null) _movement.SetSurface(_surfaceKey, CrawlSpeedMultiplier, water: false);
        }

        private void OnDisable() => EndCrawl();

        private bool IsInCrawlArea(Bounds area, Vector2 position)
        {
            if (area.size.sqrMagnitude > 0f && area.Contains(position)) return true;
            foreach (var approach in approaches)
                if (approach != null && approach.bounds.Contains(position)) return true;
            return false;
        }

        private void EndCrawl()
        {
            if (!_crawling) return;
            _crawling = false;
            if (_movement != null) _movement.RemoveSurface(_surfaceKey);
            if (_actions != null && _actions.CurrentAction == "crawl") _actions.StopAction();
        }
    }
}
