using UnityEngine;
using UnityEngine.UI;

namespace BreakoutIsle.Gameplay
{
    public sealed class StaminaHud : MonoBehaviour
    {
        [SerializeField] private Image meter;
        private static readonly Color Low = new Color(0.86f, 0.25f, 0.22f, 1f);
        private PlayerMotor _motor;
        private Color _normal;
        private bool _hasNormal;
        private void Awake() => _motor = GetComponent<PlayerMotor>();
        public void Bind(Image target, PlayerMotor motor) { meter = target; _motor = motor; }
        private void Update()
        {
            if (meter == null || _motor == null) return;
            var scale = meter.rectTransform.localScale;
            scale.x = Mathf.Clamp01(_motor.Stamina / 100f);
            meter.rectTransform.localScale = scale;
            if (!_hasNormal) { _normal = meter.color; _hasNormal = true; }
            meter.color = _motor.StaminaLow ? Low : _normal;
        }
    }
}
