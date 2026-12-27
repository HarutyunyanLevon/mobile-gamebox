using System.Collections.Generic;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Soft candies: stretched while falling, squashed and wobbling after landing, a little stretched along a swap.
    // It watches each piece's speed, because the rules have already zeroed it when the piece lands.
    public class Squish
    {
        // Speeds are 0..1 of the fastest fall; Age = seconds since the last landing.
        struct Move { public float Speed, Impact, Age; }

        readonly LookAsset _look;
        readonly float _maxSpeed;
        Dictionary<Piece, Move> _motions = new(), _next = new(); // only pieces that fall or wobble

        public Squish(LookAsset look, float maxSpeed) => (_look, _maxSpeed) = (look, maxSpeed);

        // Call after every simulation tick.
        public void Step(Board board, float dt)
        {
            _next.Clear();
            for (var layer = Layer.Bottom; layer <= Layer.Cover; layer++)
            for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
            {
                if (board[r, c, layer] is not { } p) continue;
                _motions.TryGetValue(p, out var m);
                if (p.State != PieceState.Dying) // a dying piece keeps its shape, so its size does not jump
                {
                    float speed = p.State == PieceState.Falling ? p.Velocity / _maxSpeed : 0;
                    m = speed == 0 && m.Speed > 0 ? new Move { Impact = m.Speed } : new Move { Speed = speed, Impact = m.Impact, Age = m.Age + dt };
                }
                if (m.Speed > 0 || (m.Impact > 0 && m.Age < _look.WobbleTime)) _next[p] = m;
            }
            (_motions, _next) = (_next, _motions);
        }

        // A damaged piece wobbles as if it had landed hard.
        public void Jolt(Piece p) => _motions[p] = new Move { Impact = 1 };

        // Scale to draw the piece with, and how far to move it down (in its heights) so that its bottom edge stays in place.
        public (Vector2 Scale, float Drop) Of(Piece p)
        {
            _motions.TryGetValue(p, out var m);
            float fall = p.State == PieceState.Swapping ? 1 : 1 - Mathf.Abs(p.Offset.X); // a slide turns into a fall: no upright stretch at its start
            float stretch = _look.FallStretch * m.Speed * fall + _look.LandSquash * m.Impact * Juice.Wobble(m.Age / _look.WobbleTime);
            var scale = Juice.Stretched(stretch);
            if (p.State == PieceState.Swapping)
            {
                var along = Juice.Stretched(_look.SwapStretch * 4 * p.Progress * (1 - p.Progress)); // none at both ends, most in the middle
                scale *= p.Offset.X != 0 ? new Vector2(along.y, along.x) : along;
            }
            return (scale, -stretch / 2);
        }
    }
}
