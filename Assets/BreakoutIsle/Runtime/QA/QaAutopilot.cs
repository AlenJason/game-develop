using System;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEngine;

namespace BreakoutIsle.QA
{
    /// <summary>
    /// Drives Rook through a scripted route using the same input path as a player (scripted move vector and
    /// interact presses). Used by PlayMode acceptance tests and to record demo videos. Movement follows A* paths on
    /// the guard navigation grid; "wait" steps hold position until patrols or searchlights move away.
    /// </summary>
    public sealed class QaAutopilot : MonoBehaviour
    {
        public abstract class Step
        {
            public string Label;
            internal float Elapsed;
            public virtual float Timeout => 30f;
            /// <summary>Returns true when the step is finished.</summary>
            internal abstract bool Tick(QaAutopilot pilot, float dt);
            internal virtual void Begin(QaAutopilot pilot) { }
        }

        private readonly List<Step> _steps = new List<Step>();
        private int _index;
        private PlayerInputReader _input;
        private float _trapMashTimer;
        private PlayerInteractor _interactor;
        private PlayerStealthState _stealth;
        private SupportItemController _support;
        private Rigidbody2D _body;
        private LevelSession _session;
        private readonly List<Vector2> _path = new List<Vector2>();
        private int _pathIndex;

        public bool Finished { get; private set; }
        public bool Failed { get; private set; }
        public string FailureReason { get; private set; }
        public string CurrentLabel => _index < _steps.Count ? _steps[_index].Label : "done";
        public int StepIndex => _index;
        public int StepCount => _steps.Count;
        public float SpeedOverride = 0f;
        public int MaxRetries = 0;
        public int Captures { get; private set; }
        private float _captureTimer = -1f;
        private string _restoredCheckpoint;
        private CheckpointSaveCoordinator _coordinator;

        private void HandleCapture()
        {
            if (_captureTimer < 0f)
            {
                _captureTimer = 2.2f; // let the caught animation and screen play out
                _input.SetScriptedInput(Vector2.zero);
                Debug.Log("[QaAutopilot] Captured during '" + CurrentLabel + "', retrying from checkpoint");
                return;
            }
            if ((_captureTimer -= Time.unscaledDeltaTime) > 0f) return;
            _captureTimer = -1f;
            Captures++;
            if (_coordinator == null) _coordinator = FindAnyObjectByType<CheckpointSaveCoordinator>();
            _restoredCheckpoint = null;
            if (_coordinator == null || !_coordinator.RetryFromCheckpoint())
            {
                Fail("Retry from checkpoint failed after capture in '" + CurrentLabel + "'");
                return;
            }
            var resume = 0;
            for (var i = 0; i < _steps.Count; i++)
                if (_steps[i] is Mark mark && mark.CheckpointId == _restoredCheckpoint) resume = i + 1;
            _index = Mathf.Min(resume, _steps.Count - 1);
            _evading = false;
            _safeTrail.Clear();
            _steps.Insert(_index, new Wait(1.3f * Captures, "chờ lệch nhịp sau khi bị bắt"));
            BeginCurrent();
        }

        private void OnRestored(string checkpointId) => _restoredCheckpoint = checkpointId;

        private void OnEnable()
        {
            if (_coordinator == null) _coordinator = FindAnyObjectByType<CheckpointSaveCoordinator>();
            if (_coordinator != null) _coordinator.CheckpointRestored += OnRestored;
        }
        public event Action<string> StepStarted;

        public static int PathMask => (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding")) |
                                      (1 << LayerMask.NameToLayer("World"));

        public static QaAutopilot Attach(GameObject player, IEnumerable<Step> steps)
        {
            var pilot = player.GetComponent<QaAutopilot>() ?? player.AddComponent<QaAutopilot>();
            pilot.Load(steps);
            return pilot;
        }

        public void Load(IEnumerable<Step> steps)
        {
            _steps.Clear();
            _steps.AddRange(steps);
            _index = 0;
            Finished = false;
            Failed = false;
            FailureReason = null;
            if (_steps.Count > 0) BeginCurrent();
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _interactor = GetComponent<PlayerInteractor>();
            _stealth = GetComponent<PlayerStealthState>();
            _support = GetComponent<SupportItemController>();
            _body = GetComponent<Rigidbody2D>();
            _session = FindAnyObjectByType<LevelSession>();
        }

        private void OnDisable()
        {
            if (_coordinator != null) _coordinator.CheckpointRestored -= OnRestored;
            if (_input != null) _input.ClearScriptedInput();
        }

        public static bool TraceEnabled = true;
        private float _traceTimer;

        private void Trace()
        {
            if (!TraceEnabled || (_traceTimer -= Time.deltaTime) > 0f) return;
            _traceTimer = 0.5f;
            var sb = new System.Text.StringBuilder("[QaTrace] t=").Append(Time.timeSinceLevelLoad.ToString("F1"))
                .Append(" step=").Append(CurrentLabel).Append(" p=").Append(Position.ToString("F1"));
            foreach (var g in FindObjectsByType<GuardBrain>())
                sb.Append(" | ").Append(g.name).Append(' ').Append(((Vector2)g.transform.position).ToString("F1"))
                  .Append(' ').Append(g.State).Append(" d=").Append(g.Detection.ToString("F2"));
            Debug.Log(sb.ToString());
        }

        // ---------------- reactive evasion: back off to the last unseen spot when a guard starts noticing us
        public bool EvasionEnabled = true;
        private readonly List<Vector2> _safeTrail = new List<Vector2>();
        private float _safeSampleTimer;
        private bool _evading;
        private float _calmFor;
        private float _evadeElapsed;
        private int _evadeStep = -1;
        private int _evadesThisStep;

        private bool AnyGuardNoticing(out GuardBrain noticing)
        {
            noticing = null;
            foreach (var g in FindObjectsByType<GuardBrain>())
                if (g.State != GuardState.Chase && g.Detection > 0.06f) { noticing = g; return true; }
            return false;
        }

        private bool UpdateEvasion()
        {
            if (!EvasionEnabled || _stealth == null || _stealth.IsHidden) return false;
            var noticed = AnyGuardNoticing(out var guard);
            if (!_evading)
            {
                if (_evadeStep != _index) { _evadeStep = _index; _evadesThisStep = 0; }
                if (noticed && _evadesThisStep >= 3) noticed = false; // keep going; a capture is handled by retry
                if (!noticed)
                {
                    if ((_safeSampleTimer -= Time.deltaTime) <= 0f)
                    {
                        _safeSampleTimer = 0.35f;
                        if (_safeTrail.Count == 0 || Vector2.Distance(_safeTrail[_safeTrail.Count - 1], Position) > 0.6f) _safeTrail.Add(Position);
                        if (_safeTrail.Count > 40) _safeTrail.RemoveAt(0);
                    }
                    return false;
                }
                _evading = true;
                _evadesThisStep++;
                _calmFor = 0f;
                _evadeElapsed = 0f;
                // Retreat to a remembered spot that is out of this guard's view.
                Vector2 retreat = Position - (Vector2)(guard.transform.position - transform.position).normalized * 2f;
                for (var i = _safeTrail.Count - 1; i >= 0; i--)
                    if (Vector2.Distance(_safeTrail[i], Position) > 1.5f) { retreat = _safeTrail[i]; break; }
                PlanPath(retreat);
                Debug.Log("[QaAutopilot] Noticed by " + guard.name + ", retreating to " + retreat.ToString("F1"));
                return true;
            }
            FollowPath(false, false, 0.3f);
            if ((_evadeElapsed += Time.deltaTime) > 8f)
            {
                _evading = false;
                if (_index < _steps.Count) BeginCurrent();
                return false;
            }
            var anyDetection = false;
            foreach (var g in FindObjectsByType<GuardBrain>())
                if (g.Detection > 0.01f || g.State == GuardState.Suspicious) { anyDetection = true; break; }
            _calmFor = anyDetection ? 0f : _calmFor + Time.deltaTime;
            if (_calmFor < 1.2f) return true;
            _evading = false;
            if (_index < _steps.Count) BeginCurrent();
            return false;
        }

        private void Update()
        {
            if (Finished || Failed || _steps.Count == 0) return;
            Trace();
            if (!(_stealth != null && _stealth.IsCaptured) && UpdateEvasion()) return;
            if (_stealth != null && _stealth.IsCaptured && Captures < MaxRetries)
            {
                HandleCapture();
                return;
            }
            if (_stealth != null && _stealth.IsCaptured)
            {
                var who = new System.Text.StringBuilder();
                foreach (var guard in FindObjectsByType<GuardBrain>())
                    if (guard.State != GuardState.Patrol)
                        who.Append(guard.name).Append('@').Append(((Vector2)guard.transform.position).ToString("F1")).Append(':').Append(guard.State).Append(' ');
                Fail("Captured during step '" + CurrentLabel + "' at " + Position.ToString("F1") + " by " + who);
                return;
            }
            if (BearTrapEscape.Holds(this))
            {
                // Caught in a bear trap: mash E at a human pace until free; the step clock waits.
                _trapMashTimer -= Time.deltaTime;
                if (_trapMashTimer <= 0f) { _input.PressScriptedInteract(); _trapMashTimer = 0.1f; }
                return;
            }
            var step = _steps[_index];
            step.Elapsed += Time.deltaTime;
            if (step.Tick(this, Time.deltaTime))
            {
                _input.SetScriptedInput(Vector2.zero);
                _index++;
                if (_index >= _steps.Count)
                {
                    Finished = true;
                    _input.ClearScriptedInput();
                    return;
                }
                BeginCurrent();
            }
            else if (step.Elapsed > step.Timeout)
                Fail("Timed out in step '" + step.Label + "' at " + Position + ", move=" + _input.Move + ", blocked=" + _input.GameplayBlocked +
                     ", waypoint=" + (_pathIndex < _path.Count ? _path[_pathIndex].ToString() : "none") + "/" + _path.Count +
                     ", prompt=" + (_interactor != null && _interactor.Current != null ? _interactor.Current.Prompt : "none") + ", nearby=" + DescribeNearby());
        }

        private void BeginCurrent()
        {
            var step = _steps[_index];
            step.Elapsed = 0f;
            step.Begin(this);
            StepStarted?.Invoke(step.Label);
        }

        private void Fail(string reason)
        {
            Failed = true;
            FailureReason = reason;
            if (_input != null) _input.ClearScriptedInput();
            Debug.LogError("[QaAutopilot] " + reason);
        }

        private string DescribeNearby()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in Physics2D.OverlapCircleAll(Position, 1.6f))
                sb.Append(c.name).Append('[').Append(LayerMask.LayerToName(c.gameObject.layer)).Append(c.isTrigger ? ",trig" : "").Append("] ");
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (b is IPlayerInteractable && Vector2.Distance(b.transform.position, Position) < 2.5f)
                    sb.Append("{").Append(b.name).Append(" active=").Append(b.isActiveAndEnabled).Append(" can=")
                      .Append(_interactor != null && ((IPlayerInteractable)b).CanInteract(_interactor)).Append(" hits=")
                      .Append(DescribeRay(b.transform.position)).Append("} ");
            return sb.ToString();
        }

        private string DescribeRay(Vector2 target)
        {
            var offset = target - (Vector2)transform.position;
            var sb = new System.Text.StringBuilder();
            foreach (var hit in Physics2D.RaycastAll(transform.position, offset.normalized, offset.magnitude))
                sb.Append(hit.collider.name).Append(hit.collider.isTrigger ? "(t)" : "").Append(',');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ movement support
        internal Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;

        internal bool PlanPath(Vector2 target)
        {
            _pathIndex = 0;
            if (!GuardPathfinding.FindPath(Position, target, PathMask & ~(1 << gameObject.layer), _path) || _path.Count == 0)
            {
                _path.Clear();
                _path.Add(target);
            }
            else _path[_path.Count - 1] = target;
            return true;
        }

        internal bool FollowPath(bool sneak, bool sprint, float arrive)
        {
            while (_pathIndex < _path.Count)
            {
                var waypoint = _path[_pathIndex];
                var delta = waypoint - Position;
                var tolerance = _pathIndex == _path.Count - 1 ? arrive : 0.28f;
                if (delta.magnitude <= tolerance)
                {
                    _pathIndex++;
                    continue;
                }
                _input.SetScriptedInput(delta.normalized, sprint, sneak);
                return false;
            }
            _input.SetScriptedInput(Vector2.zero);
            return true;
        }

        internal void Stop() => _input.SetScriptedInput(Vector2.zero);
        internal void Steer(Vector2 direction, bool sneak) => _input.SetScriptedInput(direction.normalized, false, sneak);
        internal float RemainingPathLength(Vector2 target)
        {
            if (_pathIndex >= _path.Count) return Vector2.Distance(Position, target);
            var length = Vector2.Distance(Position, _path[_pathIndex]);
            for (var i = _pathIndex; i < _path.Count - 1; i++) length += Vector2.Distance(_path[i], _path[i + 1]);
            return length;
        }

        internal Vector2 CurrentPathDirection()
        {
            if (_pathIndex >= _path.Count) return Vector2.zero;
            var d = _path[_pathIndex] - Position;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.zero;
        }
        internal void PressInteract() => _input.PressScriptedInteract();
        internal LevelSession Session => _session != null ? _session : _session = FindAnyObjectByType<LevelSession>();
        internal PlayerStealthState Stealth => _stealth;
        internal SupportItemController Support => _support;
        internal PlayerInteractor Interactor => _interactor;

        // ------------------------------------------------------------------ steps
        public sealed class Go : Step
        {
            private readonly Vector2 _target;
            private readonly bool _sneak;
            private readonly bool _sprint;
            private readonly float _arrive;
            private Vector2 _lastProgressPos;
            private float _stuck;
            public Go(Vector2 target, bool sneak = false, bool sprint = false, float arrive = 0.2f, string label = null)
            {
                _target = target; _sneak = sneak; _sprint = sprint; _arrive = arrive;
                Label = label ?? $"go {target}";
            }
            public override float Timeout => 60f;
            private float _bestDistance;
            internal override void Begin(QaAutopilot p) { p.PlanPath(_target); _lastProgressPos = p.Position; _stuck = 0f; _bestDistance = float.MaxValue; }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                if (p.FollowPath(_sneak, _sprint, _arrive)) return true;
                // Progress means getting closer to the goal (or along the path), not merely moving.
                var remaining = p.RemainingPathLength(_target);
                if (remaining < _bestDistance - 0.08f) { _bestDistance = remaining; _stuck = 0f; }
                else if ((_stuck += dt) > 0.5f && _stuck < 1.1f)
                {
                    // Slide off a corner the grid path cuts too close (the body is taller than a nav cell).
                    var dir = p.CurrentPathDirection();
                    var side = Mathf.Sin(Elapsed * 3f) > 0f ? 70f : -70f;
                    p.Steer(Quaternion.Euler(0f, 0f, side) * dir, _sneak);
                }
                else if (_stuck >= 1.1f)
                {
                    // Blocked right next to the goal (e.g. against the prop being used): close enough.
                    if (Vector2.Distance(p.Position, _target) < 0.9f) { p.Stop(); return true; }
                    p.PlanPath(_target);
                    _stuck = 0f;
                }
                return false;
            }
        }

        public sealed class Interact : Step
        {
            private readonly string _expectObjective;
            private float _retry;
            public Interact(string expectObjective = null, string label = null)
            {
                _expectObjective = expectObjective;
                Label = label ?? ("interact" + (expectObjective != null ? " -> " + expectObjective : ""));
            }
            public override float Timeout => 6f;
            internal override void Begin(QaAutopilot p) { p.Stop(); _retry = 0f; p.PressInteract(); }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                if (_expectObjective == null) return Elapsed > 0.35f;
                var progress = p.Session != null ? p.Session.Progress : null;
                if (progress != null && progress.IsCompleted(_expectObjective)) return Elapsed > 0.3f;
                if ((_retry += dt) > 0.8f) { _retry = 0f; p.PressInteract(); }
                return false;
            }
        }

        public sealed class Wait : Step
        {
            private readonly float _seconds;
            public Wait(float seconds, string label = null) { _seconds = seconds; Label = label ?? $"wait {seconds}s"; }
            public override float Timeout => _seconds + 5f;
            internal override void Begin(QaAutopilot p) => p.Stop();
            internal override bool Tick(QaAutopilot p, float dt) => Elapsed >= _seconds;
        }

        /// <summary>Holds position until no guard (or searchlight beam) is near a point and nobody is chasing.</summary>
        public sealed class WaitClear : Step
        {
            private readonly Vector2[] _points;
            private readonly float _radius;
            private readonly float _timeout;
            private float _clearFor;
            public WaitClear(Vector2 point, float radius, float timeout = 25f, string label = null)
                : this(new[] { point }, radius, timeout, label) { }
            public WaitClear(Vector2[] points, float radius, float timeout = 25f, string label = null)
            {
                _points = points; _radius = radius; _timeout = timeout;
                Label = label ?? $"wait clear {points[0]} r{radius}";
            }
            // Never fails: after the timeout the pilot takes its chance (a capture is then handled by checkpoint retry).
            public override float Timeout => _timeout + 5f;
            internal override void Begin(QaAutopilot p) { p.Stop(); _clearFor = 0f; }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                if (Elapsed >= _timeout) return true;
                var clear = true;
                foreach (var point in _points)
                    if (!IsClear(point)) { clear = false; break; }
                _clearFor = clear ? _clearFor + dt : 0f;
                return _clearFor >= 0.3f;
            }

            private bool IsClear(Vector2 _point)
            {
                var clear = true;
                foreach (var guard in FindObjectsByType<GuardBrain>())
                {
                    if (guard.State == GuardState.Chase || guard.State == GuardState.Search) { clear = false; break; }
                    if ((guard.State == GuardState.Suspicious || guard.State == GuardState.Alert || guard.Detection > 0.05f) &&
                        Vector2.Distance(guard.transform.position, _point) < _radius * 1.7f) { clear = false; break; }
                    var toPoint = _point - (Vector2)guard.transform.position;
                    var distance = toPoint.magnitude;
                    var angle = Vector2.Angle(guard.PredictedHeading, toPoint);
                    // Guards heading toward the point are threats from further out; close guards walking away are not.
                    if (distance < _radius * 1.7f && angle < 70f) { clear = false; break; }
                    if (distance >= _radius) continue;
                    var facingAway = distance > 4f && angle > 100f; // beyond walking-noise radius
                    if (!facingAway) { clear = false; break; }
                }
                if (clear)
                    foreach (var cam in FindObjectsByType<SecurityCamera>())
                        if (cam.isActiveAndEnabled && cam.IsPowered &&
                            SecurityCamera.IsWithinView(cam.transform.position, cam.ForwardDirection, _point, cam.DetectionRange + 1f, cam.FieldOfViewDegrees + 50f))
                        { clear = false; break; }
                if (clear)
                    foreach (var light in FindObjectsByType<SweepingSpotlight>())
                        if (light.enabled && light.IsPowered && Vector2.Distance(light.BeamPosition, _point) < _radius * 0.6f + light.Radius) { clear = false; break; }
                return clear;
            }
        }

        /// <summary>Waits for an authored timing condition, e.g. a specific guard reaching the far side of its loop.</summary>
        public sealed class WaitFor : Step
        {
            private readonly Func<bool> _condition;
            private readonly float _timeout;
            public WaitFor(Func<bool> condition, string label, float timeout = 30f) { _condition = condition; _timeout = timeout; Label = label; }
            public override float Timeout => _timeout + 5f;
            internal override void Begin(QaAutopilot p) => p.Stop();
            internal override bool Tick(QaAutopilot p, float dt) => Elapsed >= _timeout || _condition();
        }

        public static GuardBrain FindGuard(string name)
        {
            foreach (var g in FindObjectsByType<GuardBrain>())
                if (g.name == name) return g;
            return null;
        }

        public sealed class WaitObjective : Step
        {
            private readonly string _id;
            public WaitObjective(string id, string label = null) { _id = id; Label = label ?? "wait objective " + id; }
            internal override bool Tick(QaAutopilot p, float dt) => p.Session != null && p.Session.Progress != null && p.Session.Progress.IsCompleted(_id);
        }

        public sealed class Throw : Step
        {
            private readonly Vector2 _target;
            private readonly int _slot;
            public Throw(int slot, Vector2 target, string label = null) { _slot = slot; _target = target; Label = label ?? $"throw slot {slot} at {target}"; }
            public override float Timeout => 3f;
            internal override void Begin(QaAutopilot p) { p.Stop(); }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                if (Elapsed < 0.2f) return false;
                p.Support?.TryScriptedThrow(_slot, _target);
                return true;
            }
        }

        /// <summary>Marks the point in the route reached once a checkpoint is saved; retries resume after it.</summary>
        public sealed class Mark : Step
        {
            public readonly string CheckpointId;
            public Mark(string checkpointId) { CheckpointId = checkpointId; Label = "checkpoint " + checkpointId; }
            internal override bool Tick(QaAutopilot p, float dt) => true;
        }

        public sealed class Do : Step
        {
            private readonly Action<QaAutopilot> _action;
            public Do(Action<QaAutopilot> action, string label) { _action = action; Label = label; }
            internal override bool Tick(QaAutopilot p, float dt) { _action(p); return true; }
        }
    }
}
