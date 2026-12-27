using System.Collections.Generic;
using Gamebox.Match3.Rules;
using TMPro;
using UnityEngine;

namespace Gamebox.Match3
{
    // The board as the player sees it: cells, selection, pieces and effects. It only reads the simulation.
    public class BoardView : MonoBehaviour
    {
        // A light that fades out, growing from the first to the second size.
        struct Flash { public Sprite Sprite; public Vector2 At; public Color Color; public float From, To, Life, Age; public bool Light; }
        struct Beam { public Vector2 From, Dir; public Color Color; public float Length; }
        struct Bolt { public Vector2 From, To; public Color Color; public float Age; } // a colour ball's beam
        struct Drop { public PieceType Type; public PieceColor? Color; public Vector2 At; public float Age; } // a collected piece
        struct Ooze { public Vector2 From; public Piece Eaten; public float Start; } // From = cells to where a new slime comes from
        struct Swell { public Cell At; public Vector2 Shift; public PieceColor? Color; public float Age; } // a fired bomb; Shift = cells from At to where it was hit

        [SerializeField] LookAsset _look;
        [SerializeField] Painter _painter;
        [SerializeField] ParticleSystem _grains;
        [SerializeField] TextMeshPro _pointsLabel; // copied for each number
        [SerializeField] SpriteMask _mask;

        readonly List<Flash> _under = new(), _over = new(); // drawn under and over the pieces
        readonly List<Beam> _beams = new();
        readonly List<Bolt> _bolts = new();
        readonly List<Swell> _swells = new();
        readonly List<Drop> _drops = new();
        readonly Dictionary<Piece, Ooze> _oozes = new(); // by the new slime
        readonly List<TextMeshPro> _labels = new();
        FloatingPoints _points;
        Squish _squish;
        GameConfig _cfg;
        Simulation _sim;
        float _time, _shakeAge;

        public void Show(Simulation sim, GameConfig cfg)
        {
            (_sim, _cfg) = (sim, cfg);
            (_time, _shakeAge) = (0, _look.ShakeTime);
            _under.Clear(); _over.Clear(); _beams.Clear(); _bolts.Clear(); _swells.Clear(); _drops.Clear(); _oozes.Clear();
            _grains.Clear();
            _points = new FloatingPoints(_look, cfg);
            _squish = new Squish(_look, cfg.FallMaxSpeed);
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
            StepEffects(dt);
            if (_sim.Events.Count > 0) _points.Read(_sim.Events);
            foreach (var e in _sim.Events) Read(e);
            foreach (var f in _sim.Flyers)
                if (Random.value < _look.DustRate * dt) Burst(ToUnity(f.Pos), 1, _look.DustSpeed, _look.ColorOf(f.Color), Color.white, _look.Core);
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
                    Burst(Middle(r.Cell), _look.ChipCount, _look.BurstSpeed, _look.Colors);
                    break;
                case Killed { Cell: { Row: >= 0 } } k: // not above the board
                    foreach (var c in k.Type.CellsFrom(k.Cell)) Break(Middle(c), _look.BurstCount, k.Type, k.Color);
                    if (k.Type.IsLarge) Celebrate(Middle(k.Cell, k.Type), Mathf.Max(k.Type.Width, k.Type.Height));
                    break;
                case Damaged d:
                    Break(Middle(d.Cell), _look.ChipCount, d.Type, null);
                    if (Nearest(d) is { } hit) _squish.Jolt(hit);
                    break;
                case Fired { Effect: Effect.Bomb } f: _swells.Add(new Swell { At = f.Cell, Shift = ShiftOf(f.Cell), Color = f.Color }); break;
                case Fired { Effect: Effect.LineH } f: Shoot(Middle(f.Cell), Vector2.right, _look.ColorOf(f.Color)); break;
                case Fired { Effect: Effect.LineV } f: Shoot(Middle(f.Cell), Vector2.up, _look.ColorOf(f.Color)); break;
                case Exploded x: Explode(x.Cell); break;
                case Painted p: Splash(p); break;
                case Zapped z: _bolts.Add(new Bolt { From = Middle(z.From), To = ToUnity(z.At), Color = _look.ColorOf(z.Color) }); break;
                case Dropped d: Celebrate(Middle(d.Cell), 1); break; // a new bonus appears
            }
        }

        // What does not depend on the board; also finishes when the game is over and the simulation stands still.
        public void StepEffects(float dt)
        {
            _time += dt;
            _shakeAge += dt;
            _points.Step(dt);
            Fade(_under, dt);
            Fade(_over, dt);
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var d = _drops[i];
                d.Age += dt;
                _drops[i] = d;
                if (DropAt(d).y > _look.DropDepth) _drops.RemoveAt(i);
            }
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var b = _bolts[i];
                b.Age += dt;
                _bolts[i] = b;
                if (b.Age >= _look.ZapTime) _bolts.RemoveAt(i);
            }
            // Beams fly at the destroyers' speed, and on past the edge until their trail has left the board too.
            for (int i = _beams.Count - 1; i >= 0; i--)
            {
                var b = _beams[i];
                bool inside = OnBoard(b.From + b.Dir * b.Length);
                b.Length += _cfg.DestroyerSpeed * dt;
                _beams[i] = b;
                var head = b.From + b.Dir * b.Length;
                if (OnBoard(head))
                {
                    if (Random.value < _look.SparkRate * dt) Burst(head, 1, _look.SparkSpeed, b.Color, Color.Lerp(b.Color, Color.white, 0.6f));
                }
                else if (inside) Burst(head, _look.BurstCount, _look.BurstSpeed / 2, b.Color, Color.white);
                else if (!OnBoard(b.From + b.Dir * (b.Length - _look.TrailLength))) _beams.RemoveAt(i);
            }
        }

        bool OnBoard(Vector2 at) => at.x >= -0.5f && at.y >= -0.5f && at.x <= _sim.Board.Size - 0.5f && at.y <= _sim.Board.Size - 0.5f;

        static void Fade(List<Flash> flashes, float dt)
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i];
                f.Age += dt;
                flashes[i] = f;
                if (f.Age >= f.Life) flashes.RemoveAt(i);
            }
        }

        Vector2 DropAt(Drop d) => d.At + new Vector2(0, d.Age * (d.Age * _look.DropFall / 2 - _look.DropHop));

        void Glow(List<Flash> list, Vector2 at, Color color, float from, float to, float life, bool light = true) =>
            list.Add(new Flash { Sprite = _look.Glow, At = at, Color = color, From = from, To = to, Life = life, Light = light });

        void Ring(Vector2 at, float from, float to) =>
            _over.Add(new Flash { Sprite = _look.Ring, At = at, Color = Color.white, From = from / _look.RingRadius, To = to / _look.RingRadius, Life = _look.BlastTime, Light = true });

        void Break(Vector2 at, int grains, PieceType type, PieceColor? color)
        {
            var shards = _look.Of(type).Shards;
            if (shards.Length > 0)
            {
                Pop(at, 0, shards[0]);
                Burst(at, grains, _look.BurstSpeed, shards);
            }
            else Pop(at, grains, _look.ColorOf(color));
        }

        void Pop(Vector2 at, int grains, Color color)
        {
            Glow(_under, at, Faded(color, _look.MatchFlashAlpha), _look.MatchFlashSize / 2, _look.MatchFlashSize, _look.MatchFlashTime);
            Burst(at, grains, _look.BurstSpeed, color, color, Color.Lerp(color, Color.white, 0.45f), Color.white);
        }

        void Shoot(Vector2 at, Vector2 dir, Color color)
        {
            _beams.Add(new Beam { From = at, Dir = dir, Color = color });
            _beams.Add(new Beam { From = at, Dir = -dir, Color = color });
            Flare(at, color);
        }

        void Flare(Vector2 at, Color color)
        {
            Glow(_over, at, color, _look.BeamFlashSize / 2, _look.BeamFlashSize, _look.BeamFlashTime);
            Glow(_over, at, Color.white, _look.BeamFlashSize / 2, _look.BeamFlashSize / 4, _look.BeamFlashTime);
        }

        // The ring grows from one cell to the edge of the blast.
        void Explode(Cell cell)
        {
            int swell = _swells.FindIndex(s => s.At == cell);
            if (swell >= 0) _swells.RemoveAt(swell);
            _shakeAge = 0;
            var at = Middle(cell);
            Glow(_over, at, _look.BlastGlow, _look.BlastFlashSize / 2, _look.BlastFlashSize, _look.BlastFlashTime);
            Glow(_over, at, _look.Core, _look.BlastCoreSize, _look.BlastCoreSize / 2, _look.BlastCoreTime);
            Ring(at, 1, 2 * _cfg.BombRadius + 1);
            Burst(at, _look.BlastCount, _look.BlastSpeed, _look.Ember, _look.Core, _look.BlastGlow);
        }

        void Splash(Painted p)
        {
            var (at, color) = (Middle(p.Cell), _look.ColorOf(p.Color));
            Glow(_under, at, color, _look.SplashSize / 3, _look.SplashSize, _look.SplashTime, light: false);
            Glow(_over, at, color, _look.SplashSize / 3, _look.SplashSize, _look.SplashTime);
            Burst(at, _look.BlastCount, _look.BlastSpeed, color, color, Color.Lerp(color, Color.white, 0.4f));
            foreach (var cell in p.Cells) Burst(Middle(cell), _look.ChipCount, _look.BurstSpeed / 2, color);
        }

        // A golden flash, a ring that grows to twice the size, and sugar of all colours.
        void Celebrate(Vector2 at, float size)
        {
            Flare(at, _look.Gold);
            Ring(at, size / 2, size * 2);
            Burst(at, _look.BlastCount, _look.BurstSpeed, _look.Colors);
        }

        // Each grain gets a random one of the colours.
        void Burst(Vector2 at, int count, float speed, params Color[] colors)
        {
            const float slowest = 0.25f, startTime = 0.05f;
            for (; count > 0; count--)
            {
                float angle = Random.value * 2 * Mathf.PI;
                var velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * Random.Range(slowest, 1));
                _grains.Emit(new ParticleSystem.EmitParams
                {
                    position = _painter.Place(at) + velocity * startTime,
                    velocity = velocity,
                    startColor = colors[Random.Range(0, colors.Length)],
                    startSize = Random.Range(_look.GrainMinSize, _look.GrainMaxSize),
                    startLifetime = Random.Range(_look.GrainMinLife, _look.GrainMaxLife),
                    angularVelocity = Random.Range(-_look.GrainSpin, _look.GrainSpin),
                }, 1);
            }
        }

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

        static Color Faded(Color color, float alpha) => new(color.r, color.g, color.b, color.a * alpha);

        // pulse = seconds the selected piece has been selected.
        // For cheats: framed cells, and the piece that a click would place.
        public IReadOnlyList<Cell> Framed { get; set; } = System.Array.Empty<Cell>();
        public (PieceType Type, PieceColor? Color, Cell At)? Ghost { get; set; }

        // A possible swap to show, and for how long it is shown already.
        public ((Cell A, Cell B) Swap, float Age)? Hint { get; set; }

        Vector2 Lean(Cell at)
        {
            if (Hint is not var ((a, b), age) || (at != a && at != b)) return Vector2.zero;
            float t = age % (_look.HintLeanTime + _look.HintPause) / _look.HintLeanTime;
            if (t >= 1) return Vector2.zero;
            float wave = Mathf.Sin(2 * Mathf.PI * t);
            return new Vector2(b.Col - a.Col, b.Row - a.Row) * ((at == a ? 1 : -1) * _look.HintLean * wave * wave);
        }

        public void Draw(Cell? selected, float pulse)
        {
            _painter.transform.localPosition = Shake();
            _painter.Begin(_sim.Board.Size);
            float middle = (_sim.Board.Size - 1) / 2f;
            _painter.Draw(_look.Board, new Vector2(middle, middle), Vector2.one * (_sim.Board.Size + 2 * _look.BoardMargin), Color.white);
            if (selected is { } s) _painter.Draw(_look.Selection, Middle(s), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);

            _painter.Clipped = true; // pieces that come in above the board stay hidden
            DrawFlashes(_under);
            for (var layer = Layer.Bottom; layer <= Layer.Cover; layer++)
                foreach (var (at, p) in _sim.Board.Pieces(layer)) DrawPiece(p, at, layer == Layer.Main && selected == at ? pulse : -1);
            foreach (var swell in _swells) DrawSwell(swell);
            foreach (var b in _beams) DrawBeam(b.From + b.Dir * Mathf.Max(0, b.Length - _look.TrailLength), b.From + b.Dir * b.Length, b.Color);
            foreach (var b in _bolts) // the head gets there in the first half of the time, the tail in the second
                DrawBeam(Vector2.Lerp(b.From, b.To, 2 * b.Age / _look.ZapTime - 1), Vector2.Lerp(b.From, b.To, 2 * b.Age / _look.ZapTime), b.Color);
            foreach (var f in _sim.Flyers) DrawFlyer(f);

            foreach (var cell in Framed) _painter.Draw(_look.Selection, Middle(cell), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);
            if (Ghost is var (type, color, over)) DrawSprite(_look.SpriteOf(type, color), Middle(over, type), new Vector2(type.Width, type.Height) * _look.PieceSize, Faded(Color.white, 0.6f));

            _painter.Clipped = false; // bursts, flashes and points may fly over the rim
            DrawFlashes(_over);
            foreach (var d in _drops) DrawSprite(_look.SpriteOf(d.Type, d.Color), DropAt(d), Vector2.one * (_look.PieceSize * Mathf.Min(_look.DropScale, 1 + d.Age)), Color.white);
            _painter.End();
            DrawPoints();
        }

        Vector2 Shake()
        {
            if (_shakeAge >= _look.ShakeTime) return Vector2.zero;
            float turn = _shakeAge * _look.ShakeTurn;
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (_look.ShakeSize * (1 - _shakeAge / _look.ShakeTime) * Mathf.Sin(_shakeAge * _look.ShakeSpeed));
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
            if (oozes && _time - ooze.Start >= _look.OozeTime) oozes = !_oozes.Remove(p);
            if (p.State == PieceState.Growing && !oozes) size *= PopIn(t, _look.GrowOvershoot);
            if (p.State == PieceState.Dying)
            {
                if (type.Effect is Effect.Bomb or Effect.Fly || type.Collect) return; // drawn as a swell, a flyer or a drop
                float pop = _look.DeathPopPart, gone = (t - pop) / (1 - pop);
                if (t < pop) size *= Mathf.Lerp(1, _look.DeathPopScale, t / pop);
                else (size, alpha) = (size * _look.DeathPopScale * (1 - gone), 1 - gone);
            }
            if (pulse >= 0) size *= 1 + _look.PulseAmount * Mathf.Sin(pulse * _look.PulseSpeed);
            var center = Middle(at, type) + offset;
            if (type.Layer == Layer.Main) center += Lean(at);
            var (scale, drop) = _squish.Of(p);
            var span = (new Vector2(type.Width, type.Height) - Vector2.one * (1 - _look.PieceSize)) / _look.PieceSize; // 1 for a single cell
            scale *= span;
            center.y += drop * size * span.y;
            if (oozes)
            {
                float k = (_time - ooze.Start) / _look.OozeTime;
                DrawSprite(_look.SpriteOf(ooze.Eaten.Type, ooze.Eaten.Color), center, Vector2.one * (_look.PieceSize * (1 - k)), Faded(Color.white, 1 - k));
                center += ooze.From * ((1 - k) * (1 - k));
                var along = Squish.Stretched(_look.OozeStretch * Mathf.Sin(Mathf.PI * k));
                scale *= ooze.From.x != 0 ? new Vector2(along.y, along.x) : along;
            }
            if (type.Act == Act.Spread) scale *= Squish.Stretched(_look.SlimeWobble * Mathf.Sin(_time * _look.SlimeSpeed + at.Row * 2 + at.Col));
            if (type.Layer == Layer.Bottom) scale *= Squish.Stretched(_look.JellyWobble * Mathf.Sin(_time * _look.JellySpeed + at.Row + at.Col));
            var tint = Faded(Color.white, alpha);
            DrawSprite(_look.SpriteOf(type, p.Color, (float)p.Hp / type.Hp), center, scale * size, tint);
            if (_look.CracksOf(type, p.Hp) is { } cracks) DrawSprite(cracks, center, scale * size, tint);
            float light = LightOf(p, at);
            if (light > 0) DrawSprite(_look.Of(type).Lights[(int)(p.Color ?? default)], center, scale * size, Faded(Color.white, light), light: true);
        }

        // How bright the light part of a bonus or chameleon is now.
        float LightOf(Piece p, Cell at)
        {
            var type = p.Type;
            if (type.Effect == Effect.Bomb) return _look.HeatAmount * (0.5f + 0.5f * Mathf.Sin(_time * _look.HeatSpeed));
            if (type.Act == Act.Recolor && p.State == PieceState.Idle && !_sim.Board.IsHeld(at)) return Warning(type) * (0.5f + 0.5f * Mathf.Sin(_time * _look.WarnSpeed));
            if (type.Effect is not (Effect.LineH or Effect.LineV) || p.State == PieceState.Dying) return 0;
            float glint = _time / _look.GlintTime % 1 / _look.GlintSweep;
            return glint < 1 ? _look.GlintAlpha * Mathf.Sin(Mathf.PI * glint) : 0;
        }

        // 0..1: how near its next turn is.
        float Warning(PieceType type)
        {
            float left = _sim.UntilTurn(type);
            return _sim.Limit == Limit.Time ? Mathf.Max(0, 1 - left / _look.WarnTime) : left <= 1 ? _look.WarnByMoves : 0;
        }

        // Until its blast a fired bomb swells and its fire flares.
        void DrawSwell(Swell s)
        {
            float t = Mathf.Min(1, s.Age / _cfg.BombDelay);
            var size = Vector2.one * (_look.PieceSize * Mathf.Lerp(1, _look.SwellScale, t));
            var at = Middle(s.At) + s.Shift * (1 - t);
            var bomb = _look.Of(_sim.Types["bomb"]);
            int color = (int)(s.Color ?? default);
            _painter.Draw(_look.Glow, at, Vector2.one * _look.SwellGlowSize, Faded(_look.BlastGlow, t), light: true);
            DrawSprite(bomb.Sprites[color], at, size, Color.white);
            DrawSprite(bomb.Lights[color], at, size, Color.white, light: true);
            _painter.Draw(_look.Glow, at, size, Faded(_look.Core, t * t * 0.6f), light: true);
        }

        void DrawFlyer(Flyer f)
        {
            float flap = Mathf.Lerp(_look.FlapNarrow, 1, 0.5f + 0.5f * Mathf.Cos(_time * _look.FlapSpeed));
            var at = ToUnity(f.Pos) + new Vector2(0, Mathf.Sin(_time * _look.FlySwaySpeed) * _look.FlySway);
            _painter.Draw(_look.Glow, at, Vector2.one * _look.FlyGlowSize, _look.ColorOf(f.Color), light: true);
            DrawSprite(_look.SpriteOf(_sim.Types["butterfly"], f.Color), at, new Vector2(flap, 1) * (_look.PieceSize * _look.FlySize), Color.white, Mathf.Clamp(f.Way.X, -1, 1) * _look.FlyLean);
        }

        // A white-hot head with a glowing trail back to the tail.
        void DrawBeam(Vector2 tail, Vector2 head, Color color)
        {
            var way = head - tail;
            float angle = Mathf.Atan2(way.y, way.x);
            _painter.Draw(_look.Streak, (head + tail) / 2, new Vector2(way.magnitude, _look.BeamWidth), color, angle, true);
            _painter.Draw(_look.Glow, head, Vector2.one * _look.BeamHead, color, light: true);
            _painter.Draw(_look.Streak, (head + tail) / 2, new Vector2(way.magnitude, _look.BeamCoreWidth), Color.white, angle, true);
            _painter.Draw(_look.Glow, head, Vector2.one * _look.BeamCoreHead, Color.white, light: true);
        }

        void DrawFlashes(List<Flash> flashes)
        {
            foreach (var f in flashes)
            {
                float t = f.Age / f.Life;
                _painter.Draw(f.Sprite, f.At, Vector2.one * Mathf.Lerp(f.From, f.To, Mathf.Sqrt(t)), Faded(f.Color, 1 - t * t), light: f.Light);
            }
        }

        void DrawPoints()
        {
            for (int i = 0; i < Mathf.Max(_labels.Count, _points.Labels.Count); i++)
            {
                if (i == _labels.Count) _labels.Add(Instantiate(_pointsLabel, _painter.transform));
                var text = _labels[i];
                bool shown = i < _points.Labels.Count;
                if (text.gameObject.activeSelf != shown) text.gameObject.SetActive(shown);
                if (!shown) continue;
                var l = _points.Labels[i];
                float t = l.Quiet / _look.PointsLife;
                text.transform.localPosition = _painter.Place(l.At - new Vector2(0, _look.PointsRise * t * (2 - t)));
                text.transform.localScale = Vector3.one * _look.Bounce(l.Age, -_look.PointsBounce);
                text.SetText("{0}", l.Points);
                text.color = Faded(l.Color, 1 - t * t * t);
            }
        }

        // 0 to 1 for t = 0..1, going a little past 1 on the way.
        static float PopIn(float t, float overshoot)
        {
            float rest = Mathf.Min(t, 1) - 1;
            return 1 + rest * rest * ((overshoot + 1) * rest + overshoot);
        }
    }
}
