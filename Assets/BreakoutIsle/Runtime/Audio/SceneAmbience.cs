using UnityEngine;

namespace BreakoutIsle.Audio
{
    /// <summary>Switches the persistent audio service to this scene's ambience loop and music on load.</summary>
    public sealed class SceneAmbience : MonoBehaviour
    {
        [SerializeField] private string ambienceEventId = "ambience.prison";
        [SerializeField] private string musicEventId = "music.stealth";

        private void Start()
        {
            var service = AudioService.Instance;
            if (service == null) return;
            if (!string.IsNullOrWhiteSpace(ambienceEventId)) service.PlayLoop(ambienceEventId, true);
            if (!string.IsNullOrWhiteSpace(musicEventId)) service.CrossfadeMusic(musicEventId);
        }
    }
}
