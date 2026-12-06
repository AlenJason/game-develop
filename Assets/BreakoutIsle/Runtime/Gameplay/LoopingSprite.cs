using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Loops a sprite through its frames forever (ambient decoration such as running water).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class LoopingSprite : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(1)] private int framesPerSecond = 6;
        private SpriteRenderer _renderer;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            _renderer.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length];
        }
    }
}
