using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The shelf: warm places when it gets full, a beat for the last one, and the tip when it is lost.
    public class ShelfView
    {
        readonly LevelFx _fx;
        float _warm, _beat, _beats, _tipped; // _tipped = seconds since it began to tip, below 0 = it stands
        float _back; // 1 = as it lay when the player went on, down to 0

        public ShelfView(LevelFx fx) => _fx = fx;

        WarningAsset Look => _fx.Look.Warning;
        EndingAsset Ending => _fx.Look.Ending;
        public bool IsAlarmed { get; private set; }
        public Color Dark => Color.Lerp(Color.white, Look.Dark, _beat);

        public void Clear()
        {
            (_warm, _beat, _beats, _tipped, _back, IsAlarmed) = (0, 0, 0, -1, 0, false);
        }

        public void Tip() => (_tipped, _back) = (0, 0);

        public void StandUp()
        {
            if (_tipped >= 0) (_tipped, _back) = (-1, 1);
        }

        // left = free places in the game, which is ahead: a clear calms it at once.
        public void Step(float dt, int left, bool playing)
        {
            bool alarmed = playing && left <= Look.BeatAt;
            if (alarmed && !IsAlarmed) _beats = 0;
            IsAlarmed = alarmed;
            _beats += dt;
            _warm = Mathf.MoveTowards(_warm, playing && left <= Look.WarmAt ? 1 : 0, dt / Look.FadeTime);
            _beat = Mathf.MoveTowards(_beat, alarmed ? 1 : 0, dt / Look.FadeTime);
            if (_tipped >= 0) _tipped += dt;
            _back = Mathf.MoveTowards(_back, 0, dt / Ending.BackTime);
        }

        float Part(AnimationCurve curve) => _tipped >= 0 ? curve.Evaluate(_tipped / Ending.TipTime) : _back;
        float Angle => Part(Ending.Tip) * Ending.TipAngle * Mathf.Deg2Rad;

        Vector2 Turned(Vector2 at)
        {
            float angle = Angle;
            if (angle == 0) return at;
            var (off, sin, cos) = (at - _fx.Look.ShelfAt, Mathf.Sin(angle), Mathf.Cos(angle));
            return _fx.Look.ShelfAt + new Vector2(off.x * cos - off.y * sin, off.x * sin + off.y * cos);
        }

        // Moves a stamp with the shelf. place = from the last one on the shelf, which is the first in the corner.
        public void Carry(ref Vector2 at, ref float angle, int place)
        {
            if (_tipped < 0 && _back <= 0) return;
            var row = _fx.Look.Tray;
            float corner = row.Middle.x + (row.Slots - 1) / 2f * row.Step - place * Ending.Heap * row.Step;
            at.x = Mathf.LerpUnclamped(at.x, Mathf.Max(at.x, corner), Part(Ending.Slide));
            at = Turned(at);
            angle += Angle;
        }

        public void Draw(int held)
        {
            var (look, row) = (_fx.Look, _fx.Look.Tray);
            float shake = _beat > 0 && !_fx.Screen.IsReduced ? Look.ShakeWidth * _beat * Juice.Wobble(_beats % Look.BeatTime / Look.ShakeTime) : 0;
            _fx.Draw(look.Shelf, look.ShelfAt + new Vector2(shake, 0), Vector2.one, Color.white, Angle);
            if (_warm <= 0) return;
            for (int i = Mathf.Max(held, row.Slots - Look.WarmAt); i < row.Slots; i++)
            {
                float light = Mathf.Lerp(Look.Warm, _fx.Screen.IsReduced ? 1 : Look.Beat.Loop(_beats, Look.BeatTime), _beat);
                _fx.Draw(look.SlotLight, Turned(row.Middle + new Vector2((i - (row.Slots - 1) / 2f) * row.Step + shake, 0)), Vector2.one, Color.white.Faded(_warm * light), Angle, true);
            }
        }
    }
}
