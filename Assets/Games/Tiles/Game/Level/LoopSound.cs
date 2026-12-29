using Gamebox.Core;
using UnityEngine;

namespace Gamebox.Tiles
{
    // A sound that goes on until it is not wanted any more: SoundPlayer has no loops.
    [RequireComponent(typeof(AudioSource))]
    public class LoopSound : MonoBehaviour
    {
        [SerializeField] AudioSource _source;
        [SerializeField, Min(0.01f)] float _fadeIn = 1, _fadeOut = 0.3f; // seconds

        Settings _settings;

        public bool Wanted { get; set; }

        public void Use(Settings settings)
        {
            _settings = settings;
            _source.volume = 0;
        }

        void OnDisable() => (Wanted, _source.volume) = (false, 0);

        void Update()
        {
            bool on = Wanted && _settings.Sound;
            float volume = Mathf.MoveTowards(_source.volume, on ? 1 : 0, Time.unscaledDeltaTime / (on ? _fadeIn : _fadeOut));
            if (volume != _source.volume) _source.volume = volume;
            if (on != _source.isPlaying && (on || volume <= 0)) { if (on) _source.Play(); else _source.Stop(); }
        }
    }
}
