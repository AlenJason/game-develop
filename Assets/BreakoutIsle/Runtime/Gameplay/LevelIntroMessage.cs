using System.Collections;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>Shows one HUD message shortly after the level loads, e.g. the cipher order in the sewer.</summary>
    public sealed class LevelIntroMessage : MonoBehaviour
    {
        [SerializeField] private LevelSession session;
        [SerializeField] private string message;
        [SerializeField, Min(0f)] private float delaySeconds = 0.6f;

        private IEnumerator Start()
        {
            if (session == null) session = FindAnyObjectByType<LevelSession>();
            yield return new WaitForSeconds(delaySeconds);
            if (session != null && !string.IsNullOrWhiteSpace(message)) session.ShowMessage(message);
        }
    }
}
