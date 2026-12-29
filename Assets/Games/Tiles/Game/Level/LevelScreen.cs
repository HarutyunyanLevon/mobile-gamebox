using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Shake, freeze, wave and vibration of a moment, by its strength. The strongest one of several has the shake and the freeze.
    public class LevelScreen
    {
        readonly ScreenAsset _look;
        readonly Haptics _haptics;
        readonly Settings _settings;
        int _shaking, _frozenBy;
        float _time, _shakeAge = 99, _freeze, _sinceFreeze = 99;

        public LevelScreen(ScreenAsset look, Haptics haptics, Settings settings) => (_look, _haptics, _settings) = (look, haptics, settings);

        public bool IsReduced => _settings.ReduceMotion;
        public float Light => IsReduced ? _look.ReducedLight : 1;
        public Vector2 Shift { get; private set; } // units
        public float Roll { get; private set; } // degrees

        public void Clear() => (_shakeAge, _freeze, _sinceFreeze, Shift, Roll) = (99, 0, 99, Vector2.zero, 0);

        // Takes the player's time and gives back what of it is left for the game: a freeze keeps its part, while the shake goes on.
        public float Pass(float dt)
        {
            (_time, _shakeAge, _sinceFreeze) = (_time + dt, _shakeAge + dt, _sinceFreeze + dt);
            var shake = _look.Of(_shaking);
            float left = _shakeAge < shake.ShakeTime ? _look.ShakeFade.Evaluate(_shakeAge / shake.ShakeTime) : 0;
            Shift = left > 0 ? new Vector2(Noise(0), Noise(10)) * (shake.Shake * left) : Vector2.zero;
            Roll = left > 0 ? Noise(20) * shake.Roll * left : 0;
            float frozen = Mathf.Min(_freeze, dt);
            _freeze -= frozen;
            return dt - frozen;
        }

        // -1 to 1
        float Noise(float line) => Mathf.Clamp((Mathf.PerlinNoise(_time * _look.ShakeSpeed, line + 0.5f) - 0.5f) * _look.ShakeSharpness, -1, 1);

        public void Hit(int strength, Vector3 world)
        {
            var hit = _look.Of(strength);
            if (hit.Buzz != ScreenAsset.Buzz.None) _haptics.Play((Haptic)(hit.Buzz - 1));
            if (IsReduced) return;
            if (hit.ShakeTime > 0 && (strength >= _shaking || _shakeAge >= _look.Of(_shaking).ShakeTime)) (_shaking, _shakeAge) = (strength, 0);
            if (_sinceFreeze <= _look.FreezeRest && strength <= _frozenBy) return;
            if (hit.Freeze > 0) (_freeze, _sinceFreeze, _frozenBy) = (Mathf.Max(_freeze, _look.FreezeOf(strength)), 0, strength);
            if (hit.Wave > 0) ShockWaves.Add(world, _look.Wave, hit.Wave);
        }
    }
}
