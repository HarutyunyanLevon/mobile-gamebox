using System.Collections.Generic;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // How each piece moves beside what the rules say: soft landings, gestures, and pushes that run over the board.
    // It watches each piece's speed, because the rules have already zeroed it when the piece lands.
    public class Motion
    {
        // Speeds are 0..1 of the fastest fall; Age = seconds since the last landing, below 0 while a ripple is still on its way.
        struct Fall { public float Speed, Impact, Age; }
        struct Playing { public Gesture Gesture; public float Start; }
        struct Push { public Vector2 At; public PushLook Look; public float Size, Reach, Time, Age; }

        readonly Match3Asset _game;
        readonly Dictionary<Piece, Playing> _playing = new();
        readonly List<Push> _pushes = new();
        Dictionary<Piece, Fall> _falls = new(), _next = new(); // only pieces that fall or land
        float _time;

        public Motion(Match3Asset game) => _game = game;

        MovementAsset Look => _game.Movement;
        float Memory => Mathf.Max(Look.LandTime, _game.Blockers.JellyTime); // a landing is felt for this long

        public void Step(float dt)
        {
            _time += dt;
            for (int i = _pushes.Count - 1; i >= 0; i--)
            {
                var p = _pushes[i];
                p.Age += dt;
                _pushes[i] = p;
                if (p.Age > p.Time + p.Look.Later * p.Reach) _pushes.RemoveAt(i);
            }
        }

        // Call after every simulation tick.
        public void Watch(Board board, float dt)
        {
            _next.Clear();
            for (var layer = Layer.Bottom; layer <= Layer.Cover; layer++)
            for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
            {
                if (board[r, c, layer] is not { State: not PieceState.Dying } p) continue;
                _falls.TryGetValue(p, out var f);
                float speed = p.State == PieceState.Falling ? p.Velocity / Look.Rules.FallMaxSpeed : 0;
                bool lands = speed == 0 && f.Speed > 0;
                f = lands ? new Fall { Impact = Look.LandBySpeed.Evaluate(f.Speed) } : new Fall { Speed = speed, Impact = f.Impact, Age = f.Age + dt };
                if (f.Speed > 0 || (f.Impact > 0 && f.Age < Memory)) _next[p] = f;
                if (lands) Ripple(board, r, c, f.Impact);
            }
            (_falls, _next) = (_next, _falls);
        }

        // What lies below is still to come in this pass over the board, so it takes this with it.
        void Ripple(Board board, int row, int col, float impact)
        {
            for (int i = 1; i <= Look.RippleCells && row + i < board.Size; i++)
            {
                impact *= Look.RippleLeft;
                if (board[row + i, col] is not { State: PieceState.Idle } below) return;
                _falls.TryGetValue(below, out var f);
                if (f.Speed == 0 && (f.Impact < impact || f.Age > Look.LandTime / 2)) _falls[below] = new Fall { Impact = impact, Age = -i * Look.RippleLater };
            }
        }

        public void Play(Piece p, Gesture gesture) => _playing[p] = new Playing { Gesture = gesture, Start = _time };

        public void Forget(Piece p) => _playing.Remove(p);

        public Pose PoseOf(Piece p)
        {
            if (!_playing.TryGetValue(p, out var playing)) return Pose.Rest;
            float t = (_time - playing.Start) / playing.Gesture.Time;
            if (t < 1) return playing.Gesture.At(t);
            _playing.Remove(p);
            return Pose.Rest;
        }

        // Taller above 0, flatter below, from its fall and landing.
        public float StretchOf(Piece p)
        {
            if (!_falls.TryGetValue(p, out var f)) return 0;
            float upright = 1 - Mathf.Abs(p.Offset.X); // a slide turns into a fall: no upright stretch at its start
            return Look.FallStretch.Evaluate(f.Speed) * upright + f.Impact * Look.Land.Evaluate(f.Age / Look.LandTime);
        }

        // 0 to 1: how much the jelly under this piece still feels its landing.
        public float ShockOf(Piece p) => p != null && _falls.TryGetValue(p, out var f) && f.Impact > 0 && f.Age >= 0 ? f.Impact * _game.Blockers.JellyCalm.Evaluate(f.Age / _game.Blockers.JellyTime) : 0;

        // size and reach = times those of its look; time = instead of the look's.
        public void Shove(Vector2 at, PushLook look, float size = 1, float reach = 1, float time = 0) =>
            _pushes.Add(new Push { At = at, Look = look, Size = look.Size * size, Reach = look.Reach * reach, Time = time > 0 ? time : look.Time });

        // How far a piece that is drawn here is pushed now.
        public Vector2 PushAt(Vector2 at)
        {
            var sum = Vector2.zero;
            foreach (var p in _pushes)
            {
                var way = at - p.At;
                float distance = way.magnitude, t = (p.Age - distance * p.Look.Later) / p.Time;
                if (distance < 0.1f || distance > p.Reach || t <= 0 || t >= 1) continue; // what is in the middle has no way to go
                float push = p.Size * p.Look.ByDistance.Evaluate(distance / p.Reach) * p.Look.OverTime.Evaluate(t);
                sum += way / distance * Mathf.Max(push, -distance); // not through the middle
            }
            return sum;
        }
    }
}
