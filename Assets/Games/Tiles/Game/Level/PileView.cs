using System;
using System.Collections.Generic;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The pile, the row beside it and the shelf as the player sees them. The game is ahead: it clears at the tap, the view when the third stamp has landed.
    // So the view keeps its own tray, and a stamp that flies looks each frame where its place is now.
    // What a stamp carries (blocker, shade, wax drop) follows the game's state, so cheats need nothing special. Seals wait for the rubber stamp.
    public class PileView : MonoBehaviour
    {
        struct Body
        {
            public Place Place; // as shown
            public Vector2 From; // where its flight began, how large it was there and how it leaned
            public float FromSize, FromAngle;
            public float Flown, FlyTime; // seconds since then, below 0 = it still waits there; and until it lands
            public float Slot; // in its row, on the way to the right one
            public int Depth; // layers over it
            public float Shade; // the same as shown
            public bool Uncovered;
            public float FreedIn; // seconds until that is shown, 0 = it is
            public float Shaken, Hopped, Nudged; // seconds since
            public int NudgedTo; // -1 = left, 1 = right
            public int Face; // picture as shown
            public float Turned, Fallen; // seconds since it began to turn over, or to fall into place; below 0 = it waits
            public float Shut, Wet, Inked, Drop; // 0 to 1: envelope, wet ink, any ink, drop of wax
            public bool Sealed;
            public int SealBy; // the clear whose rubber stamp breaks its seal, -1 = none
            public float SealIn; // seconds until then, once that has hit
            public bool Leaves; // cleared in the game
            public int LastNote; // 1 to 3 = one of the last three stamps
        }

        const float LongAgo = 1000; // seconds
        const int Lasts = 3;

        [SerializeField] Painter _painter;

        readonly List<int> _tray = new(); // also cleared ones, until all three have landed
        readonly List<(int A, int B, int C, int Express)> _waiting = new(); // clears
        Body[] _bodies = Array.Empty<Body>();
        TilesGame _game;
        LevelFx _fx;
        ShelfView _shelf;
        ClearView _clears;
        CourierView _couriers;
        Rect _area;
        Vector2 _middle; // of the pile, in half stamps
        Vector2 _spots; // stamps across and down
        float _size; // of a stamp in the pile
        float _crowd, _outCrowd; // stamps in the tray and beside the pile, on the way to the right number
        int _left; // not taken yet, as read
        int _landed; // layers of the falling pile that have hit the table
        bool _changed; // the depths must be counted again

        // Everything has landed and is packed: what the player sees is what the game says.
        public bool IsAtRest { get; private set; }
        public ClearView Clears => _clears;
        public ShelfView Shelf => _shelf;
        public Painter Painter => _painter;

        MovementAsset Look => _fx.Look.Movement;
        SoundsAsset Sounds => _fx.Look.Sounds;

        public void Use(LevelFx fx)
        {
            (_fx, _shelf, _clears, _couriers, _area) = (fx, new ShelfView(fx), new ClearView(fx), new CourierView(fx, this), fx.Look.PileArea);
            _clears.Stamped += AfterStamp;
        }

        // falls = the pile falls into place.
        public void Show(TilesGame game, bool falls)
        {
            _game = game;
            _bodies = new Body[game.Pile.Count];
            _waiting.Clear();
            _shelf.Clear();
            _clears.Clear();
            _couriers.Clear();
            _tray.Clear();
            for (int i = 0; i < game.Tray.Count; i++) _tray.Add(game.Tray[i]);
            (_crowd, _outCrowd, _left) = (_tray.Count, game.Out.Count, game.Left);
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            for (int i = 0; i < _bodies.Length; i++)
            {
                var spot = game.Pile.Spots[i];
                (low, high) = (Vector2.Min(low, new Vector2(spot.X, spot.Y)), Vector2.Max(high, new Vector2(spot.X, spot.Y)));
                bool inked = game.BlockerOn(i) == Blocker.Ink;
                _bodies[i] = new Body
                {
                    Place = game.PlaceOf(i), Flown = LongAgo, FlyTime = Look.FlyTime, Shaken = LongAgo, Hopped = LongAgo, Nudged = LongAgo, Turned = LongAgo,
                    Fallen = falls && game.PlaceOf(i) == Place.Pile ? -spot.Layer * Look.FallLayerGap - spot.X * Look.FallSideGap : LongAgo,
                    Face = game.PictureOf(i), Shut = game.IsClosed(i) ? 1 : 0, Inked = inked ? 1 : 0, Wet = game.IsWet(i) ? 1 : 0, Drop = game.OpensSeal(i) ? 1 : 0,
                    Sealed = game.BlockerOn(i) == Blocker.Seal, SealBy = -1,
                };
            }
            for (int i = 0; i < _tray.Count; i++) _bodies[_tray[i]].Slot = i;
            for (int i = 0; i < game.Out.Count; i++) _bodies[game.Out[i]].Slot = i;
            _middle = (low + high) / 2 + Vector2.one * (Pile.TileSize / 2f);
            _spots = (high - low) / Pile.TileSize + Vector2.one;
            Measure();
            CountDepths();
            for (int i = 0; i < _bodies.Length; i++) (_bodies[i].Shade, _bodies[i].Uncovered) = (_bodies[i].Depth, _bodies[i].Depth == 0);
            (IsAtRest, _landed) = (!falls, 0);
            if (falls) _fx.Play(Sounds.Shuffle);
        }

        // top = units from the middle of the screen, y down: the pile must stay under it.
        public void Fit(float top)
        {
            _area = _fx.Look.PileArea;
            _area.yMin = Mathf.Max(_area.yMin, top);
            if (_game != null) Measure();
        }

        void Measure() => _size = Mathf.Min(_fx.Look.LargestTile, _area.width / _spots.x, _area.height / _spots.y);

        // ---------- where things are

        public Vector3 WorldOf(int tile)
        {
            Home(tile, out var at, out _);
            return World(at);
        }

        // The lower edge.
        public Vector3 Under(int tile)
        {
            Home(tile, out var at, out float size);
            return World(at + new Vector2(0, size / 2));
        }

        public Vector3 UnderSlot(int slot) => World(InRow(_fx.Look.Tray, slot, _fx.Look.Tray.Slots) + new Vector2(0, _fx.Look.Tray.Size / 2));
        Vector3 World(Vector2 at) => transform.TransformPoint(_painter.Place(at));

        // The stamp that a finger means, or -1.
        public int TileAt(Vector2 world)
        {
            var local = transform.InverseTransformPoint(world);
            var at = new Vector2(local.x, -local.y);
            Bits waiting = default; // for a pigeon: the player still sees them in the pile
            for (int i = _game.Out.Count - 1; i >= 0; i--)
            {
                int tile = _game.Out[i];
                if (_bodies[tile].Place != Place.Out)
                {
                    waiting = waiting.With(tile);
                    continue;
                }
                Home(tile, out var middle, out float size);
                if (Mathf.Abs(at.x - middle.x) <= size / 2 && Mathf.Abs(at.y - middle.y) <= size / 2) return tile;
            }
            var spot = (at - _area.center) * (Pile.TileSize / _size) + _middle;
            return _game.TileAt(spot.x, spot.y, _fx.Look.Slack, waiting);
        }

        // The place of a stamp that does not fly.
        void Home(int tile, out Vector2 at, out float size)
        {
            ref var body = ref _bodies[tile];
            var look = _fx.Look;
            switch (body.Place)
            {
                case Place.Pile:
                    var spot = _game.Pile.Spots[tile];
                    at = _area.center + (new Vector2(spot.X, spot.Y) + Vector2.one * (Pile.TileSize / 2f) - _middle) * (_size / Pile.TileSize);
                    size = _size;
                    break;
                case Place.Out: (at, size) = (InRow(look.Out, body.Slot, Mathf.Max(1, _outCrowd)), look.Out.Size); break;
                default: (at, size) = (InRow(look.Tray, body.Slot, Mathf.Max(look.Tray.Slots, _crowd)), look.Tray.Size); break;
            }
        }

        static Vector2 InRow(TilesLookAsset.Row row, float slot, float count) =>
            row.Middle + new Vector2((slot - (count - 1) / 2) * row.Step * Mathf.Min(1, row.Slots / count), 0);

        // Where it is drawn now. Angle in radians.
        public void Pose(int tile, out Vector2 at, out float size, out float angle)
        {
            Home(tile, out at, out size);
            angle = 0;
            ref var body = ref _bodies[tile];
            if (body.Place == Place.Tray) _shelf.Carry(ref at, ref angle, _tray.Count - 1 - Mathf.RoundToInt(body.Slot));
            if (body.Flown >= body.FlyTime)
            {
                if (body.Place == Place.Pile && body.Fallen < Look.FallTime) at.y -= Look.Fall.Evaluate(body.Fallen / Look.FallTime);
                return;
            }
            float t = Mathf.Max(0, body.Flown / body.FlyTime), way = Look.Fly.Evaluate(t);
            float lean = Look.Lean.Evaluate(t) * Mathf.Deg2Rad * Mathf.Clamp(at.x - body.From.x, -1, 1);
            size = Mathf.LerpUnclamped(body.FromSize, size, way) * (body.Flown < 0 ? 1 : Look.Swell.Evaluate(t));
            at = Vector2.LerpUnclamped(body.From, at, way) - new Vector2(0, Look.Rise.Evaluate(t) * size);
            angle = Mathf.Lerp(body.FromAngle, angle, way) + lean;
        }

        bool Flies(int tile) => _bodies[tile].Flown < _bodies[tile].FlyTime;

        // From wherever it is now, also in the middle of another flight.
        void FlyTo(int tile, Place place, int slot, float time, float delay = 0)
        {
            Pose(tile, out var at, out float size, out float angle);
            ref var body = ref _bodies[tile];
            (body.From, body.FromSize, body.FromAngle, body.Flown, body.FlyTime, body.Place, body.Slot, body.Fallen) = (at, size, angle, -delay, time, place, slot, LongAgo);
            IsAtRest = false;
            _changed = true;
        }

        // For a pigeon. False = it is not in the pile any more.
        public bool Lift(int tile, float time)
        {
            int slot = IndexInOut(tile);
            if (_bodies[tile].Place != Place.Pile || slot < 0) return false;
            FlyTo(tile, Place.Out, slot, time);
            return true;
        }

        public bool IsCarried(int tile) => _bodies[tile].Place == Place.Out && Flies(tile);

        // ---------- what happens

        // All events of one or more actions, in order.
        public void Read(List<TilesEvent> events)
        {
            bool magnet = false, dried = false, wetted = false;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                magnet |= e.Kind == TilesEventKind.Cleared && e.Value == 0;
                dried |= e.Kind == TilesEventKind.InkDried && _game.IsSeen(e.Tile);
                wetted |= e.Kind == TilesEventKind.InkWetted && _game.IsSeen(e.Tile);
            }
            if (magnet) _fx.Play(Sounds.Magnet);
            if (dried) _fx.Play(Sounds.InkDry);
            if (wetted) _fx.Play(Sounds.InkWet);
            int aside = 0;
            for (int i = 0; i < events.Count; i++) Read(events[i], magnet, ref aside);
            _changed = true;
        }

        void Read(TilesEvent e, bool magnet, ref int aside)
        {
            switch (e.Kind)
            {
                case TilesEventKind.Took:
                    _left--;
                    int slot = SlotFor(e.Tile);
                    FlyTo(e.Tile, Place.Tray, slot, magnet ? Look.MagnetTime : _left == 0 ? Look.LastFlyTime : Look.FlyTime);
                    _bodies[e.Tile].LastNote = _left < Lasts ? Lasts - _left : 0;
                    _tray.Insert(slot, e.Tile);
                    if (!magnet) _fx.Play(Sounds.Pick);
                    if (_bodies[e.Tile].Sealed) BreakSeal(e.Tile);
                    break;
                case TilesEventKind.Cleared:
                    _bodies[e.Tile].Leaves = _bodies[e.Second].Leaves = _bodies[e.Third].Leaves = true;
                    _waiting.Add((e.Tile, e.Second, e.Third, e.Value));
                    break;
                case TilesEventKind.SealBroken when e.Second >= 0 && _waiting.Count > 0: _bodies[e.Tile].SealBy = _waiting[^1].A; break;
                case TilesEventKind.Courier when _waiting.Count > 0: _couriers.Add(e.Tile, _waiting[^1].A, e.Value); break;
                case TilesEventKind.StringCut: CutString(e.Tile, e.Second); break;
                case TilesEventKind.EnvelopeOpened:
                    _fx.Play(Sounds.Envelope);
                    _fx.Hit(_fx.Look.Screen.Envelope, Vector2.zero);
                    break;
                case TilesEventKind.Undone or TilesEventKind.PutOut:
                    if (aside++ == 0) _fx.Play(e.Kind == TilesEventKind.Undone ? Sounds.Undo : Sounds.TakeOut);
                    _left++;
                    _tray.Remove(e.Tile);
                    int index = IndexInOut(e.Tile);
                    _bodies[e.Tile].LastNote = 0;
                    FlyTo(e.Tile, index < 0 ? Place.Pile : Place.Out, index, Look.FlyTime, (aside - 1) * Look.PutOutGap);
                    break;
                case TilesEventKind.Shuffled:
                    _fx.Play(Sounds.Shuffle);
                    for (int i = 0; i < _bodies.Length; i++)
                        if (_bodies[i].Place is Place.Pile or Place.Out) _bodies[i].Turned = -_game.Pile.Spots[i].X * Look.TurnGap;
                    IsAtRest = false;
                    break;
                case TilesEventKind.Refused:
                    _bodies[e.Tile].Shaken = 0;
                    _fx.Play(Sounds.Refuse);
                    break;
                case TilesEventKind.Holds: Hop(e.Tile); break;
            }
        }

        public void Hop(int tile) => _bodies[tile].Hopped = 0;

        // As in the game, where cleared stamps are gone: behind the last of its kind, or at the end.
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

        void CutString(int a, int b)
        {
            Pose(a, out var from, out float size, out _);
            Pose(b, out var to, out _, out _);
            _fx.Play(Sounds.String);
            _fx.Shatter(_fx.Look.StringEnds, (from + to) / 2, _fx.Look.Blockers.String, size: size);
            _fx.Hit(_fx.Look.Screen.String, (from + to) / 2);
        }

        void BreakSeal(int tile)
        {
            var look = _fx.Look.Blockers;
            Pose(tile, out var at, out float size, out _);
            (_bodies[tile].Sealed, _bodies[tile].SealBy, _bodies[tile].SealIn) = (false, -1, 0);
            _fx.Play(Sounds.Seal);
            _fx.Shatter(_fx.Look.Wax, at, look.Wax, size: size);
            _fx.Flash(_fx.Look.Glow, at, look.WaxGlow, look.SealFlash);
            _fx.Hit(_fx.Look.Screen.Seal, at);
        }

        void AfterStamp(ClearView.Bundle bundle)
        {
            for (int i = 0; i < _bodies.Length; i++)
                if (_bodies[i].Sealed && _bodies[i].SealBy == bundle.Key) _bodies[i].SealIn = _fx.Look.Blockers.SealAfter;
            _couriers.Send(bundle.Key);
        }

        // How many layers lie over each one, from the top down.
        void CountDepths()
        {
            _changed = false;
            var order = _game.Pile.DrawOrder;
            for (int i = order.Length - 1; i >= 0; i--)
            {
                ref var body = ref _bodies[order[i]];
                int depth = 0;
                if (body.Place == Place.Pile)
                {
                    var over = _game.Pile.CoveredBy(order[i]);
                    for (int j = i + 1; j < order.Length; j++)
                        if (over.Has(order[j]) && _bodies[order[j]].Place == Place.Pile) depth = Mathf.Max(depth, _bodies[order[j]].Depth + 1);
                }
                body.Depth = depth;
            }
        }

        void ShowFreed()
        {
            var order = _game.Pile.DrawOrder;
            int freed = 0;
            for (int i = 0; i < order.Length; i++)
            {
                ref var body = ref _bodies[order[i]];
                if (body.Place != Place.Pile || body.Depth > 0) (body.Uncovered, body.FreedIn) = (body.Depth == 0, 0);
                else if (!body.Uncovered) (body.Uncovered, body.FreedIn) = (true, ++freed * Look.FreedGap);
            }
        }

        // ---------- each frame

        public void Step(float dt)
        {
            if (_changed)
            {
                CountDepths();
                ShowFreed();
            }
            var blockers = _fx.Look.Blockers;
            bool moves = false, sealsWait = false;
            for (int i = 0; i < _bodies.Length; i++) sealsWait |= _bodies[i].SealBy >= 0;
            for (int i = 0; i < _bodies.Length; i++)
            {
                ref var body = ref _bodies[i];
                if (body.Place == Place.Gone) continue;
                bool flew = body.Flown < body.FlyTime;
                (body.Flown, body.Shaken, body.Hopped, body.Nudged, body.Fallen) = (body.Flown + dt, body.Shaken + dt, body.Hopped + dt, body.Nudged + dt, body.Fallen + dt);
                if (body.Flown < body.FlyTime) moves = true;
                else if (flew) Land(i);

                body.Turned += dt;
                if (body.Turned >= Look.TurnTime / 2) body.Face = _game.PictureOf(i);
                moves |= body.Turned < Look.TurnTime || body.Fallen < Look.FallTime;
                if (body.Fallen >= Look.FallHit && body.Fallen < Look.FallTime && _game.Pile.Spots[i].Layer >= _landed)
                {
                    _landed = _game.Pile.Spots[i].Layer + 1;
                    _fx.Play(Sounds.Land);
                }

                bool waits = body.FreedIn > 0;
                if (waits && (body.FreedIn -= dt) <= 0)
                {
                    Hop(i);
                    _fx.Play(Sounds.Freed);
                }
                if (!waits) body.Shade = Mathf.MoveTowards(body.Shade, body.Depth, dt / Look.LightTime * Mathf.Max(1, Mathf.Abs(body.Shade - body.Depth))); // one from deep down too

                var blocker = _game.BlockerOn(i);
                body.Shut = Mathf.MoveTowards(body.Shut, _game.IsClosed(i) ? 1 : 0, dt / blockers.OpenTime);
                body.Inked = Mathf.MoveTowards(body.Inked, blocker == Blocker.Ink ? 1 : 0, dt / blockers.InkTime);
                body.Wet = Mathf.MoveTowards(body.Wet, _game.IsWet(i) ? 1 : 0, dt / blockers.InkTime);
                if (!sealsWait) body.Drop = Mathf.MoveTowards(body.Drop, _game.OpensSeal(i) ? 1 : 0, dt / blockers.WaxDropTime);
                if (blocker == Blocker.Seal) body.Sealed = true;
                else if (body.Sealed && (body.SealBy < 0 || (body.SealIn > 0 && (body.SealIn -= dt) <= 0))) BreakSeal(i);
                moves |= body.Sealed && body.SealBy >= 0;
            }
            for (int i = 0; i < _waiting.Count; i++)
                if (TryPack(_waiting[i])) _waiting.RemoveAt(i--);
            _clears.Step(dt);
            _couriers.Step(dt);
            _shelf.Step(dt, _game.Slots - _game.Tray.Count, _game.Result == Result.Playing);

            float slide = Look.SlideSpeed * dt;
            for (int i = 0; i < _tray.Count; i++) Slide(_tray[i], i, slide);
            for (int i = 0; i < _game.Out.Count; i++) Slide(_game.Out[i], i, slide);
            _crowd = Mathf.MoveTowards(_crowd, _tray.Count, slide);
            _outCrowd = Mathf.MoveTowards(_outCrowd, _game.Out.Count, slide);
            IsAtRest = !moves && _waiting.Count == 0 && _clears.IsAtRest && _couriers.IsAtRest;
        }

        void Slide(int tile, int slot, float most) => _bodies[tile].Slot = Mathf.MoveTowards(_bodies[tile].Slot, slot, most);

        void Land(int tile)
        {
            ref var body = ref _bodies[tile];
            if (body.Place != Place.Tray) return;
            int slot = _tray.IndexOf(tile);
            Nudge(slot - 1, -1);
            Nudge(slot + 1, 1);
            Home(tile, out var at, out _);
            var screen = _fx.Look.Screen;
            bool last = _left == 0 && body.LastNote == Lasts;
            _fx.Hit(last ? screen.LastThree : _shelf.IsAlarmed ? screen.LastSlot : screen.Land, at);
            if (body.LastNote > 0) _fx.Play(Sounds.LastThree, body.LastNote - 1);
            else _fx.Play(IsPair(slot - 1, tile) || IsPair(slot + 1, tile) ? Sounds.Pair : Sounds.Land);
        }

        void Nudge(int slot, int way)
        {
            if (slot >= 0 && slot < _tray.Count) (_bodies[_tray[slot]].Nudged, _bodies[_tray[slot]].NudgedTo) = (0, way);
        }

        bool IsPair(int slot, int tile) => slot >= 0 && slot < _tray.Count && !Flies(_tray[slot]) && _bodies[_tray[slot]].Face == _bodies[tile].Face;

        // Once all three have landed.
        bool TryPack((int A, int B, int C, int Express) clear)
        {
            var (a, b, c, express) = clear;
            if (Flies(a) || Flies(b) || Flies(c)) return false;
            Home(a, out var atA, out float size);
            Home(b, out var atB, out _);
            Home(c, out var atC, out _);
            _clears.Add(new ClearView.Bundle { Key = a, Express = express, Face = _fx.Look.Faces[_bodies[a].Face], A = atA, B = atB, C = atC, Size = size, IsGold = _game.KindOf(a) == TileLevel.GoldKind });
            Leave(a);
            Leave(b);
            Leave(c);
            return true;
        }

        void Leave(int tile)
        {
            _bodies[tile].Place = Place.Gone;
            _tray.Remove(tile);
        }

        public void Draw()
        {
            _painter.transform.SetLocalPositionAndRotation(_painter.Place(_fx.Screen.Shift), Quaternion.Euler(0, 0, _fx.Screen.Roll));
            var white = Vector2.one;
            _fx.Draw(_fx.Look.Mat, _fx.Look.MatAt, white, Color.white);
            _shelf.Draw(Mathf.Max(_game.Tray.Count, _tray.Count));
            var order = _game.Pile.DrawOrder;
            for (int i = 0; i < order.Length; i++)
            {
                if (_bodies[order[i]].Place != Place.Pile || Flies(order[i])) continue;
                DrawStamp(order[i]);
                DrawString(order[i]);
            }
            for (int i = 0; i < _game.Out.Count; i++) if (_bodies[_game.Out[i]].Place == Place.Out && !Flies(_game.Out[i])) DrawStamp(_game.Out[i]);
            for (int i = 0; i < _tray.Count; i++) if (!Flies(_tray[i])) DrawStamp(_tray[i]);
            _clears.DrawBag();
            _fx.Under.Draw(_painter);
            _clears.Draw();
            for (int i = 0; i < _bodies.Length; i++) if (_bodies[i].Place != Place.Gone && Flies(i)) DrawStamp(i); // over all that rest
            _couriers.Draw();
            _fx.DrawShards();
            _fx.Over.Draw(_painter);
        }

        void DrawStamp(int tile)
        {
            ref var body = ref _bodies[tile];
            var look = _fx.Look;
            Pose(tile, out var at, out float length, out float angle);
            var size = Vector2.one * length;
            if (!Flies(tile) && body.Place != Place.Pile) size *= Juice.Stretched(Look.LandDepth * Juice.Wobble((body.Flown - body.FlyTime) / Look.LandTime));
            if (body.Turned is >= 0 and var turned && turned < Look.TurnTime) size.x *= Mathf.Max(0.02f, Look.Turn.Evaluate(turned / Look.TurnTime));
            if (body.Hopped < Look.HopTime) at.y -= Look.Hop.Evaluate(body.Hopped / Look.HopTime) * length;
            at.x += Look.ShakeWidth * length * Juice.Wobble(body.Shaken / Look.ShakeTime);
            at.x -= Look.NudgeWidth * length * body.NudgedTo * Juice.Wobble(body.Nudged / Look.NudgeTime); // Wobble begins below 0

            var color = ShadeOf(body.Shade);
            if (body.Place == Place.Pile) color *= _shelf.Dark;
            _fx.DrawOnStamp(look.Faces[body.Face], at, size, color, angle);
            if (body.Inked > 0)
            {
                _fx.DrawOnStamp(look.InkDry, at, size, color.Faded(body.Inked * (1 - body.Wet)), angle);
                if (body.Wet > 0) _fx.DrawOnStamp(look.InkWet, at, size * look.Blockers.InkSwell.Evaluate(body.Wet), color.Faded(body.Wet), angle);
            }
            if (body.Shut > 0)
            {
                float open = 1 - body.Shut;
                if (open < 0.25f) _fx.DrawOnStamp(look.Envelope, at, size, color, angle);
                else _fx.DrawOnStamp(look.EnvelopeOpen, at + new Vector2(0, look.Blockers.OpenFall.Evaluate(open) * length), size, color.Faded(look.Blockers.OpenFade.Evaluate(open)), angle);
            }
            if (body.Sealed) _fx.DrawOnStamp(look.Seal, at, size * look.Blockers.SealSize, color, angle);
            if (body.Drop > 0) _fx.DrawOnStamp(look.WaxDrop, at + look.WaxDropAt * size, size * body.Drop, color, angle);
            if (body.Face == look.Faces.Length - 1 && body.Shut <= 0) _fx.DrawOnStamp(look.GoldLight, at, size, Color.white.Faded(look.Gold.Sparkle.Loop(Time.time + tile, look.Gold.SparkleTime) * color.g), angle, true);
        }

        // Over both halves, so with the one that is drawn later.
        void DrawString(int tile)
        {
            if (_game.BlockerOn(tile) != Blocker.String) return;
            int other = _game.Pile.Partner(tile);
            var (a, b) = (_game.Pile.Spots[other], _game.Pile.Spots[tile]);
            if (a.Y > b.Y || a.X > b.X || _bodies[other].Place != Place.Pile || Flies(other)) return;
            Pose(tile, out var at, out float size, out _);
            Pose(other, out var from, out _, out _);
            var color = ShadeOf(Mathf.Max(_bodies[tile].Shade, _bodies[other].Shade)) * _shelf.Dark;
            _fx.DrawOnStamp(a.Y == b.Y ? _fx.Look.StringAcross : _fx.Look.StringDown, (at + from) / 2, Vector2.one * size, color);
        }

        Color ShadeOf(float depth)
        {
            var shades = _fx.Look.Shades;
            int low = Mathf.Min((int)depth, shades.Length - 1);
            return Color.Lerp(shades[low], shades[Mathf.Min(low + 1, shades.Length - 1)], depth - low);
        }
    }
}
