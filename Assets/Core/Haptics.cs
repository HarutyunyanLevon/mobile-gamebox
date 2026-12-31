using System;
using UnityEngine;

namespace Gamebox.Core
{
    public enum Haptic { Tick, Click, Heavy }

    public class Haptics
    {
        readonly Settings _settings;

        public event Action<Haptic> Played;

        public Haptics(Settings settings) => _settings = settings;

#if UNITY_ANDROID && !UNITY_EDITOR
        const int PredefinedSince = 29; // the Android version with VibrationEffect.createPredefined
        static readonly int[] Effects = { 2, 0, 5 }; // EFFECT_TICK, EFFECT_CLICK, EFFECT_HEAVY_CLICK

        const float Gap = 0.05f; // seconds: each one is a slow call into Java

        AndroidJavaObject _vibrator;
        AndroidJavaObject[] _effects;
        float _readyAt;

        public void Play(Haptic haptic)
        {
            if (!_settings.Haptics || Time.unscaledTime < _readyAt) return;
            _readyAt = Time.unscaledTime + Gap;
            Played?.Invoke(haptic);
            if (_effects == null) Load();
            if (_effects.Length > 0) _vibrator.Call("vibrate", _effects[(int)haptic]);
            else if (haptic == Haptic.Heavy) Handheld.Vibrate(); // old phones: only the strongest; this call also adds the permission
        }

        void Load()
        {
            _effects = new AndroidJavaObject[0];
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < PredefinedSince) return;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator")) return;
            using var effect = new AndroidJavaClass("android.os.VibrationEffect");
            _effects = Array.ConvertAll(Effects, id => effect.CallStatic<AndroidJavaObject>("createPredefined", id));
        }
#else
        // shortcut: silent on other platforms, iOS needs its own plugin when it comes
        public void Play(Haptic haptic) { if (_settings.Haptics) Played?.Invoke(haptic); }
#endif
    }
}
