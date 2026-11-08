using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Plays Rook's looping crawl animation while the player passes through an opened vent gate on the same object.
    /// </summary>
    [RequireComponent(typeof(GateInteractable))]
    public sealed class VentCrawlTrigger : MonoBehaviour
    {
        private const float Padding = 0.25f;

        private GateInteractable _gate;
        private PlayerActionAnimator _actions;
        private Transform _player;
        private bool _crawling;

        private void Awake() => _gate = GetComponent<GateInteractable>();

        private void Update()
        {
            if (_actions == null)
            {
                _actions = FindAnyObjectByType<PlayerActionAnimator>();
                if (_actions == null) return;
                _player = _actions.transform;
            }
            var area = _gate.ClosedBounds;
            area.Expand(Padding * 2f);
            var position = (Vector2)_player.position;
            var inside = _gate.IsOpen && area.size.sqrMagnitude > 0f &&
                         position.x >= area.min.x && position.x <= area.max.x &&
                         position.y >= area.min.y && position.y <= area.max.y;
            if (inside && !_crawling)
                _crawling = _actions.PlayLoop("crawl");
            else if (!inside && _crawling)
            {
                _crawling = false;
                if (_actions.CurrentAction == "crawl") _actions.StopAction();
            }
        }

        private void OnDisable()
        {
            if (_crawling && _actions != null && _actions.CurrentAction == "crawl") _actions.StopAction();
            _crawling = false;
        }
    }
}
