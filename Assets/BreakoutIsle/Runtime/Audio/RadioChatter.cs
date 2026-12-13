using BreakoutIsle.Gameplay;
using UnityEngine;

namespace BreakoutIsle.Audio
{
    /// <summary>Looping radio static that grows louder as Rook gets closer (2D distance, so the camera's z doesn't matter)
    /// and follows the master volume and mute settings.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class RadioChatter : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.45f;
        [SerializeField, Min(0f)] private float fullVolumeRadius = 1.5f;
        [SerializeField, Min(0.1f)] private float silentRadius = 7f;

        private AudioSource _source;
        private Transform _listener;

        public static float Falloff(float distance, float fullRadius, float silentRadius) =>
            1f - Mathf.Clamp01((distance - fullRadius) / Mathf.Max(0.01f, silentRadius - fullRadius));

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = clip;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
        }

        private void OnEnable()
        {
            if (_source.clip == null) return;
            _source.time = Random.Range(0f, _source.clip.length);   // two radios never crackle in step
            _source.Play();
        }

        private void Update()
        {
            if (_listener == null)
            {
                var player = FindAnyObjectByType<PlayerMotor>();
                if (player == null) return;
                _listener = player.transform;
            }
            var master = AudioService.Instance != null ? AudioService.Instance.EffectiveVolume : 1f;
            var distance = Vector2.Distance(transform.position, _listener.position);
            _source.volume = volume * master * Falloff(distance, fullVolumeRadius, silentRadius);
        }
    }
}
