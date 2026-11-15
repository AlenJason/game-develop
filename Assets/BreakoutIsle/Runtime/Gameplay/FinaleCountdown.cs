using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Pure finale clock: 60 s from the boat key, expires exactly once, stops when the boat is reached.</summary>
    public sealed class FinaleClock
    {
        public const float DurationSeconds = 60f;

        public float Remaining { get; private set; } = DurationSeconds;
        public bool Running { get; private set; }
        public bool Expired { get; private set; }

        public void Start()
        {
            Remaining = DurationSeconds;
            Running = true;
            Expired = false;
        }

        public void Stop() => Running = false;

        /// <summary>Returns true on the one tick the clock runs out.</summary>
        public bool Tick(float deltaTime)
        {
            if (!Running) return false;
            Remaining = Mathf.Max(0f, Remaining - deltaTime);
            if (Remaining > 0f) return false;
            Running = false;
            Expired = true;
            return true;
        }

        /// <summary>Checkpoint retry: back to a full minute if the key is held and the boat not yet reached, else off.</summary>
        public void Resync(bool keyTaken, bool escaped)
        {
            if (keyTaken && !escaped) Start();
            else { Remaining = DurationSeconds; Running = false; Expired = false; }
        }
    }

    /// <summary>
    /// Level 10 finale: taking the boat key (after its checkpoint is saved) starts a 60 s countdown; running out counts
    /// as being caught, so the player retries from after-boat-key with a fresh minute. Reaching the boat stops it.
    /// </summary>
    public sealed class FinaleCountdown : MonoBehaviour
    {
        public const string StartObjective = "boat_key_found";
        public const string EndObjective = "boat_escape_started";

        [SerializeField] private LevelSession session;
        [SerializeField] private PlayerStealthState player;

        private readonly FinaleClock _clock = new FinaleClock();
        private bool _resyncPending;

        public FinaleClock Clock => _clock;
        public static FinaleCountdown Active { get; private set; }
        public event Action Started;
        public event Action Expired;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            if (player == null) player = FindAnyObjectByType<PlayerStealthState>();
        }

        private void OnEnable()
        {
            Active = this;
            if (session != null) session.ObjectiveCompleted += OnObjectiveCompleted;
            _resyncPending = true;
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
            if (session != null) session.ObjectiveCompleted -= OnObjectiveCompleted;
        }

        private void OnObjectiveCompleted(string id)
        {
            if (id == StartObjective) { _clock.Start(); Started?.Invoke(); }
            else if (id == EndObjective) _clock.Stop();
        }

        /// <summary>Called by <see cref="ForestGameplayResetter"/> on checkpoint retry; re-read progress next frame, once the
        /// restore has finished.</summary>
        public void ResetForRetry() => _resyncPending = true;

        private void Update()
        {
            if (_resyncPending && session != null && session.Progress != null)
            {
                _resyncPending = false;
                var wasRunning = _clock.Running;
                _clock.Resync(session.Progress.IsCompleted(StartObjective), session.Progress.IsCompleted(EndObjective));
                if (_clock.Running && !wasRunning) Started?.Invoke();
            }
            if (!_clock.Tick(Time.deltaTime)) return;
            Expired?.Invoke();
            session?.ShowMessage("Hết giờ! Cảnh sát đã vây kín cầu tàu.");
            if (player != null) player.Capture();
        }
    }
}
