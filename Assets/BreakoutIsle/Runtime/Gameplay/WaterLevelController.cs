using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Swamp dam: while the dam is "powered" (gate open, water high) deep water blocks the path; lowering the gate
    /// swaps in the drained swamp bed, revealing the walkway and the sunken chest.
    /// </summary>
    public sealed class WaterLevelController : MonoBehaviour, IPowerConsumer
    {
        [SerializeField] private GameObject[] highWater = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] lowWater = System.Array.Empty<GameObject>();

        public bool IsPowered { get; private set; } = true;

        public void SetPowered(bool powered)
        {
            IsPowered = powered;
            foreach (var go in highWater) if (go != null) go.SetActive(powered);
            foreach (var go in lowWater) if (go != null) go.SetActive(!powered);
        }
    }
}
