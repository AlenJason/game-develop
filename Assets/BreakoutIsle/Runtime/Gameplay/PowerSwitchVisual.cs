using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public sealed class PowerSwitchVisual : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite poweredSprite;
        [SerializeField] private Sprite unpoweredSprite;
        [SerializeField] private Sprite transitionEarly;
        [SerializeField] private Sprite transitionLate;

        private Coroutine _transition;

        public bool IsPowered { get; private set; }

        public void SetPowered(bool powered) => SetPowered(powered, animate: false);

        internal void SetPowered(bool powered, bool animate)
        {
            var changed = IsPowered != powered;
            IsPowered = powered;
            StopTransition();
            if (spriteRenderer == null) return;
            if (animate && changed && isActiveAndEnabled && Application.isPlaying &&
                transitionEarly != null && transitionLate != null)
                _transition = StartCoroutine(PlayTransition(powered));
            else ApplyFinalFrame();
        }

        private IEnumerator PlayTransition(bool towardPowered)
        {
            var step = new WaitForSeconds(0.1f);
            yield return step;
            spriteRenderer.sprite = towardPowered ? transitionLate : transitionEarly;
            yield return step;
            spriteRenderer.sprite = towardPowered ? transitionEarly : transitionLate;
            yield return step;
            ApplyFinalFrame();
            _transition = null;
        }

        private void OnDisable()
        {
            StopTransition();
            ApplyFinalFrame();
        }

        private void StopTransition()
        {
            if (_transition == null) return;
            StopCoroutine(_transition);
            _transition = null;
        }

        private void ApplyFinalFrame()
        {
            if (spriteRenderer != null) spriteRenderer.sprite = IsPowered ? poweredSprite : unpoweredSprite;
        }
    }
}
