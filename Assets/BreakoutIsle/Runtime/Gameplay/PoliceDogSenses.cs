using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Roam = the original nose-driven behaviour (patrol or follow scent); Chase = running at Rook on sight;
    /// Bite = standing over Rook after a bite.</summary>
    public enum DogState
    {
        Roam,
        Chase,
        Bite
    }

    /// <summary>Scene-free rules for the police dog's eyes, bite and state changes (unit-tested in EditMode).</summary>
    public static class PoliceDogSenses
    {
        /// <summary>Sight cone check. In a dark zone the dog, like a guard, only notices Rook from very close.</summary>
        public static bool CanSee(Vector2 dog, Vector2 facing, Vector2 rook, float range, float angle,
            bool rookHidden, bool rookInDark, bool lineBlocked)
        {
            if (rookHidden || lineBlocked) return false;
            var offset = rook - dog;
            var distance = offset.magnitude;
            var reach = rookInDark ? Mathf.Min(range, GuardDetectionMath.DarkZoneSightRange) : range;
            return distance > 0.001f && distance <= reach && Vector2.Angle(facing, offset) <= angle * 0.5f;
        }

        public static bool ShouldBite(float distance, float biteRange, bool rookHidden, bool rookCaptured, float now, float nextBiteAt) =>
            !rookHidden && !rookCaptured && distance <= biteRange && now >= nextBiteAt;

        /// <param name="lostSightFor">Seconds since the dog last saw Rook (0 while it sees him).</param>
        /// <param name="canBite">Result of <see cref="ShouldBite"/> this frame.</param>
        /// <param name="biteOver">The post-bite stand has run out.</param>
        public static DogState NextState(DogState current, bool seesRook, float lostSightFor, float loseSightSeconds,
            bool canBite, bool biteOver)
        {
            switch (current)
            {
                case DogState.Bite:
                    if (!biteOver) return DogState.Bite;
                    return seesRook ? DogState.Chase : DogState.Roam;
                case DogState.Chase:
                    if (canBite) return DogState.Bite;
                    if (seesRook) return DogState.Chase;
                    return lostSightFor >= loseSightSeconds ? DogState.Roam : DogState.Chase;
                default:
                    return seesRook ? DogState.Chase : DogState.Roam;
            }
        }
    }
}
