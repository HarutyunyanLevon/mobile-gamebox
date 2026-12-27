using System;
using System.Collections.Generic;
using Gamebox.Merge.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Merge
{
    // The board as the player sees it. It only reads the game; what has just happened comes from the events.
    public class MergeBoardView : MonoBehaviour
    {
        // On its way from a place, or growing on its cell, and then a wobble.
        struct Motion { public Vector2 From; public float Age, Time, Height; public bool Grows, Wobbles; }

        [SerializeField] MergeLookAsset _look;
        [SerializeField] Painter _painter;
        [SerializeField] ParticleSystem _grains;

        readonly Flashes _under = new(), _over = new();
        Dictionary<Piece, Motion> _motions = new(), _next = new();
        readonly Dictionary<Cell, float> _shaken = new(); // weeds, and since when
        MergeGame _game;
        Vector2? _droppedAt; // where the finger let go
        float _time;

        // The piece under the finger, and where in cells.
        public Piece Held { get; set; }
        public Vector2 HeldAt { get; set; }
        public Piece Selected { get; set; }
        public HashSet<Cell> Wanted { get; } = new(); // what an order asks for
        public ((Cell A, Cell B) Pair, float Age)? Hint { get; set; }

        // For cheats: framed cells, and the piece that a click would place.
        public IReadOnlyList<Cell> Framed { get; set; } = Array.Empty<Cell>();
        public (string Kind, int Level, Cell At)? Ghost { get; set; }

        public void Show(MergeGame game)
        {
            _game = game;
            (Held, Selected, Hint, Ghost, _droppedAt) = (null, null, null, null, null);
            _under.Clear(); _over.Clear(); _motions.Clear(); _shaken.Clear(); Wanted.Clear();
            _grains.Clear();
        }

        // In cells, with parts of them.
        public Vector2 PlaceOf(Vector2 world)
        {
            var at = (Vector2)transform.InverseTransformPoint(world);
            return new Vector2(at.x + (_game.Config.Columns - 1) / 2f, (_game.Config.Rows - 1) / 2f - at.y);
        }

        // Null outside of the board.
        public Cell? CellAt(Vector2 world)
        {
            var place = PlaceOf(world);
            var cell = new Cell(Mathf.RoundToInt(place.y), Mathf.RoundToInt(place.x));
            return _game.InBounds(cell) ? cell : null;
        }

        public Vector3 WorldOf(Cell cell) => transform.TransformPoint(_painter.Place(Middle(cell)));
        static Vector2 Middle(Cell at) => new(at.Col, at.Row);

        // Lets go of the held piece. If it stays on the board, it slides on from here.
        public void Release()
        {
            if (Held == null) return;
            _droppedAt = HeldAt;
            Slide(Held, HeldAt);
            Held = null;
        }

        void Slide(Piece piece, Vector2 from) => _motions[piece] = new Motion { From = from, Time = _look.SlideTime, Wobbles = true };
        void Fly(Piece piece, Cell from) => _motions[piece] = new Motion { From = Middle(from), Time = _look.FlyTime, Height = _look.FlyHeight, Grows = true, Wobbles = true };
        void Pop(Piece piece, Cell at) => _motions[piece] = new Motion { From = Middle(at), Time = _look.PopTime, Grows = true };
        void Wobble(Piece piece) => _motions[piece] = new Motion { Wobbles = true };

        public void Read(MergeEvent e)
        {
            switch (e)
            {
                case Made m:
                    Fly(m.Piece, m.From);
                    if (_game[m.From] is { } maker) Wobble(maker);
                    break;
                case Moved m: if (_game[m.To] is { } moved) Slide(moved, _droppedAt ?? Middle(m.From)); break;
                case Swapped s:
                    if (_game[s.B] is { } dropped) Slide(dropped, _droppedAt ?? Middle(s.A));
                    if (_game[s.A] is { } other) Slide(other, Middle(s.B));
                    break;
                case Merged m:
                    var shards = _look.Of(m.Piece.Kind).Shards;
                    Pop(m.Piece, m.At);
                    Flash(m.At, shards[0]);
                    Ring(m.At, 1 + 0.15f * m.Piece.Level);
                    Burst(m.At, _look.BurstCount + _look.BurstPerLevel * m.Piece.Level, shards);
                    break;
                case WeedsHit w:
                    _shaken[w.Cell] = _time;
                    Burst(w.Cell, _look.WeedCount, _look.Leaf, _look.Leaf * 0.7f, _look.Gold);
                    break;
                case Uncovered u: Pop(u.Piece, u.Cell); Ring(u.Cell, 1); break;
                case Bubbled b: Fly(b.Piece, b.From); break;
                case BubblePopped b: Pop(b.Piece, b.Cell); Splash(b.Cell); break;
                case BubbleGone b: Splash(b.Cell); break;
                case RestEnded r: Wobble(r.Piece); Ring(r.Cell, 1); break;
                case Served s: foreach (var c in s.Cells) { Flash(c, _look.Ready); Burst(c, _look.BurstCount, _look.Ready, _look.Gold); } break;
                case Sold s: Flash(s.Cell, _look.Gold); Burst(s.Cell, _look.BurstCount, _look.Gold); break;
                case Unsold s: Pop(s.Piece, s.Cell); break;
                case TakenFromBag b: Pop(b.Piece, b.Cell); break;
                case GiftPlaced g: Pop(g.Piece, g.Cell); Ring(g.Cell, 1.4f); Burst(g.Cell, 2 * _look.BurstCount, _look.Gold, Color.white); break;
                case Refused { Cell: { } cell }: if (_game[cell] is { } refused) Wobble(refused); break;
            }
        }

        // After all events of a frame.
        public void EndEvents() => _droppedAt = null;

        void Splash(Cell at) { Ring(at, 1.2f); Burst(at, _look.BurstCount, _look.Air, Color.white); }
        void Flash(Cell at, Color color) => _under.Add(_look.Glow, Middle(at), color, _look.FlashSize / 2, _look.FlashSize, _look.FlashTime);
        void Ring(Cell at, float size) => _over.Add(_look.Ring, Middle(at), Color.white, size / 2 / _look.RingRadius, size / _look.RingRadius, _look.RingTime);
        void Burst(Cell at, int count, params Color[] colors) => _grains.Burst(_painter.Place(Middle(at)), count, _look.BurstSpeed, _look.Grain, colors);

        public void Step(float dt)
        {
            _time += dt;
            _under.Step(dt);
            _over.Step(dt);
            _next.Clear();
            foreach (var (piece, m) in _motions)
            {
                var moved = m;
                moved.Age += dt;
                if (moved.Age < m.Time + (m.Wobbles ? _look.WobbleTime : 0)) _next[piece] = moved;
            }
            (_motions, _next) = (_next, _motions);
        }

        public void Draw()
        {
            int columns = _game.Config.Columns, rows = _game.Config.Rows;
            _painter.Begin(columns, rows);
            _painter.Draw(_look.Board, new Vector2(columns - 1, rows - 1) / 2, new Vector2(columns, rows) + Vector2.one * (2 * _look.BoardMargin), Color.white);
            foreach (var cell in _game.Cells) DrawBehind(cell);
            _under.Draw(_painter);
            foreach (var cell in _game.Cells)
                if (_game.WeedsAt(cell) > 0) DrawWeeds(cell);
                else if (_game[cell] is { } piece && piece != Held) DrawPiece(piece, cell);
            foreach (var cell in Framed) Frame(cell);
            if (Ghost is var (kind, level, over)) _painter.Draw(_look.SpriteOf(kind, level), Middle(over), Vector2.one * _look.PieceSize, Color.white.Faded(0.6f));
            if (Held != null) _painter.Draw(_look.SpriteOf(Held.Kind, Held.Level), HeldAt - new Vector2(0, _look.HeldLift), Vector2.one * (_look.PieceSize * _look.HeldSize), Color.white);
            _over.Draw(_painter);
            _painter.End();
        }

        void Frame(Cell cell) => _painter.Draw(_look.Selection, Middle(cell), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);

        // Lights that say what can be done here.
        void DrawBehind(Cell cell)
        {
            if (_game[cell] is not { } piece || piece == Held) return;
            if (piece == Selected) Frame(cell);
            if (Held != null)
            {
                if (_game.Matches(Held, piece)) Light(cell, _look.Match, _look.MatchAlpha * (0.6f + 0.4f * Mathf.Sin(_time * _look.MatchSpeed)));
            }
            else if (Wanted.Contains(cell)) Light(cell, _look.Ready, _look.WantedAlpha);
            else if (!piece.IsBubble && _game.IsGenerator(piece) && _game.TapsLeft(piece) > 0) Light(cell, _look.Gold, _look.BreathAlpha * (0.6f + 0.4f * Mathf.Sin(_time * _look.BreathSpeed)));
        }

        void Light(Cell cell, Color color, float alpha) => _painter.Draw(_look.Glow, Middle(cell), Vector2.one * _look.BreathSize, color.Faded(alpha), light: true);

        void DrawWeeds(Cell cell)
        {
            float shake = _shaken.TryGetValue(cell, out float since) ? Juice.Wobble(Mathf.Min(1, (_time - since) / _look.WobbleTime)) : 0;
            _painter.Draw(_look.Weeds[Mathf.Min(_game.WeedsAt(cell), _look.Weeds.Length) - 1], Middle(cell), Juice.Stretched(2 * _look.WobbleDepth * shake) * _look.PieceSize, Color.white);
        }

        void DrawPiece(Piece piece, Cell cell)
        {
            var at = Middle(cell);
            var size = Vector2.one * _look.PieceSize;
            if (_motions.TryGetValue(piece, out var m))
            {
                float t = m.Time > 0 ? Mathf.Min(1, m.Age / m.Time) : 1, eased = 1 - (1 - t) * (1 - t);
                at = Vector2.Lerp(m.From, at, eased) - new Vector2(0, m.Height * 4 * t * (1 - t));
                if (m.Grows) size *= m.Height > 0 ? Mathf.Lerp(0.4f, 1, t) : Juice.PopIn(t, _look.PopOvershoot);
                if (m.Wobbles && t >= 1)
                {
                    float stretch = _look.WobbleDepth * Juice.Wobble((m.Age - m.Time) / _look.WobbleTime);
                    size *= Juice.Stretched(stretch);
                    at.y -= stretch / 2 * _look.PieceSize; // its foot stays in place
                }
            }
            if (Hint is var ((a, b), age) && (cell == a || cell == b))
                at += (Middle(b) - Middle(a)).normalized * ((cell == a ? 1 : -1) * _look.HintLean * Juice.Lean(age, _look.HintLeanTime, _look.HintPause));

            bool resting = piece.RestsUntil > 0;
            if (piece.IsBubble) at.y += _look.BubbleBob * Mathf.Sin(_time * _look.BubbleSpeed + cell.Col);
            _painter.Draw(_look.SpriteOf(piece.Kind, piece.Level), at, piece.IsBubble ? size * 0.8f : size, resting ? _look.Resting : Color.white);
            if (piece.IsBubble) _painter.Draw(_look.Bubble, at, size * _look.BubbleSize, Color.white);
            if (resting) _painter.Draw(_look.Clock, at + new Vector2(0.3f, -0.3f), Vector2.one * _look.ClockSize, Color.white);
            if (piece.Level > 1 && _game.IsGenerator(piece))
                for (int i = 0; i < piece.Level; i++)
                    _painter.Draw(_look.Glow, at + new Vector2((i - (piece.Level - 1) / 2f) * _look.LevelDot, 0.42f), Vector2.one * (1.6f * _look.LevelDot), _look.Gold);
        }
    }
}
