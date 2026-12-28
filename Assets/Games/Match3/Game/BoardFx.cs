using System.Collections.Generic;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What all parts of the board's view share: where things are, and the lights, grains and shards they throw. Places are in cells: x = column, y = row, down.
    public class BoardFx
    {
        // A sprite that waits for others of its material: each change of material costs a draw call.
        public struct Drawn { public Sprite Sprite; public Vector2 At, Size; public Color Values; public float Angle; }

        struct Shard { public Vector2 At, Speed; public Color Color; public float Size, Angle, Spin, Age, Life; }

        public readonly Match3Asset Game;
        public readonly LookAsset Look;
        public readonly Simulation Sim;
        public readonly Painter Painter;
        public readonly Flashes Under = new(), Over = new(); // drawn under and over the pieces

        readonly ParticleSystem _grains;
        readonly List<Shard> _shards = new();
        readonly Color[] _one = new Color[1], _mix = new Color[4]; // kept, so that a burst makes no garbage

        public BoardFx(Match3Asset game, Simulation sim, Painter painter, ParticleSystem grains)
        {
            (Game, Look, Sim, Painter, _grains) = (game, game.Look, sim, painter, grains);
            grains.Clear();
        }

        public static Vector2 Middle(Cell at) => new(at.Col, at.Row);
        public static Vector2 Middle(Cell at, PieceType type) => ToUnity(type.Middle(at));
        public static Vector2 ToUnity(System.Numerics.Vector2 v) => new(v.X, v.Y);

        public Vector3 World(Vector2 at) => Painter.transform.TransformPoint(Painter.Place(at));

        // The piece that an event tells of: the nearest of its type to where it is drawn, as it may be between two cells. Null if there is none.
        public Piece Find(Vector2 at, PieceType type, bool dying, out Vector2 where)
        {
            Piece best = null;
            float nearest = 0.75f; // cells: further away it is another one
            where = at;
            foreach (var (cell, p) in Sim.Board.Pieces(type.Layer))
            {
                if (p.Type.Id != type.Id || (p.State == PieceState.Dying) != dying) continue;
                var place = Middle(cell, type) + ToUnity(p.Offset);
                float off = Vector2.Distance(place, at);
                if (off < nearest) (best, nearest, where) = (p, off, place);
            }
            return best;
        }

        // Lights in the time of the player, so that a hit is bright while the game stands still.
        public void Pass(float dt) => Over.Step(dt);

        public void Step(float dt)
        {
            Under.Step(dt);
            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                var s = _shards[i];
                s.Age += dt;
                s.Speed.y += Game.Particles.ShardGravity * dt;
                s.At += s.Speed * dt;
                s.Angle += s.Spin * dt;
                _shards[i] = s;
                if (s.Age < s.Life) continue;
                _shards[i] = _shards[^1];
                _shards.RemoveAt(_shards.Count - 1);
            }
        }

        public void DrawShards()
        {
            foreach (var s in _shards) Painter.Draw(Look.Shard, s.At, Vector2.one * (s.Size * Game.Particles.ShardSize.Evaluate(s.Age / s.Life)), s.Color, s.Angle);
        }

        // size = the piece's body, without its shadow and halo.
        public void Draw(Sprite sprite, Vector2 at, Vector2 size, Color color, float angle = 0, bool light = false) => Painter.Draw(sprite, at, size * Look.SpriteReach, color, angle, light);
        public void DrawFx(Material material, Sprite sprite, Vector2 at, Vector2 size, Color values, float angle = 0) => Painter.DrawFx(material, sprite, at, size * Look.SpriteReach, values, angle);

        // Draws them, later ones on top, and empties the list.
        public void Flush(List<Drawn> list, Material effect = null, bool light = false)
        {
            foreach (var d in list)
                if (effect != null) DrawFx(effect, d.Sprite, d.At, d.Size, d.Values, d.Angle);
                else Draw(d.Sprite, d.At, d.Size, d.Values, d.Angle, light);
            list.Clear();
        }

        public void Flash(Vector2 at, Color color, FlashLook look, float scale = 1) => Over.Add(Look.Glow, at, color, look, scale);
        public void Ring(Vector2 at, Color color, FlashLook look, float scale = 1) => Over.Add(Look.Ring, at, color, look, scale / Look.RingRadius);

        // Each grain gets a random one of the colours.
        public void Burst(Vector2 at, int count, float speed, Color[] colors) => _grains.Burst(Painter.Place(at), count, speed, Game.Particles.Grain, colors);

        // Around one colour, with some white. Good until the next one.
        public Color[] Around(Color color)
        {
            (_mix[0], _mix[1], _mix[2], _mix[3]) = (color, color, Color.Lerp(color, Color.white, 0.45f), Color.white);
            return _mix;
        }

        public Color[] Mix(Color a, Color b, Color c)
        {
            (_mix[0], _mix[1], _mix[2], _mix[3]) = (a, b, b, c);
            return _mix;
        }

        // What a piece breaks into: its own shards, or its colour.
        public Color[] ShardsOf(PieceType type, PieceColor? color)
        {
            var shards = Look.Of(type).Shards;
            if (shards.Length > 0) return shards;
            _one[0] = color == null && type.IsBonus ? Look.Gold : Look.ColorOf(color);
            return _one;
        }

        // away = the way they are thrown, of length 1, or zero for all around.
        public void Shatter(Vector2 at, int count, Vector2 away, Color[] colors)
        {
            var p = Game.Particles;
            for (; count > 0 && _shards.Count < p.MostShards; count--)
                _shards.Add(new Shard
                {
                    At = at, Speed = Random.insideUnitCircle * p.ShardSpeed + away * (p.ShardAway * Random.value) - new Vector2(0, p.ShardSpeed * 0.5f),
                    Color = colors[Random.Range(0, colors.Length)], Size = Random.Range(p.ShardMinSize, p.ShardMaxSize), Life = Random.Range(p.ShardMinLife, p.ShardMaxLife),
                    Angle = Random.value * 2 * Mathf.PI, Spin = Random.Range(-p.ShardSpin, p.ShardSpin) * Mathf.Deg2Rad,
                });
        }
    }
}
