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
            if (_input != null) _input.ClearScriptedInput();
        }

        private void Update()
        {
            if (Finished || Failed || _steps.Count == 0) return;
            if (_stealth != null && _stealth.IsCaptured)
            {
                var who = new System.Text.StringBuilder();
                foreach (var guard in FindObjectsByType<GuardBrain>())
                    if (guard.State != GuardState.Patrol)
                        who.Append(guard.name).Append('@').Append(((Vector2)guard.transform.position).ToString("F1")).Append(':').Append(guard.State).Append(' ');
                Fail("Captured during step '" + CurrentLabel + "' at " + Position.ToString("F1") + " by " + who);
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
            internal override void Begin(QaAutopilot p) { p.PlanPath(_target); _lastProgressPos = p.Position; _stuck = 0f; }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                if (p.FollowPath(_sneak, _sprint, _arrive)) return true;
                if ((p.Position - _lastProgressPos).sqrMagnitude > 0.01f) { _lastProgressPos = p.Position; _stuck = 0f; }
                else if ((_stuck += dt) > 1.2f)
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
            public WaitClear(Vector2 point, float radius, float timeout = 40f, string label = null)
                : this(new[] { point }, radius, timeout, label) { }
            public WaitClear(Vector2[] points, float radius, float timeout = 40f, string label = null)
            {
                _points = points; _radius = radius; _timeout = timeout;
                Label = label ?? $"wait clear {points[0]} r{radius}";
            }
            public override float Timeout => _timeout;
            internal override void Begin(QaAutopilot p) { p.Stop(); _clearFor = 0f; }
            internal override bool Tick(QaAutopilot p, float dt)
            {
                var clear = true;
                foreach (var point in _points)
                    if (!IsClear(point)) { clear = false; break; }
                _clearFor = clear ? _clearFor + dt : 0f;
                return _clearFor >= 0.25f;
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
                    var angle = Vector2.Angle(guard.Forward, toPoint);
                    // Guards heading toward the point are threats from further out; close guards walking away are not.
                    if (distance < _radius * 1.7f && angle < 70f) { clear = false; break; }
                    if (distance >= _radius) continue;
                    var facingAway = distance > 4f && angle > 100f; // beyond walking-noise radius
                    if (!facingAway) { clear = false; break; }
                }
                if (clear)
                    foreach (var light in FindObjectsByType<SweepingSpotlight>())
                        if (light.enabled && light.IsPowered && Vector2.Distance(light.BeamPosition, _point) < _radius * 0.6f + light.Radius) { clear = false; break; }
                return clear;
            }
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

        public sealed class Do : Step
        {
            private readonly Action<QaAutopilot> _action;
            public Do(Action<QaAutopilot> action, string label) { _action = action; Label = label; }
            internal override bool Tick(QaAutopilot p, float dt) { _action(p); return true; }
        }
    }
}
