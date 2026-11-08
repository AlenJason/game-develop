using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Powered fence section: blocks the gap, crackles and shocks anyone touching it (knock-back plus a loud alarm).
    /// When the breaker cuts power the gap becomes passable.
    /// </summary>
    public sealed class ElectricFence : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private Collider2D blocker;
        [SerializeField] private SpriteRenderer[] sparks = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private GameObject[] poweredOnly = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] unpoweredOnly = System.Array.Empty<GameObject>();
        [SerializeField, Min(0f)] private float alarmRadius = 12f;
        [SerializeField, Min(0f)] private float shockRadius = 0.85f;

        private bool _powered = true;
        private float _flicker;
        private float _shockCooldown;
        private PlayerStealthState _player;

        public bool IsPowered => _powered;

        private void Awake() => _player = FindAnyObjectByType<PlayerStealthState>();

        public void SetPowered(bool powered)
        {
            _powered = powered;
            if (blocker != null) blocker.enabled = powered;
            foreach (var spark in sparks) if (spark != null) spark.enabled = powered;
            foreach (var go in poweredOnly) if (go != null) go.SetActive(powered);
            foreach (var go in unpoweredOnly) if (go != null) go.SetActive(!powered);
        }

        private void Update()
        {
            if (!_powered) return;
            _flicker += Time.deltaTime;
            for (var i = 0; i < sparks.Length; i++)
                if (sparks[i] != null) sparks[i].enabled = Mathf.PingPong(_flicker * 7f + i * 0.37f, 1f) > 0.35f;

            _shockCooldown = Mathf.Max(0f, _shockCooldown - Time.deltaTime);
            if (_shockCooldown > 0f || _player == null || _player.IsHidden || _player.IsCaptured || blocker == null) return;
            var closest = blocker.ClosestPoint(_player.transform.position);
            var offset = (Vector2)_player.transform.position - closest;
            if (offset.sqrMagnitude > shockRadius * shockRadius) return;
            _shockCooldown = 1.5f;
            var body = _player.GetComponent<Rigidbody2D>();
            var away = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.down;
            if (body != null) body.position += away * 0.6f;
            NoiseSystem.Emit(closest, alarmRadius);
            GuardBrain.TriggerAlarm(closest, alarmRadius);
            _player.GetComponent<PlayerMovementModifiers>()?.ApplyRoot(1f);
            if (Audio.AudioService.Instance != null) Audio.AudioService.Instance.PlayAt("alert.guard", closest);
            FindAnyObjectByType<LevelSession>()?.ShowMessage("Hàng rào đang có điện! Hãy tìm cầu dao.");
        }
    }
}
