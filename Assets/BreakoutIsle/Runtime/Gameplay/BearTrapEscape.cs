using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Mash-to-escape bar: every press adds a notch, letting go drains it.</summary>
    public sealed class EscapeMeter
    {
        public const float PerPress = 1f / 8f;
        public const float DrainPerSecond = 0.35f;

        public float Value { get; private set; }
        public bool IsFull => Value >= 1f;

        public void Reset() => Value = 0f;
        public void Press() => Value = Mathf.Min(1f, Value + PerPress);
        public void Tick(float deltaTime) { if (!IsFull) Value = Mathf.Max(0f, Value - DrainPerSecond * deltaTime); }
    }

    /// <summary>Holds Rook in a sprung bear trap: plays the 'trapped' struggle loop and shows an E key with a bar over
    /// his head. Mashing E fills the bar; once full it flashes and Rook pulls free. Added to the player on first use.</summary>
    [DisallowMultipleComponent]
    public sealed class BearTrapEscape : MonoBehaviour
    {
        public const string StruggleAction = "trapped";
        private const float FlashSeconds = 0.48f;
        private const float KeyPressSeconds = 0.09f;
        private const float PixelsPerUnit = 32f;
        // Layout in Rook pixels relative to his feet, matching the approved preview.
        private const float UiHeight = 48f, KeyX = -18f, BarX = 2.5f, BarWidth = 26f, BarHeight = 5f;

        private static readonly Color TrackColor = new Color32(18, 18, 18, 235);
        private static readonly Color FillColor = new Color32(120, 214, 110, 255);
        private static readonly Color HighlightColor = new Color32(190, 245, 170, 255);
        private static Sprite _white, _key, _keyPressed;

        private readonly EscapeMeter _meter = new EscapeMeter();
        private BearTrapHazard _trap;
        private PlayerInputReader _input;
        private PlayerMovementModifiers _movement;
        private PlayerActionAnimator _actions;
        private PlayerStealthState _stealth;
        private PlayerMotor _motor;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private GameObject _ui;
        private SpriteRenderer _keyRenderer, _fill, _highlight;
        private float _keyTimer, _flashTimer;

        public bool IsTrapped => _trap != null;
        public float Progress => _meter.Value;

        public static bool Holds(Component player)
        {
            var escape = player != null ? player.GetComponent<BearTrapEscape>() : null;
            return escape != null && escape.IsTrapped;
        }

        /// <summary>Checkpoint and scene resets: the trap's own world record restores its sprite.</summary>
        public static void ReleaseAll()
        {
            foreach (var escape in FindObjectsByType<BearTrapEscape>())
                if (escape != null) escape.Release(escaped: false);
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovementModifiers>();
            _actions = GetComponent<PlayerActionAnimator>();
            _stealth = GetComponent<PlayerStealthState>();
            _motor = GetComponent<PlayerMotor>();
            _body = GetComponent<Rigidbody2D>();
            _renderer = GetComponent<SpriteRenderer>();
            CreateWidgets();
        }

        private void OnEnable() { if (_input != null) _input.InteractPressed += OnPress; }

        private void OnDisable()
        {
            if (_input != null) _input.InteractPressed -= OnPress;
            Release(escaped: false);
        }

        public void Begin(BearTrapHazard trap)
        {
            if (trap == null || _trap != null) return;
            _trap = trap;
            _meter.Reset();
            _flashTimer = 0f;
            _keyTimer = 0f;
            Vector2 centre = trap.transform.position;
            if (_body != null)
            {
                _body.position = centre;
                _body.linearVelocity = Vector2.zero;
            }
            transform.position = centre;
            _motor?.ResetMovementOrigin(centre);
            _movement?.SetHeld(true);
            _actions?.PlayLoop(StruggleAction);
            _ui.SetActive(true);
            UpdateWidgets();
        }

        public void OnPress()
        {
            if (_trap == null || _flashTimer > 0f) return;
            _meter.Press();
            _keyTimer = KeyPressSeconds;
            if (_meter.IsFull) _flashTimer = FlashSeconds;
        }

        private void Update()
        {
            if (_trap == null) return;
            if (_stealth != null && _stealth.IsCaptured)
            {
                Release(escaped: false);
                return;
            }
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    Release(escaped: true);
                    return;
                }
            }
            else _meter.Tick(Time.deltaTime);
            _keyTimer -= Time.deltaTime;
            UpdateWidgets();
        }

        private void LateUpdate()
        {
            if (_trap != null && _renderer != null) _trap.DrawAbove(_renderer.sortingOrder);
        }

        private void Release(bool escaped)
        {
            if (_trap == null) return;
            var trap = _trap;
            _trap = null;
            trap.EndHold(escaped);
            _movement?.SetHeld(false);
            if (_actions != null && _actions.CurrentAction == StruggleAction) _actions.StopAction();
            if (_ui != null) _ui.SetActive(false);
        }

        private void CreateWidgets()
        {
            EnsureSprites();
            _ui = new GameObject("Trap Escape Bar");
            _ui.transform.SetParent(transform, false);
            _ui.transform.localPosition = new Vector3(0f, UiHeight / PixelsPerUnit, 0f);
            _keyRenderer = Part("E Key", _key, Color.white, 57, new Vector2(KeyX, 0f), Vector2.one);
            Part("Track", _white, TrackColor, 55, new Vector2(BarX, 0f), new Vector2(BarWidth + 2f, BarHeight + 2f) / PixelsPerUnit);
            _fill = Part("Fill", _white, FillColor, 56, new Vector2(BarX, 0f), Vector2.zero);
            _highlight = Part("Highlight", _white, HighlightColor, 57, new Vector2(BarX, 0f), Vector2.zero);
            _ui.SetActive(false);
        }

        private SpriteRenderer Part(string name, Sprite sprite, Color color, int order, Vector2 pixelOffset, Vector2 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_ui.transform, false);
            go.transform.localPosition = pixelOffset / PixelsPerUnit;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = order;
            return renderer;
        }

        private void UpdateWidgets()
        {
            var flashing = _flashTimer > 0f && Mathf.FloorToInt(_flashTimer / 0.08f) % 2 == 0;
            _keyRenderer.sprite = _keyTimer > 0f ? _keyPressed : _key;
            var width = BarWidth * _meter.Value;
            var left = BarX - BarWidth * 0.5f;
            _fill.color = flashing ? Color.white : FillColor;
            _fill.transform.localPosition = new Vector3(left + width * 0.5f, 0f, 0f) / PixelsPerUnit;
            _fill.transform.localScale = new Vector3(width, BarHeight, PixelsPerUnit) / PixelsPerUnit;
            _highlight.enabled = !flashing;
            _highlight.transform.localPosition = new Vector3(left + width * 0.5f, (BarHeight - 1f) * 0.5f, 0f) / PixelsPerUnit;
            _highlight.transform.localScale = new Vector3(width, 1f, PixelsPerUnit) / PixelsPerUnit;
        }

        private static void EnsureSprites()
        {
            if (_white == null)
            {
                var texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                _white = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            if (_key == null) _key = KeySprite(pressed: false);
            if (_keyPressed == null) _keyPressed = KeySprite(pressed: true);
        }

        /// <summary>9x10 key cap with an 'E'; pressed drops one pixel and lights up.</summary>
        private static Sprite KeySprite(bool pressed)
        {
            string[] glyph = { "###", "#..", "##.", "#..", "###" };
            var ink = new Color32(30, 30, 34, 255);
            var cap = pressed ? new Color32(250, 214, 92, 255) : new Color32(226, 226, 218, 255);
            var pixels = new Color32[9 * 10];
            void Put(int x, int top, Color32 c) => pixels[(9 - top) * 9 + x] = c;   // rows authored top-down
            var dy = pressed ? 1 : 0;
            for (var y = 1; y <= 9; y++) for (var x = 0; x < 9; x++) Put(x, y, new Color32(20, 20, 22, 255));
            for (var y = dy; y <= 7 + dy; y++)
            for (var x = 0; x < 9; x++)
                Put(x, y, x == 0 || x == 8 || y == dy || y == 7 + dy ? ink : cap);
            for (var r = 0; r < glyph.Length; r++)
            for (var c = 0; c < 3; c++)
                if (glyph[r][c] == '#') Put(3 + c, 1 + r + dy, ink);
            var texture = new Texture2D(9, 10) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 9, 10), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }
    }
}
