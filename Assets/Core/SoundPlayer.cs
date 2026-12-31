using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.Core
{
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] int _voices = 20;
        [SerializeField] float _gap = 0.045f; // seconds before the same sound may play again
        [SerializeField] float _pitchSpread = 0.014f; // up or down, so that repeats do not sound mechanical

        readonly Dictionary<AudioClip, float> _readyAt = new();
        AudioSource[] _sources;
        Settings _settings;
        int _next;

        public event Action<AudioClip> Played;

        public void Use(Settings settings)
        {
            _settings = settings;
            _sources = new AudioSource[_voices];
            for (int i = 0; i < _voices; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
        }

        // gap = seconds before this sound may play again, 0 = the usual.
        public void Play(AudioClip clip, float gap = 0, float volume = 1, float pitch = 1)
        {
            float now = Time.unscaledTime;
            if (clip == null || !_settings.Sound || (_readyAt.TryGetValue(clip, out float ready) && now < ready)) return;
            _readyAt[clip] = now + (gap > 0 ? gap : _gap);
            var source = Free();
            source.pitch = pitch + UnityEngine.Random.Range(-_pitchSpread, _pitchSpread);
            source.volume = volume;
            source.clip = clip;
            source.Play();
            Played?.Invoke(clip);
        }

        // A silent voice, or else the next one in turn: many small sounds must not cut off a big one.
        AudioSource Free()
        {
            for (int i = 0; i < _voices; i++)
                if (!_sources[++_next % _voices].isPlaying) return _sources[_next % _voices];
            return _sources[++_next % _voices];
        }
    }
}
