using BreakoutIsle.Gameplay;
using UnityEngine;

namespace BreakoutIsle.QA
{
    /// <summary>Test-only: switches off every threat so a run validates the objective chain and level wiring alone.</summary>
    public static class QaGhostMode
    {
        public static void Apply()
        {
            foreach (var guard in Object.FindObjectsByType<GuardBrain>()) guard.gameObject.SetActive(false);
            foreach (var dog in Object.FindObjectsByType<PoliceDogBrain>()) dog.gameObject.SetActive(false);
            foreach (var cam in Object.FindObjectsByType<SecurityCamera>()) cam.enabled = false;
            foreach (var spot in Object.FindObjectsByType<SweepingSpotlight>()) spot.enabled = false;
        }
    }
}
