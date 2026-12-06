using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// Reserve guards who leave their post to check a firecracker: any firecracker going off outside
    /// <see cref="ignoredArea"/> (the place they guard) turns them off for the rest of the level. Saved with the
    /// checkpoint, so a reload after the bang keeps them gone (Docs/_specs/level09-houses.md, Lính dự bị).
    /// </summary>
    public sealed class FirecrackerCallOut : MonoBehaviour, IPersistedWorldState
    {
        [SerializeField] private string persistentId;
        [SerializeField] private GameObject[] reserves = Array.Empty<GameObject>();
        [SerializeField] private Rect ignoredArea;

        private bool _calledOut;

        public string PersistentId => persistentId;
        public bool CalledOut => _calledOut;

        /// <summary>Only a firecracker (the loudest landing) outside the guarded area calls the reserves out.</summary>
        public static bool Answers(Vector2 blast, float noiseRadius, Rect ignored) =>
            noiseRadius >= CrowdMotion.LureNoiseRadius && !ignored.Contains(blast);

        private void OnEnable() => NoiseSystem.ItemLanded += OnItemLanded;
        private void OnDisable() => NoiseSystem.ItemLanded -= OnItemLanded;

        private void OnItemLanded(Vector2 position, float radius)
        {
            if (!_calledOut && Answers(position, radius, ignoredArea)) Apply(true);
        }

        private void Apply(bool calledOut)
        {
            _calledOut = calledOut;
            foreach (var reserve in reserves)
                if (reserve != null) reserve.SetActive(!calledOut);
        }

        public WorldEntityRecord CaptureWorldState() => new WorldEntityRecord { stableId = persistentId, state = _calledOut ? "out" : "in" };

        public WorldEntityRecord CaptureBaselineWorldState() => new WorldEntityRecord { stableId = persistentId, state = "in" };

        public void RestoreWorldState(WorldEntityRecord record)
        {
            if (record == null || record.stableId != persistentId || (record.state != "in" && record.state != "out"))
                throw new ArgumentException("Call-out state does not match this stable ID.", nameof(record));
            Apply(record.state == "out");
        }
    }
}
