using System.Collections.Generic;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Pieces that the rules have destroyed: they burn away, fly off, are pulled into a new bonus, or fall off the screen. Their cells may be taken already.
    public class Remains
    {
        struct Rest
        {
            public PieceType Type;
            public PieceColor? Color;
            public Sprite Sprite;
            public Vector2 At, Away, Into;
            public float Age, Seed, Turn;
            public bool Pulled, Begun;
            public DestructionAsset.Death How;
        }

        struct Drop { public Sprite Sprite; public Vector2 At; public float Age; } // a collected piece

        readonly BoardFx _fx;
        readonly List<Rest> _all = new();
        readonly List<Drop> _drops = new();

        public Remains(BoardFx fx) => _fx = fx;

        DestructionAsset Look => _fx.Game.Destruction;

        // Bonuses that fire are drawn by BonusView.
        public void Add(Killed k, Vector2 at)
        {
            var sprite = _fx.Look.SpriteOf(k.Type, k.Color, 0);
            if (k.Type.Collect)
            {
                _drops.Add(new Drop { Sprite = sprite, At = at });
                _fx.Flash(at, _fx.Look.Gold, _fx.Game.Bonuses.FormFlash);
                return;
            }
            var how = Look.Of(k.Type, k.Blow.Source);
            var way = at - BoardFx.ToUnity(k.Blow.From);
            float distance = way.magnitude;
            _all.Add(new Rest
            {
                Type = k.Type, Color = k.Color, Sprite = sprite, At = at, How = how, Age = -distance * how.Later, Seed = Random.value,
                Away = how.Fly == 0 ? Vector2.zero : distance > 0.1f ? way / distance : Random.insideUnitCircle.normalized, Turn = Random.value < 0.5f ? -how.Turn : how.Turn,
            });
        }

        // These candies, destroyed in the same step, become a bonus here.
        public void Pull(List<Cell> from, Cell to)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var r = _all[i];
                if (r.Begun || r.Type.Layer != Layer.Main || !from.Contains(new Cell(Mathf.RoundToInt(r.At.y), Mathf.RoundToInt(r.At.x)))) continue;
                (r.Pulled, r.Into) = (true, BoardFx.Middle(to));
                _all[i] = r;
            }
        }

        public void Step(float dt)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var r = _all[i];
                if (!r.Begun && r.Age >= 0)
                {
                    r.Begun = true;
                    if (!r.Pulled) Break(r);
                }
                r.Age += dt;
                _all[i] = r;
                if (r.Age >= (r.Pulled ? Look.PullTime : r.How.Time)) _all.RemoveAt(i);
            }
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var d = _drops[i];
                d.Age += dt;
                _drops[i] = d;
                if (d.Age >= _fx.Game.Blockers.DropTime) _drops.RemoveAt(i);
            }
        }

        void Break(in Rest r)
        {
            var color = _fx.ShardsOf(r.Type, r.Color);
            _fx.Under.Add(_fx.Look.Glow, r.At, color[0], r.How.Flash, Mathf.Max(r.Type.Width, r.Type.Height));
            for (int row = 0; row < r.Type.Height; row++)
                for (int col = 0; col < r.Type.Width; col++)
                {
                    var at = r.At + new Vector2(col - (r.Type.Width - 1) / 2f, row - (r.Type.Height - 1) / 2f);
                    _fx.Shatter(at, r.How.Shards, r.Away, color);
                    _fx.Burst(at, r.How.Grains, _fx.Game.Particles.BurstSpeed, color.Length > 1 ? color : _fx.Around(color[0]));
                }
        }

        // First those that are still whole: they need no material of their own.
        public void Draw()
        {
            foreach (var r in _all)
            {
                if (!r.Pulled && r.Age >= 0) continue;
                float t = Mathf.Max(0, r.Age) / Look.PullTime;
                var at = r.Pulled ? Vector2.LerpUnclamped(r.At, r.Into, Look.PullWay.Evaluate(t)) : r.At;
                _fx.Draw(r.Sprite, at, SizeOf(r.Type) * (r.Pulled ? Look.PullSize.Evaluate(t) : 1), Color.white);
            }
            foreach (var r in _all)
            {
                if (r.Pulled || r.Age < 0) continue;
                float t = r.Age / r.How.Time, way = r.How.Way.Evaluate(t);
                _fx.DrawFx(_fx.Look.Dissolve, r.Sprite, r.At + r.Away * (r.How.Fly * way), SizeOf(r.Type) * r.How.Size.Evaluate(t), Fx.Dissolve(Mathf.Clamp01(r.How.Gone.Evaluate(t)), r.Seed), r.Turn * way * Mathf.Deg2Rad);
            }
        }

        public void DrawDrops()
        {
            var look = _fx.Game.Blockers;
            foreach (var d in _drops)
            {
                float t = d.Age / look.DropTime;
                _fx.Draw(d.Sprite, d.At + new Vector2(0, look.DropWay.Evaluate(t)), Vector2.one * (_fx.Look.PieceSize * look.DropSize.Evaluate(t)), Color.white, look.DropTurn.Evaluate(t) * Mathf.Deg2Rad);
            }
        }

        // Of its body: a large piece fills its cells but for the same rim.
        Vector2 SizeOf(PieceType type) => new Vector2(type.Width, type.Height) - Vector2.one * (1 - _fx.Look.PieceSize);
    }
}
