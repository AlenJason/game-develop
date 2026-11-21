using System;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public enum SupportNoisePolicy
    {
        None,
        NearestGuard,
        AllGuards
    }

    [Serializable]
    public sealed class SupportItemProfile
    {
        public string itemId;
        public Sprite projectileSprite;
        public SupportNoisePolicy noisePolicy;
        [Min(0f)] public float noiseRadius;
        [Min(0f)] public float fuseSeconds;
        public bool attractsDogs;
        /// <summary>AudioService event played where the item lands or goes off (the firecracker's bang).</summary>
        public string landingSound;
        /// <summary>Frames played on the landing spot once the fuse is out (the firecracker's burst); empty = none.</summary>
        public Sprite[] burstFrames;
    }
}
