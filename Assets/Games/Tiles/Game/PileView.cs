using System;
using System.Collections.Generic;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The pile and the tray as the player sees them. The game is ahead: it clears at the tap, the view when the third tile has landed.
    // So the view keeps its own tray, and a tile that flies looks each frame where its place is now.
    public class PileView : MonoBehaviour
    {
        struct Body
        {
            public Place Place; // as shown
            public Vector2 From; // where its flight began, and how large it was there
            public float FromSize;
            public float Flown; // seconds since then
            public float Slot; // in its row, on the way to the right one
            public float Lit; // 0 = covered, 1 = free
            public float Shaken; // seconds since a tap that it refused
            public bool Leaves; // cleared in the game
            public float Popped; // seconds since the third one landed, below 0 = not yet
        }

        const float LongAgo = 1000; // seconds

        [SerializeField] TilesLookAsset _look;
        [SerializeField] Painter _painter;

        readonly List<int> _tray = new(); // also cleared ones, until they have popped
        readonly List<(int A, int B, int C)> _clears = new();
        Body[] _bodies = Array.Empty<Body>();
        TilesGame _game;
        Vector2 _middle; // of the pile, in half tiles
        float _size; // of a tile in the pile
        float _crowd; // tiles in the tray, on the way to the right number

        public event Action Landed, Popped;

        // Everything has landed and popped: what the player sees is what the game says.
        public bool IsAtRest { get; private set; }

        public void Show(TilesGame game)
        {
            _game = game;
            _bodies = new Body[game.Pile.Count];
            _clears.Clear();
            _tray.Clear();
            _tray.AddRange(game.Tray);
            _crowd = _tray.Count;
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            for (int i = 0; i < _bodies.Length; i++)
            {
                _bodies[i] = new Body { Place = game.PlaceOf(i), Flown = LongAgo, Shaken = LongAgo, Popped = -1, Lit = game.IsFree(i) ? 1 : 0 };
                var spot = new Vector2(game.Pile.Spots[i].X, game.Pile.Spots[i].Y);
                (low, high) = (Vector2.Min(low, spot), Vector2.Max(high, spot));
            }
            for (int i = 0; i < _tray.Count; i++) _bodies[_tray[i]].Slot = i;
            for (int i = 0; i < game.Out.Count; i++) _bodies[game.Out[i]].Slot = i;
            _middle = (low + high) / 2 + Vector2.one * (Pile.TileSize / 2f);
            var tiles = (high - low) / Pile.TileSize + Vector2.one;
            _size = Mathf.Min(_look.LargestTile, _look.PileArea.width / tiles.x, _look.PileArea.height / tiles.y);
            IsAtRest = true;
        }

        public Vector3 WorldOf(int tile)
        {
            Home(tile, out var at, out _);
            return transform.TransformPoint(_painter.Place(at));
        }

        // The tile that a finger means, or -1.
        public int TileAt(Vector2 world)
        {
            var local = transform.InverseTransformPoint(world);
            var at = new Vector2(local.x, -local.y);
            for (int i = _game.Out.Count - 1; i >= 0; i--)
            {
                Home(_game.Out[i], out var middle, out float size);
                if (Mathf.Abs(at.x - middle.x) <= size / 2 && Mathf.Abs(at.y - middle.y) <= size / 2) return _game.Out[i];
            }
            var spot = (at - _look.PileArea.center) * (Pile.TileSize / _size) + _middle;
            return _game.TileAt(spot.x, spot.y, _look.Slack);
        }

        // The place of a tile that does not fly.
        void Home(int tile, out Vector2 at, out float size)
        {
            ref var body = ref _bodies[tile];
            if (body.Place == Place.Pile)
            {
                var spot = _game.Pile.Spots[tile];
                at = _look.PileArea.center + (new Vector2(spot.X, spot.Y) + Vector2.one * (Pile.TileSize / 2f) - _middle) * (_size / Pile.TileSize);
                size = _size;
                return;
            }
            var row = body.Place == Place.Out ? _look.Out : _look.Tray;
            at = InRow(row, body.Slot, body.Place == Place.Out ? _game.Out.Count : _crowd);
            size = row.Size;
        }

        static Vector2 InRow(TilesLookAsset.Row row, float slot, float count)
        {
            count = Mathf.Max(count, row.Slots);
            return row.Middle + new Vector2((slot - (count - 1) / 2) * row.Step * row.Slots / count, 0);
        }

        void Pose(int tile, out Vector2 at, out float size)
        {
            Home(tile, out at, out size);
            ref var body = ref _bodies[tile];
            if (body.Flown >= _look.FlyTime) return;
            float t = body.Flown / _look.FlyTime, way = _look.Fly.Evaluate(t);
            size = Mathf.LerpUnclamped(body.FromSize, size, way) * _look.Swell.Evaluate(t);
            at = Vector2.LerpUnclamped(body.From, at, way) - new Vector2(0, _look.Rise.Evaluate(t) * size);
        }

        // From wherever it is now, also in the middle of another flight.
        void FlyTo(int tile, Place place, int slot)
        {
            Pose(tile, out var at, out float size);
            ref var body = ref _bodies[tile];
            (body.From, body.FromSize, body.Flown, body.Place, body.Slot) = (at, size, 0, place, slot);
            IsAtRest = false;
        }

        public void Read(TilesEvent e)
        {
            switch (e.Kind)
            {
                case TilesEventKind.Took:
                    int slot = SlotFor(e.Tile);
                    FlyTo(e.Tile, Place.Tray, slot);
                    _tray.Insert(slot, e.Tile);
                    break;
                case TilesEventKind.Cleared:
                    _bodies[e.Tile].Leaves = _bodies[e.Second].Leaves = _bodies[e.Third].Leaves = true;
                    _clears.Add((e.Tile, e.Second, e.Third));
                    break;
                case TilesEventKind.Undone or TilesEventKind.PutOut or TilesEventKind.Courier:
                    _tray.Remove(e.Tile);
                    int index = IndexInOut(e.Tile);
                    FlyTo(e.Tile, index < 0 ? Place.Pile : Place.Out, index);
                    break;
                case TilesEventKind.Shuffled:
                    for (int i = 0; i < _bodies.Length; i++) _bodies[i].Shaken = 0;
                    break;
                case TilesEventKind.Refused: _bodies[e.Tile].Shaken = 0; break;
            }
        }

        // As in the game, where cleared tiles are gone: behind the last of its kind, or at the end.
        int SlotFor(int tile)
        {
            for (int i = _tray.Count - 1; i >= 0; i--)
                if (!_bodies[_tray[i]].Leaves && _game.KindOf(_tray[i]) == _game.KindOf(tile)) return i + 1;
            return _tray.Count;
        }

        int IndexInOut(int tile)
        {
            for (int i = 0; i < _game.Out.Count; i++) if (_game.Out[i] == tile) return i;
            return -1;
        }

        public void Step(float dt)
        {
            bool flies = false;
            for (int i = 0; i < _bodies.Length; i++)
            {
                ref var body = ref _bodies[i];
                bool flew = body.Flown < _look.FlyTime;
                body.Flown += dt;
                body.Shaken += dt;
                if (body.Popped >= 0) body.Popped += dt;
                body.Lit = Mathf.MoveTowards(body.Lit, body.Place != Place.Pile || _game.IsFree(i) ? 1 : 0, dt / _look.LightTime);
                if (body.Flown < _look.FlyTime) flies = true;
                else if (flew) Landed?.Invoke();
            }
            for (int i = _clears.Count - 1; i >= 0; i--) StepClear(i);

            float slide = _look.SlideSpeed * dt;
            for (int i = 0; i < _tray.Count; i++) Slide(_tray[i], i, slide);
            for (int i = 0; i < _game.Out.Count; i++) Slide(_game.Out[i], i, slide);
            _crowd = Mathf.MoveTowards(_crowd, _tray.Count, slide);
            IsAtRest = !flies && _clears.Count == 0;
        }

        void Slide(int tile, int slot, float most) => _bodies[tile].Slot = Mathf.MoveTowards(_bodies[tile].Slot, slot, most);

        void StepClear(int index)
        {
            var (a, b, c) = _clears[index];
            if (_bodies[a].Popped < 0)
            {
                if (Mathf.Min(_bodies[a].Flown, _bodies[b].Flown, _bodies[c].Flown) < _look.FlyTime) return;
                _bodies[a].Popped = _bodies[b].Popped = _bodies[c].Popped = 0;
                Popped?.Invoke();
            }
            else if (_bodies[a].Popped >= _look.PopTime)
            {
                Leave(a); Leave(b); Leave(c);
                _clears.RemoveAt(index);
            }
        }

        void Leave(int tile)
        {
            _bodies[tile].Place = Place.Gone;
            _tray.Remove(tile);
        }

        public void Draw()
        {
            _painter.Begin(1, 1);
            for (int i = 0; i < _look.Tray.Slots; i++) _painter.Draw(_look.Slot, InRow(_look.Tray, i, 0), Vector2.one * _look.Tray.Step, Color.white);
            foreach (int tile in _game.Pile.DrawOrder) if (_bodies[tile].Place == Place.Pile) DrawTile(tile, false);
            for (int i = 0; i < _game.Out.Count; i++) DrawTile(_game.Out[i], false);
            for (int i = 0; i < _tray.Count; i++) DrawTile(_tray[i], false);
            for (int i = 0; i < _bodies.Length; i++) if (_bodies[i].Place != Place.Gone) DrawTile(i, true); // over all that rest
            _painter.End();
        }

        void DrawTile(int tile, bool flying)
        {
            ref var body = ref _bodies[tile];
            if (body.Flown < _look.FlyTime != flying) return;
            Pose(tile, out var at, out float length);
            var size = Vector2.one * length;
            if (body.Popped >= 0) size *= _look.Pop.Evaluate(body.Popped / _look.PopTime);
            else if (!flying) size *= Juice.Stretched(_look.LandDepth * Juice.Wobble((body.Flown - _look.FlyTime) / _look.LandTime));
            at.x += _look.ShakeWidth * length * Juice.Wobble(body.Shaken / _look.ShakeTime);
            _painter.Draw(_look.Faces[_game.PictureOf(tile) % _look.Faces.Length], at, size, Color.Lerp(_look.Covered, Color.white, body.Lit));
        }
    }
}
