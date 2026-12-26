using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.Core
{
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] int _voices = 12;
        [SerializeField] float _gap = 0.045f; // seconds before the same sound may play again
        [SerializeField] float _pitchSpread = 0.014f; // up or down, so that repeats do not sound mechanical

        readonly Dictionary<AudioClip, float> _readyAt = new();
        AudioSource[] _sources;
        Settings _settings;
        int _next;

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
        public void Play(AudioClip clip, float gap = 0)
        {
            float now = Time.unscaledTime;
            if (clip == null || !_settings.Sound || (_readyAt.TryGetValue(clip, out float ready) && now < ready)) return;
            _readyAt[clip] = now + Mathf.Max(gap, _gap);
            var source = _sources[_next++ % _voices];
            source.pitch = 1 + Random.Range(-_pitchSpread, _pitchSpread);
            source.clip = clip;
            source.Play();
        }
    }
}
