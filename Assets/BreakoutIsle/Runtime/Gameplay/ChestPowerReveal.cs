using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Shows an authored chest visual/interaction root while its linked power is off.</summary>
    public sealed class ChestPowerReveal : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private GameObject[] objectsRevealedWhenUnpowered;
        [SerializeField] private GameObject[] objectsHiddenWhenUnpowered;
        [SerializeField] private GameObject revealIndicator;

        public bool IsPowered { get; private set; }

        public void SetPowered(bool powered)
        {
            IsPowered = powered;
            SetVisible(objectsRevealedWhenUnpowered, !powered);
            SetVisible(objectsHiddenWhenUnpowered, powered);
            if (revealIndicator != null) revealIndicator.SetActive(!powered);
        }

        private static void SetVisible(GameObject[] targets, bool visible)
        {
            if (targets == null) return;
            foreach (var target in targets)
                if (target != null) target.SetActive(visible);
        }
    }
}
