using System.Collections.Generic;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using TMPro;
using UnityEngine;

namespace Gamebox.Match3
{
    // The board as the player sees it: cells, selection, pieces and effects. It only reads the simulation.
    public class BoardView : MonoBehaviour
    {
        struct Beam { public Vector2 From, Dir; public Color Color; public float Length; }
        struct Bolt { public Vector2 From, To; public Color Color; public float Age; } // a colour ball's beam
        struct Drop { public PieceType Type; public PieceColor? Color; public Vector2 At; public float Age; } // a collected piece
        struct Ooze { public Vector2 From; public Piece Eaten; public float Start; } // From = cells to where a new slime comes from
        struct Swell { public Cell At; public Vector2 Shift; public int Id; public float Age; } // a fired bomb; Shift = cells from At to where it was hit
        struct Merge { public ComboStarted Combo; public float Age; } // two bonuses that melt together

        [SerializeField] LookAsset _look;
        [SerializeField] Painter _painter;
        [SerializeField] ParticleSystem _grains;
        [SerializeField] TextMeshPro _pointsLabel; // copied for each number
        [SerializeField] SpriteMask _mask;

        readonly Flashes _under = new(), _over = new(); // drawn under and over the pieces
        readonly List<Beam> _beams = new();
        readonly List<Bolt> _bolts = new();
        readonly List<Swell> _swells = new();
        readonly List<Merge> _merges = new();
        readonly List<Drop> _drops = new();
        readonly Dictionary<Piece, Ooze> _oozes = new(); // by the new slime
        readonly List<(TextMeshPro Text, int Points)> _labels = new(); // and the number each shows
        readonly Color[] _mix2 = new Color[2], _mix3 = new Color[3], _mix4 = new Color[4]; // kept, so that a burst makes no garbage
        FloatingPoints _points;
        Squish _squish;
        Match3Asset _game;
        Simulation _sim;
        float _time, _shakeAge;

        public void Show(Simulation sim, Match3Asset game)
        {
            (_sim, _game) = (sim, game);
            (_time, _shakeAge) = (0, _game.Screen.ShakeTime);
            _under.Clear(); _over.Clear(); _beams.Clear(); _bolts.Clear(); _swells.Clear(); _merges.Clear(); _drops.Clear(); _oozes.Clear();
            _grains.Clear();
            _points = new FloatingPoints(_look, game.Score, sim.Board.Size);
            _squish = new Squish(game.Movement);
            _mask.transform.localScale = Vector3.one * (sim.Board.Size + 0.15f); // the inside of the panel: halos at its edge stay whole
        }

        // Null outside of the board.
        public Cell? CellAt(Vector2 world)
        {
            var at = (Vector2)transform.InverseTransformPoint(world);
            float half = _sim.Board.Size / 2f;
            var cell = new Cell(Mathf.FloorToInt(half - at.y), Mathf.FloorToInt(at.x + half));
            return _sim.Board.InBounds(cell) ? cell : null;
        }

        public Vector3 WorldOf(Cell cell) => transform.TransformPoint(_painter.Place(Middle(cell)));

        static Vector2 Middle(Cell at) => new(at.Col, at.Row);
        static Vector2 Middle(Cell at, PieceType type) => ToUnity(type.Middle(at));
        static Vector2 ToUnity(System.Numerics.Vector2 v) => new(v.X, v.Y);

        // Call after each simulation step: everything runs in game time, effects start from that step's events.
        public void Step(float dt)
        {
            _squish.Step(_sim.Board, dt);
            for (int i = 0; i < _swells.Count; i++) { var s = _swells[i]; s.Age += dt; _swells[i] = s; }
            for (int i = _merges.Count - 1; i >= 0; i--) // kept until its pieces are gone: they are not drawn themselves
            {
                var m = _merges[i];
                m.Age += dt;
                _merges[i] = m;
                if (m.Age >= Mathf.Max(_game.Combos.Rules.MergeTime, _game.Movement.Rules.DeathTime)) _merges.RemoveAt(i);
            }
            StepEffects(dt);
            if (_sim.Events.Count > 0) _points.Read(_sim.Events);
            foreach (var e in _sim.Events) Read(e);
            for (int i = 0; i < _sim.Flyers.Count; i++) // a foreach over the interface makes garbage
                if (Random.value < _game.Particles.DustRate * dt) Burst(ToUnity(_sim.Flyers[i].Pos), 1, _game.Particles.DustSpeed, Mix(_look.Gold, Color.white, _look.Core));
        }

        void Read(SimEvent e)
        {
            switch (e)
            {
                case Killed { Type: { Collect: true } } k:
                    _drops.Add(new Drop { Type = k.Type, Color = k.Color, At = Middle(k.Cell, k.Type) });
                    Flare(Middle(k.Cell, k.Type), _look.Gold);
                    break;
                case Spread s: _oozes[_sim.Board[s.To]] = new Ooze { From = Middle(s.From) - Middle(s.To), Eaten = s.Eaten, Start = _time }; break;
                case Recolored r:
                    Pop(Middle(r.Cell), 0, _look.ColorOf(r.Color));
                    Burst(Middle(r.Cell), _game.Particles.ChipCount, _game.Particles.BurstSpeed, _look.Colors);
                    break;
                case Killed { Cell: { Row: >= 0 } } k: // not above the board
                    foreach (var c in k.Type.CellsFrom(k.Cell)) Break(Middle(c), _game.Particles.BurstCount, k.Type, k.Color);
                    if (k.Type.IsLarge) Celebrate(Middle(k.Cell, k.Type), Mathf.Max(k.Type.Width, k.Type.Height));
                    break;
                case Damaged d:
                    Break(Middle(d.Cell), _game.Particles.ChipCount, d.Type, null);
                    if (Nearest(d) is { } hit) _squish.Jolt(hit);
                    break;
                case Fired { Effect: Effect.Bomb } f: _swells.Add(new Swell { At = f.Cell, Shift = ShiftOf(f.Cell), Id = f.Id }); break;
                case ComboStarted c: _merges.Add(new Merge { Combo = c }); break;
                case Launched l: Launch(l); break;
                case Exploded x: Explode(x); break;
                case Transformed t: Appear(t.Cell); break;
                case FinaleBonus f: Appear(f.Cell); break;
                case Painted p: Splash(p); break;
                case Zapped z: _bolts.Add(new Bolt { From = Middle(z.From), To = ToUnity(z.At), Color = _look.ColorOf(z.Color) }); break;
                case Dropped d: Celebrate(Middle(d.Cell), 1); break; // a new bonus appears
            }
        }

        // The rest was played without being shown: what waited for its events is over.
        public void Skip() { _swells.Clear(); _merges.Clear(); }

        // What does not depend on the board; also finishes when the game is over and the simulation stands still.
        public void StepEffects(float dt)
        {
            _time += dt;
            _shakeAge += dt;
            _points.Step(dt);
            _under.Step(dt);
            _over.Step(dt);
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var d = _drops[i];
                d.Age += dt;
                _drops[i] = d;
                if (DropAt(d).y > _game.Blockers.DropDepth) _drops.RemoveAt(i);
            }
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var b = _bolts[i];
                b.Age += dt;
                _bolts[i] = b;
                if (b.Age >= _game.Bonuses.ZapTime) _bolts.RemoveAt(i);
            }
            // Beams fly at the destroyers' speed, and on past the edge until their trail has left the board too.
            for (int i = _beams.Count - 1; i >= 0; i--)
            {
                var b = _beams[i];
                bool inside = OnBoard(b.From + b.Dir * b.Length);
                b.Length += _game.Bonuses.Rules.RocketSpeed * dt;
                _beams[i] = b;
                var head = b.From + b.Dir * b.Length;
                if (OnBoard(head))
                {
                    if (Random.value < _game.Particles.SparkRate * dt) Burst(head, 1, _game.Particles.SparkSpeed, Mix(b.Color, Color.Lerp(b.Color, Color.white, 0.6f)));
                }
                else if (inside) Burst(head, _game.Particles.BurstCount, _game.Particles.BurstSpeed / 2, Mix(b.Color, Color.white));
                else if (!OnBoard(b.From + b.Dir * (b.Length - _game.Bonuses.TrailLength))) _beams.RemoveAt(i);
            }
        }

        bool OnBoard(Vector2 at) => at.x >= -0.5f && at.y >= -0.5f && at.x <= _sim.Board.Size - 0.5f && at.y <= _sim.Board.Size - 0.5f;

        Vector2 DropAt(Drop d) => d.At + new Vector2(0, d.Age * (d.Age * _game.Blockers.DropFall / 2 - _game.Blockers.DropHop));

        void Glow(Flashes list, Vector2 at, Color color, float from, float to, float life, bool light = true) =>
            list.Add(_look.Glow, at, color, from, to, life, light);

        void Ring(Vector2 at, float from, float to) =>
            _over.Add(_look.Ring, at, Color.white, from / _look.RingRadius, to / _look.RingRadius, _game.Bonuses.BlastTime);

        void Break(Vector2 at, int grains, PieceType type, PieceColor? color)
        {
            var shards = _look.Of(type).Shards;
            if (shards.Length > 0)
            {
                Pop(at, 0, shards[0]);
                Burst(at, grains, _game.Particles.BurstSpeed, shards);
            }
            else Pop(at, grains, color == null && type.IsBonus ? _look.Gold : _look.ColorOf(color));
        }

        void Pop(Vector2 at, int grains, Color color)
        {
            Glow(_under, at, color.Faded(_game.Destruction.MatchFlashAlpha), _game.Destruction.MatchFlashSize / 2, _game.Destruction.MatchFlashSize, _game.Destruction.MatchFlashTime);
            Burst(at, grains, _game.Particles.BurstSpeed, Mix(color, color, Color.Lerp(color, Color.white, 0.45f), Color.white));
        }

        void Launch(Launched l)
        {
            for (int side = -l.Reach; side <= l.Reach; side++)
            {
                if (l.Row && _sim.Board.InBounds(new(l.Cell.Row + side, l.Cell.Col))) Shoot(new(l.Cell.Col, l.Cell.Row + side), Vector2.right, _look.Gold);
                if (l.Column && _sim.Board.InBounds(new(l.Cell.Row, l.Cell.Col + side))) Shoot(new(l.Cell.Col + side, l.Cell.Row), Vector2.up, _look.Gold);
            }
        }

        // A candy turned into a bonus.
        void Appear(Cell cell)
        {
            Flare(Middle(cell), _look.Gold);
            Burst(Middle(cell), _game.Particles.ChipCount, _game.Particles.BurstSpeed, _look.Colors);
        }

        void Shoot(Vector2 at, Vector2 dir, Color color)
        {
            _beams.Add(new Beam { From = at, Dir = dir, Color = color });
            _beams.Add(new Beam { From = at, Dir = -dir, Color = color });
            Flare(at, color);
        }

        void Flare(Vector2 at, Color color)
        {
            Glow(_over, at, color, _game.Bonuses.BeamFlashSize / 2, _game.Bonuses.BeamFlashSize, _game.Bonuses.BeamFlashTime);
            Glow(_over, at, Color.white, _game.Bonuses.BeamFlashSize / 2, _game.Bonuses.BeamFlashSize / 4, _game.Bonuses.BeamFlashTime);
        }

        // The ring grows from one cell to the edge of the blast.
        void Explode(Exploded blast)
        {
            int swell = _swells.FindIndex(s => s.Id == blast.Id);
            if (swell >= 0) _swells.RemoveAt(swell);
            _shakeAge = 0;
            var at = Middle(blast.Cell);
            float width = 2 * blast.Radius + 1, flash = _game.Bonuses.BlastFlashSize * width, core = _game.Bonuses.BlastCoreSize * width;
            Glow(_over, at, _look.BlastGlow, flash / 2, flash, _game.Bonuses.BlastFlashTime);
            Glow(_over, at, _look.Core, core, core / 2, _game.Bonuses.BlastCoreTime);
            Ring(at, 1, width);
            Burst(at, _game.Particles.BlastCount, _game.Particles.BlastSpeed, Mix(_look.Ember, _look.Core, _look.BlastGlow));
        }

        void Splash(Painted p)
        {
            var (at, color) = (Middle(p.Cell), _look.ColorOf(p.Color));
            Glow(_under, at, color, _game.Bonuses.SplashSize / 3, _game.Bonuses.SplashSize, _game.Bonuses.SplashTime, light: false);
            Glow(_over, at, color, _game.Bonuses.SplashSize / 3, _game.Bonuses.SplashSize, _game.Bonuses.SplashTime);
            Burst(at, _game.Particles.BlastCount, _game.Particles.BlastSpeed, Mix(color, color, Color.Lerp(color, Color.white, 0.4f)));
            foreach (var cell in p.Cells) Burst(Middle(cell), _game.Particles.ChipCount, _game.Particles.BurstSpeed / 2, Mix(color, color));
        }

        // A golden flash, a ring that grows to twice the size, and sugar of all colours.
        void Celebrate(Vector2 at, float size)
        {
            Flare(at, _look.Gold);
            Ring(at, size / 2, size * 2);
            Burst(at, _game.Particles.BlastCount, _game.Particles.BurstSpeed, _look.Colors);
        }

        // Each grain gets a random one of the colours.
        void Burst(Vector2 at, int count, float speed, Color[] colors) => _grains.Burst(_painter.Place(at), count, speed, _game.Particles.Grain, colors);

        // Good until the next one of as many colours.
        Color[] Mix(Color a, Color b) { (_mix2[0], _mix2[1]) = (a, b); return _mix2; }
        Color[] Mix(Color a, Color b, Color c) { (_mix3[0], _mix3[1], _mix3[2]) = (a, b, c); return _mix3; }
        Color[] Mix(Color a, Color b, Color c, Color d) { (_mix4[0], _mix4[1], _mix4[2], _mix4[3]) = (a, b, c, d); return _mix4; }

        // The damaged piece may be falling, with its cell further down: the nearest of its type.
        Piece Nearest(Damaged d)
        {
            Piece best = null;
            float distance = float.MaxValue;
            foreach (var (at, p) in _sim.Board.Pieces(d.Type.Layer))
            {
                float off = Mathf.Abs(at.Row + p.Offset.Y - d.Cell.Row);
                if (at.Col == d.Cell.Col && p.Type.Id == d.Type.Id && off < distance) (best, distance) = (p, off);
            }
            return best;
        }

        // A falling or sliding bomb is hit between cells: how far from the middle of the cell it is drawn.
        Vector2 ShiftOf(Cell at)
        {
            foreach (var c in _sim.Board.Cells)
            {
                if (_sim.Board[c] is not { State: PieceState.Dying, Type: { Effect: Effect.Bomb } } bomb) continue;
                var shift = Middle(c) - Middle(at) + ToUnity(bomb.Offset);
                if (Mathf.Abs(shift.x) <= 0.5f && Mathf.Abs(shift.y) <= 0.5f) return shift;
            }
            return Vector2.zero;
        }

        // For cheats: framed cells, and the piece that a click would place.
        public IReadOnlyList<Cell> Framed { get; set; } = System.Array.Empty<Cell>();
        public (PieceType Type, PieceColor? Color, Cell At)? Ghost { get; set; }

        // A possible swap to show (a bonus to tap: both cells are its own), and for how long it is shown already.
        public ((Cell A, Cell B) Swap, float Age)? Hint { get; set; }

        Vector2 Lean(Cell at)
        {
            if (Hint is not var ((a, b), age) || (at != a && at != b)) return Vector2.zero;
            return new Vector2(b.Col - a.Col, b.Row - a.Row) * ((at == a ? 1 : -1) * _game.Hints.HintLean * Juice.Lean(age, _game.Hints.HintLeanTime, _game.Hints.HintPause));
        }

        // pulse = seconds the selected piece has been selected.
        public void Draw(Cell? selected, float pulse)
        {
            _painter.transform.localPosition = Shake();
            _painter.Begin(_sim.Board.Size, _sim.Board.Size);
            float middle = (_sim.Board.Size - 1) / 2f;
            _painter.Draw(_look.Board, new Vector2(middle, middle), Vector2.one * (_sim.Board.Size + 2 * _look.BoardMargin), Color.white);
            if (selected is { } s) _painter.Draw(_look.Selection, Middle(s), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);

            _painter.Clipped = true; // pieces that come in above the board stay hidden
            _under.Draw(_painter);
            for (var layer = Layer.Bottom; layer <= Layer.Cover; layer++)
                foreach (var (at, p) in _sim.Board.Pieces(layer)) DrawPiece(p, at, layer == Layer.Main && selected == at ? pulse : -1);
            foreach (var swell in _swells) DrawSwell(swell);
            foreach (var merge in _merges) DrawMerge(merge);
            foreach (var b in _beams) DrawBeam(b.From + b.Dir * Mathf.Max(0, b.Length - _game.Bonuses.TrailLength), b.From + b.Dir * b.Length, b.Color);
            foreach (var b in _bolts) // the head gets there in the first half of the time, the tail in the second
                DrawBeam(Vector2.Lerp(b.From, b.To, 2 * b.Age / _game.Bonuses.ZapTime - 1), Vector2.Lerp(b.From, b.To, 2 * b.Age / _game.Bonuses.ZapTime), b.Color);
            for (int i = 0; i < _sim.Flyers.Count; i++) DrawFlyer(_sim.Flyers[i]);

            for (int i = 0; i < Framed.Count; i++) _painter.Draw(_look.Selection, Middle(Framed[i]), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);
            if (Ghost is var (type, color, over)) DrawSprite(_look.SpriteOf(type, color), Middle(over, type), new Vector2(type.Width, type.Height) * _look.PieceSize, Color.white.Faded(0.6f));

            _painter.Clipped = false; // bursts, flashes and points may fly over the rim
            _over.Draw(_painter);
            foreach (var d in _drops) DrawSprite(_look.SpriteOf(d.Type, d.Color), DropAt(d), Vector2.one * (_look.PieceSize * Mathf.Min(_game.Blockers.DropScale, 1 + d.Age)), Color.white);
            _painter.End();
            DrawPoints();
        }

        Vector2 Shake()
        {
            if (_shakeAge >= _game.Screen.ShakeTime) return Vector2.zero;
            float turn = _shakeAge * _game.Screen.ShakeTurn;
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (_game.Screen.ShakeSize * (1 - _shakeAge / _game.Screen.ShakeTime) * Mathf.Sin(_shakeAge * _game.Screen.ShakeSpeed));
        }

        // size = the piece's body, without its shadow and halo.
        void DrawSprite(Sprite sprite, Vector2 at, Vector2 size, Color color, float angle = 0, bool light = false) =>
            _painter.Draw(sprite, at, size * _look.SpriteReach, color, angle, light);

        void DrawPiece(Piece p, Cell at, float pulse)
        {
            var type = p.Type;
            var offset = ToUnity(p.Offset);
            float size = _look.PieceSize, alpha = 1, t = p.Progress;
            // The rules move swaps and reshuffles at an even speed; draw them eased in and out on the same remaining path.
            if (p.State is PieceState.Swapping or PieceState.Shuffling && t < 1) offset *= (1 - t * t * (3 - 2 * t)) / (1 - t);
            bool oozes = _oozes.TryGetValue(p, out var ooze) && p.State != PieceState.Dying;
            if (oozes && _time - ooze.Start >= _game.Blockers.OozeTime) oozes = !_oozes.Remove(p);
            if (p.State == PieceState.Growing && !oozes) size *= Juice.PopIn(t, _game.Movement.GrowOvershoot);
            if (p.State == PieceState.Dying)
            {
                if (type.Effect is Effect.Bomb or Effect.Fly || type.Collect || Merges(at)) return; // drawn as a swell, a flyer, a drop or a merge
                float pop = _game.Destruction.DeathPopPart, gone = (t - pop) / (1 - pop);
                if (t < pop) size *= Mathf.Lerp(1, _game.Destruction.DeathPopScale, t / pop);
                else (size, alpha) = (size * _game.Destruction.DeathPopScale * (1 - gone), 1 - gone);
            }
            if (pulse >= 0) size *= 1 + _game.Movement.PulseAmount * Mathf.Sin(pulse * _game.Movement.PulseSpeed);
            if (type.IsBonus && Hint is var (tap, shown) && tap.A == at && tap.B == at) size *= 1 + _game.Hints.HintPulse * Mathf.Sin(shown * _game.Hints.HintPulseSpeed);
            var center = Middle(at, type) + offset;
            if (type.Layer == Layer.Main) center += Lean(at);
            var (scale, drop) = _squish.Of(p);
            var span = (new Vector2(type.Width, type.Height) - Vector2.one * (1 - _look.PieceSize)) / _look.PieceSize; // 1 for a single cell
            scale *= span;
            center.y += drop * size * span.y;
            if (oozes)
            {
                float k = (_time - ooze.Start) / _game.Blockers.OozeTime;
                DrawSprite(_look.SpriteOf(ooze.Eaten.Type, ooze.Eaten.Color), center, Vector2.one * (_look.PieceSize * (1 - k)), Color.white.Faded(1 - k));
                center += ooze.From * ((1 - k) * (1 - k));
                var along = Juice.Stretched(_game.Blockers.OozeStretch * Mathf.Sin(Mathf.PI * k));
                scale *= ooze.From.x != 0 ? new Vector2(along.y, along.x) : along;
            }
            if (type.Act == Act.Spread) scale *= Juice.Stretched(_game.Blockers.SlimeWobble * Mathf.Sin(_time * _game.Blockers.SlimeSpeed + at.Row * 2 + at.Col));
            if (type.Layer == Layer.Bottom) scale *= Juice.Stretched(_game.Blockers.JellyWobble * Mathf.Sin(_time * _game.Blockers.JellySpeed + at.Row + at.Col));
            var tint = Color.white.Faded(alpha);
            DrawSprite(_look.SpriteOf(type, p.Color, (float)p.Hp / type.Hp), center, scale * size, tint);
            if (_look.CracksOf(type, p.Hp) is { } cracks) DrawSprite(cracks, center, scale * size, tint);
            float light = LightOf(p, at);
            if (light > 0 && _look.LightOf(type, p.Color) is { } lit) DrawSprite(lit, center, scale * size, Color.white.Faded(light), light: true);
        }

        // How bright the light part of a bonus or chameleon is now.
        float LightOf(Piece p, Cell at)
        {
            var type = p.Type;
            if (type.IsBonus && !type.IsRocket) return _game.Bonuses.HeatAmount * (0.5f + 0.5f * Mathf.Sin(_time * _game.Bonuses.HeatSpeed));
            if (type.Act == Act.Recolor && p.State == PieceState.Idle && !_sim.Board.IsHeld(at)) return Warning(type) * (0.5f + 0.5f * Mathf.Sin(_time * _game.Blockers.WarnSpeed));
            if (!type.IsRocket || p.State == PieceState.Dying) return 0;
            float glint = _time / _game.Bonuses.GlintTime % 1 / _game.Bonuses.GlintSweep;
            return glint < 1 ? _game.Bonuses.GlintAlpha * Mathf.Sin(Mathf.PI * glint) : 0;
        }

        // 0..1: how near its next turn is.
        float Warning(PieceType type)
        {
            float left = _sim.UntilTurn(type);
            return _sim.Limit == Limit.Time ? Mathf.Max(0, 1 - left / _game.Blockers.WarnTime) : left <= 1 ? _game.Blockers.WarnByMoves : 0;
        }

        // Until its blast a fired bomb swells and its fire flares.
        void DrawSwell(Swell s)
        {
            float t = Mathf.Min(1, s.Age / _game.Bonuses.Rules.BombDelay);
            var size = Vector2.one * (_look.PieceSize * Mathf.Lerp(1, _game.Bonuses.SwellScale, t));
            var at = Middle(s.At) + s.Shift * (1 - t);
            var bomb = _sim.Types["bomb"];
            _painter.Draw(_look.Glow, at, Vector2.one * _game.Bonuses.SwellGlowSize, _look.BlastGlow.Faded(t), light: true);
            DrawSprite(_look.SpriteOf(bomb, null), at, size, Color.white);
            if (_look.LightOf(bomb, null) is { } lit) DrawSprite(lit, at, size, Color.white, light: true);
            _painter.Draw(_look.Glow, at, size, _look.Core.Faded(t * t * 0.6f), light: true);
        }

        bool Merges(Cell at)
        {
            for (int i = 0; i < _merges.Count; i++)
                if (_merges[i].Combo.At == at || _merges[i].Combo.From == at) return true;
            return false;
        }

        // Both slide into the cell where the combo fires, and grow in a glow.
        void DrawMerge(Merge m)
        {
            float t = m.Age / _game.Combos.Rules.MergeTime;
            if (t >= 1) return;
            var at = Middle(m.Combo.At);
            var size = Vector2.one * (_look.PieceSize * Mathf.Lerp(1, _game.Combos.MergeScale, t));
            _painter.Draw(_look.Glow, at, Vector2.one * _game.Combos.MergeGlowSize, _look.BlastGlow.Faded(t), light: true);
            DrawSprite(_look.SpriteOf(m.Combo.Other, null), Vector2.Lerp(Middle(m.Combo.From), at, t * t), size, Color.white);
            DrawSprite(_look.SpriteOf(m.Combo.Dragged, null), at, size, Color.white);
        }

        void DrawFlyer(Flyer f)
        {
            float flap = Mathf.Lerp(_game.Bonuses.FlapNarrow, 1, 0.5f + 0.5f * Mathf.Cos(_time * _game.Bonuses.FlapSpeed));
            var at = ToUnity(f.Pos) + new Vector2(0, Mathf.Sin(_time * _game.Bonuses.FlySwaySpeed) * _game.Bonuses.FlySway);
            _painter.Draw(_look.Glow, at, Vector2.one * _game.Bonuses.FlyGlowSize, _look.Gold, light: true);
            if (f.Cargo != null) DrawSprite(_look.SpriteOf(f.Cargo, null), at + new Vector2(0, _game.Combos.CargoDrop), Vector2.one * (_look.PieceSize * _game.Combos.CargoSize), Color.white);
            DrawSprite(_look.SpriteOf(_sim.Types["butterfly"], null), at, new Vector2(flap, 1) * (_look.PieceSize * _game.Bonuses.FlySize), Color.white, Mathf.Clamp(f.Way.X, -1, 1) * _game.Bonuses.FlyLean);
        }

        // A white-hot head with a glowing trail back to the tail.
        void DrawBeam(Vector2 tail, Vector2 head, Color color)
        {
            var way = head - tail;
            float angle = Mathf.Atan2(way.y, way.x);
            _painter.Draw(_look.Streak, (head + tail) / 2, new Vector2(way.magnitude, _game.Bonuses.BeamWidth), color, angle, true);
            _painter.Draw(_look.Glow, head, Vector2.one * _game.Bonuses.BeamHead, color, light: true);
            _painter.Draw(_look.Streak, (head + tail) / 2, new Vector2(way.magnitude, _game.Bonuses.BeamCoreWidth), Color.white, angle, true);
            _painter.Draw(_look.Glow, head, Vector2.one * _game.Bonuses.BeamCoreHead, Color.white, light: true);
        }

        void DrawPoints()
        {
            for (int i = 0; i < Mathf.Max(_labels.Count, _points.Labels.Count); i++)
            {
                if (i == _labels.Count) _labels.Add((Instantiate(_pointsLabel, _painter.transform), -1));
                var (text, points) = _labels[i];
                bool shown = i < _points.Labels.Count;
                if (text.gameObject.activeSelf != shown) text.gameObject.SetActive(shown);
                if (!shown) continue;
                var l = _points.Labels[i];
                float t = l.Quiet / _game.Score.PointsLife;
                text.transform.localPosition = _painter.Place(l.At - new Vector2(0, _game.Score.PointsRise * t * (2 - t)));
                text.transform.localScale = Vector3.one * _game.Score.Bounce(l.Age, -_game.Score.PointsBounce);
                if (points != l.Points)
                {
                    text.SetText("{0}", l.Points);
                    _labels[i] = (text, l.Points);
                }
                text.color = l.Color.Faded(1 - t * t * t);
            }
        }
    }
}
