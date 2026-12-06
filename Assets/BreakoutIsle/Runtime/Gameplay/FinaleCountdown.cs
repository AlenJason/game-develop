using System;
using BreakoutIsle.Audio;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Pure finale clock: 60 s from the pier gate, expires exactly once, stops when the boat is reached.</summary>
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

        /// <summary>Checkpoint retry: back to a full minute if the pier gate is open and the boat not yet reached, else off.</summary>
        public void Resync(bool gateOpened, bool escaped)
        {
            if (gateOpened && !escaped) Start();
            else { Remaining = DurationSeconds; Running = false; Expired = false; }
        }
    }

    /// <summary>
    /// Level 10 finale: opening the pier gate (after its checkpoint is saved) starts a 60 s countdown; running out counts
    /// as being caught, so the player retries from after-pier-gate with a fresh minute. Reaching the boat stops it.
    /// </summary>
    public sealed class FinaleCountdown : MonoBehaviour
    {
        public const string StartObjective = "pier_gate_opened";
        public const string EndObjective = "boat_escape_started";

        [SerializeField] private LevelSession session;
        [SerializeField] private PlayerStealthState player;
        [Tooltip("Alarm lamps that flash while the clock runs.")]
        [SerializeField] private SpriteRenderer[] alarmLights = Array.Empty<SpriteRenderer>();
        [SerializeField] private Sprite lightOff;
        [SerializeField] private Sprite lightOn;

        private const float VigilanceRefreshSeconds = 10f;
        private const float BlinkSeconds = 0.4f;
        private float _vigilanceTimer;
        private float _blinkTimer;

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
            if (id == StartObjective) { _clock.Start(); BeginAlarm(); }
            else if (id == EndObjective) { _clock.Stop(); EndAlarm(); }
        }

        /// <summary>Called by <see cref="ForestGameplayResetter"/> on checkpoint retry; re-read progress next frame, once the
        /// restore has finished.</summary>
        public void ResetForRetry() => _resyncPending = true;

        /// <summary>Siren: every guard on Suspicious-level alert, the lamps flash, the chase music plays.</summary>
        private void BeginAlarm()
        {
            _vigilanceTimer = 0f;
            _blinkTimer = 0f;
            AudioService.Instance?.CrossfadeMusic("music.chase");
            Started?.Invoke();
        }

        private void TickAlarm(float deltaTime)
        {
            _vigilanceTimer -= deltaTime;
            if (_vigilanceTimer <= 0f)
            {
                _vigilanceTimer = VigilanceRefreshSeconds;
                GuardBrain.RaiseVigilance(VigilanceRefreshSeconds + 1f);
            }
            _blinkTimer += deltaTime;
            var on = Mathf.FloorToInt(_blinkTimer / BlinkSeconds) % 2 == 0;
            foreach (var lamp in alarmLights) if (lamp != null) lamp.sprite = on ? lightOn : lightOff;
        }

        private void EndAlarm()
        {
            foreach (var lamp in alarmLights) if (lamp != null) lamp.sprite = lightOff;
            AudioService.Instance?.CrossfadeMusic("music.stealth");
        }

        private void Update()
        {
            if (_resyncPending && session != null && session.Progress != null)
            {
                _resyncPending = false;
                var wasRunning = _clock.Running;
                _clock.Resync(session.Progress.IsCompleted(StartObjective), session.Progress.IsCompleted(EndObjective));
                if (_clock.Running) BeginAlarm();
                else if (wasRunning) EndAlarm();
            }
            if (_clock.Running) TickAlarm(Time.deltaTime);
            if (!_clock.Tick(Time.deltaTime)) return;
            EndAlarm();
            Expired?.Invoke();
            session?.ShowMessage("Hết giờ! Cảnh sát đã vây kín cầu tàu.");
            if (player != null) player.Capture();
        }
    }
}
