using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What a hit does to the whole screen, by its strength: shake, freeze, wave, flash and vibration. All values are in the Screen asset.
    public class ScreenEffects
    {
        struct Shake { public float Size, Roll, Time, Age; }

        readonly BoardFx _fx;
        readonly Haptics _haptics;
        readonly Settings _settings;
        readonly Shake[] _shakes = new Shake[8]; // the oldest makes room for a new one
        int _next, _frozenBy;
        float _time, _freeze, _sinceFreeze = 99, _hurry;

        public ScreenEffects(BoardFx fx, Haptics haptics, Settings settings) => (_fx, _haptics, _settings) = (fx, haptics, settings);

        ScreenAsset Look => _fx.Game.Screen;
        public float Push => _settings.ReduceMotion ? Look.ReducedPush : 1;
        public float Light => _settings.ReduceMotion ? Look.ReducedLight : 1; // of flashes and rings as large as the board

        // How the board is moved now, in cells and degrees.
        public Vector2 Shift { get; private set; }
        public float Roll { get; private set; }

        // Takes the player's time and gives back what of it is left for the game: a freeze keeps its part, while the shake goes on.
        public float Pass(float dt)
        {
            _time += dt;
            _sinceFreeze += dt;
            float size = 0, roll = 0;
            for (int i = 0; i < _shakes.Length; i++)
            {
                ref var s = ref _shakes[i];
                if (s.Time <= 0 || (s.Age += dt) >= s.Time) { s.Time = 0; continue; }
                float left = Look.ShakeFade.Evaluate(s.Age / s.Time);
                (size, roll) = (size + s.Size * left, roll + s.Roll * left);
            }
            (size, roll) = (Mathf.Min(size, Look.MostShake), Mathf.Min(roll, Look.MostRoll));
            Shift = size > 0 ? new Vector2(Noise(0), Noise(10)) * size : Vector2.zero;
            Roll = roll > 0 ? Noise(20) * roll : 0;

            float frozen = Mathf.Min(_freeze, dt);
            _freeze -= frozen;
            return dt - frozen;
        }

        // -1 to 1
        float Noise(float line) => Mathf.Clamp((Mathf.PerlinNoise(_time * Look.ShakeSpeed, line + 0.5f) - 0.5f) * Look.ShakeSharpness, -1, 1);

        public void Hit(int strength, Vector2 at)
        {
            var hit = Look.Of(strength);
            if (hit.Buzz != ScreenAsset.Buzz.None) _haptics.Play((Haptic)(hit.Buzz - 1));
            if (_settings.ReduceMotion) return;
            if (hit.ShakeTime > 0)
            {
                _shakes[_next] = new Shake { Size = hit.Shake, Roll = hit.Roll, Time = hit.ShakeTime };
                _next = (_next + 1) % _shakes.Length;
            }
            float freeze = Look.FreezeOf(strength);
            bool first = _sinceFreeze > Look.FreezeRest || strength > _frozenBy;
            if (freeze > 0 && first)
            {
                _freeze = Mathf.Max(_freeze, freeze); // never one after another
                (_sinceFreeze, _frozenBy) = (0, strength);
            }
            if (hit.Wave > 0 && first) ShockWaves.Add(_fx.World(at), Look.Wave, hit.Wave);
            if (hit.Flash > 0 && first) _fx.Flash(at, Look.FlashColor.Faded(hit.Flash), Look.Flash);
        }

        // All but a spot gets dark.
        public void DrawDark(Vector2 at, float strength)
        {
            if (strength > 0) _fx.Painter.DrawFx(_fx.Look.Spotlight, _fx.Look.Glow, at, Vector2.one * Look.DarkSize, With(Look.DarkColor, strength));
        }

        // The red edge. since = seconds since the last tick or move, null = there is no hurry.
        public void DrawHurry(float? since, bool byMoves)
        {
            _hurry = Mathf.MoveTowards(_hurry, since != null ? 1 : 0, Time.deltaTime / Look.HurryFade);
            if (_hurry <= 0) return;
            float beat = Look.HurryBeat.Evaluate(since is { } s && !_settings.ReduceMotion ? s : 1) * (byMoves ? Look.HurryByMoves : 1);
            _fx.Painter.DrawFx(_fx.Look.Vignette, _fx.Look.Glow, Vector2.one * ((_fx.Sim.Board.Size - 1) / 2f), Vector2.one, With(Look.HurryColor, beat * _hurry));
        }

        static Color With(Color color, float alpha) => new(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }
}
