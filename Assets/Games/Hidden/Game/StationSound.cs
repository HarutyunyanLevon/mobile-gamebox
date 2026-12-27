using Gamebox.Core;
using UnityEngine;

namespace Gamebox.Hidden
{
    // The quiet sound of the station, by day or in the evening. SoundPlayer has no loops, so it has a source of its own.
    [RequireComponent(typeof(AudioSource))]
    public class StationSound : MonoBehaviour
    {
        [SerializeField] float _fade = 1; // seconds

        AudioSource _source;
        Settings _settings;
        AudioClip _wanted;

        public void Use(Settings settings)
        {
            (_settings, _source) = (settings, GetComponent<AudioSource>());
            (_source.loop, _source.volume) = (true, 0);
        }

        public void Play(AudioClip clip) => _wanted = clip; // null = none

        void Update()
        {
            if (_settings == null) return;
            var clip = _settings.Sound ? _wanted : null;
            bool right = clip != null && _source.clip == clip;
            float volume = Mathf.MoveTowards(_source.volume, right ? 1 : 0, Time.unscaledDeltaTime / _fade);
            if (volume != _source.volume) _source.volume = volume;
            if (right && !_source.isPlaying) _source.Play();
            if (right || _source.volume > 0) return;
            if (_source.isPlaying) _source.Stop();
            if (clip != null) _source.clip = clip;
        }
    }
}
