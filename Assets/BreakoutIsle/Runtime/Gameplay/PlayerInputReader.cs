using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BreakoutIsle.Gameplay
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _sprint;
        private InputAction _sneak;
        private InputAction _interact;
        private InputAction _throw;
        private InputAction _cancelThrow;
        private InputAction _pause;
        private InputAction _objectives;
        private InputAction[] _slots;
        private Action<InputAction.CallbackContext>[] _slotCallbacks;
        private bool _throwStartedOverUi;
        private bool _gameplayBlocked;
        private bool _ignoreGameplayUntilNeutral;

        private bool _scripted;
        private Vector2 _scriptedMove;
        private bool _scriptedSprint;
        private bool _scriptedSneak;
        private bool _sneakToggled;   // Ctrl toggles sneaking on/off (no longer held)

        private bool GameplayInputBlocked => _gameplayBlocked || (_ignoreGameplayUntilNeutral && !_scripted);
        public bool IsScripted => _scripted;
        public Vector2 Move => GameplayInputBlocked ? Vector2.zero : _scripted ? _scriptedMove : _move == null ? Vector2.zero : _move.ReadValue<Vector2>();
        public bool SprintHeld => !GameplayInputBlocked && (_scripted ? _scriptedSprint : _sprint != null && _sprint.IsPressed());
        public bool SneakHeld => !GameplayInputBlocked && (_scripted ? _scriptedSneak : _sneakToggled);

        /// <summary>QA autopilot and automated tests drive the player through this instead of devices.</summary>
        public void SetScriptedInput(Vector2 move, bool sprint = false, bool sneak = false)
        {
            _scripted = true;
            _scriptedMove = Vector2.ClampMagnitude(move, 1f);
            _scriptedSprint = sprint;
            _scriptedSneak = sneak;
        }

        public void ClearScriptedInput()
        {
            _scripted = false;
            _scriptedMove = Vector2.zero;
            _scriptedSprint = false;
            _scriptedSneak = false;
        }

        public void PressScriptedInteract()
        {
            if (!GameplayInputBlocked) InteractPressed?.Invoke();
        }

        public event Action InteractPressed;
        public event Action ThrowPressed;
        public event Action ThrowReleased;
        public event Action ThrowCancelPressed;
        public event Action PausePressed;
        public event Action ObjectivesPressed;
        public event Action<int> SlotSelected;

        private void Awake() => Setup();

        private void Setup()
        {
            if (inputActions == null)
            {
                Debug.LogError("PlayerInputReader needs the project's InputActionAsset assigned.", this);
                enabled = false;
                return;
            }

            _map = inputActions.FindActionMap(actionMapName, throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _sprint = _map.FindAction("Sprint", throwIfNotFound: true);
            _sneak = _map.FindAction("Sneak", throwIfNotFound: true);
            _interact = _map.FindAction("Interact", throwIfNotFound: true);
            _throw = _map.FindAction("Throw", throwIfNotFound: true);
            _cancelThrow = _map.FindAction("CancelThrow", throwIfNotFound: true);
            _pause = _map.FindAction("Pause", throwIfNotFound: true);
            _objectives = _map.FindAction("Objectives", throwIfNotFound: true);
            _slots = new[]
            {
                _map.FindAction("SelectSlot1", throwIfNotFound: true),
                _map.FindAction("SelectSlot2", throwIfNotFound: true),
                _map.FindAction("SelectSlot3", throwIfNotFound: true)
            };
            _slotCallbacks = new Action<InputAction.CallbackContext>[_slots.Length];
            for (var i = 0; i < _slotCallbacks.Length; i++)
            {
                var selectedSlot = i + 1;
                _slotCallbacks[i] = _ => { if (!GameplayInputBlocked) SlotSelected?.Invoke(selectedSlot); };
            }
        }

        private void OnEnable()
        {
            // A script reload during Play keeps the serializable InputActionMap but drops the callback arrays.
            if (_map == null || _slotCallbacks == null) Setup();
            if (_map == null)
                return;

            _interact.performed += OnInteract;
            _sneak.performed += OnSneak;
            _sprint.started += OnSprintStarted;
            _throw.started += OnThrowStarted;
            _throw.canceled += OnThrowCanceled;
            _cancelThrow.performed += OnCancelThrow;
            _pause.performed += OnPause;
            _objectives.performed += OnObjectives;
            for (var i = 0; i < _slots.Length; i++)
                _slots[i].performed += _slotCallbacks[i];
            _map.Enable();
        }

        private void Update()
        {
            if (_ignoreGameplayUntilNeutral && GameplayControlsAreReleased())
                _ignoreGameplayUntilNeutral = false;
        }

        private void OnDisable()
        {
            if (_map == null)
                return;

            _interact.performed -= OnInteract;
            _sneak.performed -= OnSneak;
            _sprint.started -= OnSprintStarted;
            _throw.started -= OnThrowStarted;
            _throw.canceled -= OnThrowCanceled;
            _cancelThrow.performed -= OnCancelThrow;
            _pause.performed -= OnPause;
            _objectives.performed -= OnObjectives;
            for (var i = 0; i < _slots.Length; i++)
                _slots[i].performed -= _slotCallbacks[i];
            _map.Disable();
        }

        public bool GameplayBlocked => _gameplayBlocked;
        /// <summary>Increments on every block change so a temporary owner can tell whether another modal took over.</summary>
        public int GameplayBlockRevision { get; private set; }

        public void SetGameplayBlocked(bool blocked)
        {
            _gameplayBlocked = blocked;
            GameplayBlockRevision++;
        }
        public void ResetGameplayInputUntilNeutral()
        {
            _ignoreGameplayUntilNeutral = true;
            _throwStartedOverUi = true;
        }

        private void OnInteract(InputAction.CallbackContext _) { if (!GameplayInputBlocked) InteractPressed?.Invoke(); }
        private void OnSneak(InputAction.CallbackContext _) { if (!GameplayInputBlocked) _sneakToggled = NextSneak(_sneakToggled, sneakPressed: true, sprintPressed: false); }
        private void OnSprintStarted(InputAction.CallbackContext _) { if (!GameplayInputBlocked) _sneakToggled = NextSneak(_sneakToggled, sneakPressed: false, sprintPressed: true); }

        /// <summary>Ctrl toggles sneaking; Shift while sneaking breaks into a run, and letting go walks normally (sneak stays
        /// off until Ctrl again).</summary>
        public static bool NextSneak(bool sneaking, bool sneakPressed, bool sprintPressed) =>
            !sprintPressed && (sneakPressed ? !sneaking : sneaking);
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnCancelThrow(InputAction.CallbackContext _) => ThrowCancelPressed?.Invoke();
        private void OnObjectives(InputAction.CallbackContext _) => ObjectivesPressed?.Invoke();

        private void OnThrowStarted(InputAction.CallbackContext _)
        {
            _throwStartedOverUi = GameplayInputBlocked || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            if (!_throwStartedOverUi)
                ThrowPressed?.Invoke();
        }

        private void OnThrowCanceled(InputAction.CallbackContext _)
        {
            if (!_throwStartedOverUi && !GameplayInputBlocked)
                ThrowReleased?.Invoke();
            _throwStartedOverUi = false;
        }

        private bool GameplayControlsAreReleased()
        {
            if (_move == null || _sprint == null || _sneak == null || _interact == null || _throw == null || _slots == null)
                return true;
            if (_move.ReadValue<Vector2>().sqrMagnitude > 0.001f || _sprint.IsPressed() || _sneak.IsPressed() ||
                _interact.IsPressed() || _throw.IsPressed()) return false;
            foreach (var slot in _slots)
                if (slot.IsPressed()) return false;
            return true;
        }
    }
}
