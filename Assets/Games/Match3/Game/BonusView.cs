using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Bonuses at work: rockets, bombs, butterflies, colour balls, and two that melt together. The rules decide what they hit and when; this shows it.
    public class BonusView
    {
        struct Rocket { public Vector2 From, Dir; public float Age, Edge; public bool Leads; } // Age is below 0 while it pulls back; Edge = cells to the edge of the board; Leads = the one of its launch that flashes
        struct Fuse { public Vector2 At, Shift; public int Id; public float Age; } // a bomb; Shift = cells from At to where it was hit
        struct Ball { public Vector2 At, Shift; public float Age, Turns; public bool Alone; } // Alone = not in a combo
        struct Bolt { public Vector2 From, To; public Piece Target; public Color Color; public float Age, Life; }
        struct Comet { public Vector2 To; public float Age; } // a left over move
        struct Melt { public ComboStarted Combo; public float Age; public bool Burst; }
        struct Flight { public Flyer Flyer; public float Age; }
        struct Form { public Vector2 At; public float Left; } // a bonus that comes once the candies are pulled together
        struct Mark { public float Start, End; public Vector2 At; } // a candy that a colour ball has reached

        readonly BoardFx _fx;
        readonly Motion _motion;
        readonly ScreenEffects _screen;
        readonly SoundPlayer _sounds;
        readonly List<Rocket> _rockets = new();
        readonly List<Fuse> _fuses = new();
        readonly List<Ball> _balls = new();
        readonly List<Bolt> _bolts = new();
        readonly List<Comet> _comets = new();
        readonly List<Melt> _melts = new();
        readonly List<Flight> _flights = new();
        readonly List<Form> _forms = new();
        readonly Dictionary<Piece, Mark> _marks = new();
        // Each frame's sprites, from below: glows, pictures, colour balls, lights.
        readonly List<BoardFx.Drawn> _glows = new(), _bodies = new(), _swirls = new(), _lights = new();
        readonly PieceType _bomb, _ball, _butterfly;
        readonly PieceType _row, _column;
        float _time, _glare; // _glare = blasts just now

        public BonusView(BoardFx fx, Motion motion, ScreenEffects screen, SoundPlayer sounds)
        {
            (_fx, _motion, _screen, _sounds) = (fx, motion, screen, sounds);
            (_bomb, _ball, _butterfly) = (fx.Sim.Types["bomb"], fx.Sim.Types["color_ball"], fx.Sim.Types["butterfly"]);
            (_row, _column) = (fx.Sim.Types["line_h"], fx.Sim.Types["line_v"]);
        }

        BonusesAsset Look => _fx.Game.Bonuses;
        CombosAsset Combos => _fx.Game.Combos;

        // --- What happens ---

        public void Read(SimEvent e)
        {
            switch (e)
            {
                case Created c: Forms(c); break;
                case Dropped d: Turns(d.Cell, d.Type); break;
                case Transformed t: Turns(t.Cell, t.Type); break;
                case FinaleBonus f:
                    Turns(f.Cell, f.Type);
                    _comets.Add(new Comet { To = BoardFx.Middle(f.Cell) });
                    _screen.Hit(_fx.Game.Screen.FinaleBonus, BoardFx.Middle(f.Cell));
                    _motion.Shove(BoardFx.Middle(f.Cell), _fx.Game.Finale.Push, _screen.Push);
                    break;
                case Fired { Effect: Effect.Bomb } f:
                    _fuses.Add(new Fuse { At = BoardFx.Middle(f.Cell), Shift = ShiftOf(f.Cell, _bomb), Id = f.Id });
                    _motion.Shove(BoardFx.Middle(f.Cell), Look.Suck, _screen.Push, 1, Look.Rules.BombDelay);
                    break;
                case Fired { Effect: Effect.Color } f: _balls.Add(new Ball { At = BoardFx.Middle(f.Cell), Shift = ShiftOf(f.Cell, _ball), Alone = true }); break;
                case Launched l: Launch(l); break;
                case Exploded x: Explode(x); break;
                case ComboStarted c:
                    _melts.Add(new Melt { Combo = c });
                    _motion.Shove(BoardFx.Middle(c.At), Combos.Suck, _screen.Push, 1, Combos.Rules.MergeTime);
                    break;
                case Zapped z: Zap(z); break;
                case Painted p: Paint(p); break;
            }
        }

        // The rest was played without being shown: what waited for its events is over.
        public void Clear()
        {
            _fuses.Clear(); _balls.Clear(); _melts.Clear(); _flights.Clear(); _bolts.Clear(); _marks.Clear(); _forms.Clear();
        }

        // A falling or sliding bonus is hit between cells.
        Vector2 ShiftOf(Cell at, PieceType type) => _fx.Find(BoardFx.Middle(at), type, true, out var where) != null ? where - BoardFx.Middle(at) : Vector2.zero;

        void Forms(Created c)
        {
            if (_fx.Sim.Board[c.Cell] is { } bonus) _motion.Play(bonus, Look.Forms);
            _forms.Add(new Form { At = BoardFx.Middle(c.Cell), Left = _fx.Game.Destruction.PullTime });
        }

        void Turns(Cell cell, PieceType type)
        {
            if (_fx.Find(BoardFx.Middle(cell), type, false, out var at) is { } bonus) _motion.Play(bonus, Look.Turns);
            Shine(at);
        }

        void Shine(Vector2 at)
        {
            _fx.Flash(at, _fx.Look.Gold, Look.FormFlash);
            _fx.Ring(at, _fx.Look.Core, Look.FormRing);
            _fx.Burst(at, _fx.Game.Particles.BonusCount, _fx.Game.Particles.BonusSpeed, _fx.Look.Colors);
        }

        void Launch(Launched l)
        {
            var at = BoardFx.Middle(l.Cell);
            for (int side = -l.Reach; side <= l.Reach; side++)
            {
                if (l.Row) Shoot(at + new Vector2(0, side), Vector2.right, side == 0);
                if (l.Column) Shoot(at + new Vector2(side, 0), Vector2.up, side == 0 && !l.Row);
            }
            if (!Melting(l.Id)) _screen.Hit(_fx.Game.Screen.StrengthOf(l), at); // a combo hits as it bursts
        }

        bool Melting(int id)
        {
            foreach (var m in _melts)
                if (m.Combo.Id == id) return true;
            return false;
        }

        void Shoot(Vector2 at, Vector2 dir, bool leads)
        {
            float last = _fx.Sim.Board.Size - 1;
            if (at.x < 0 || at.y < 0 || at.x > last || at.y > last) return;
            float before = Vector2.Dot(at, dir), after = last - before;
            _rockets.Add(new Rocket { From = at, Dir = dir, Age = -Look.Rules.RocketDelay, Edge = after + 0.5f, Leads = leads });
            _rockets.Add(new Rocket { From = at, Dir = -dir, Age = -Look.Rules.RocketDelay, Edge = before + 0.5f });
        }

        void Explode(Exploded x)
        {
            for (int i = _fuses.Count - 1; i >= 0; i--)
                if (_fuses[i].Id == x.Id) _fuses.RemoveAt(i);
            var at = BoardFx.Middle(x.Cell);
            float width = Mathf.Min(2 * x.Radius + 1, _fx.Sim.Board.Size + 1), part = width / (2 * Look.Rules.BombRadius + 1);
            float light = _screen.Light * Mathf.Max(Look.CrowdLeast, 1 / (1 + _glare * Look.CrowdDims)), inner = light / part; // a large blast would be a white disc
            _glare++;
            bool all = x.Strength >= Combos.Rules.BoardStrength; // two colour balls
            _fx.Flash(at, (all ? _fx.Look.Charged : _fx.Look.BlastGlow).Faded(inner), Look.BlastGlow, width);
            _fx.Flash(at, _fx.Look.Core.Faded(inner), Look.BlastCore, width);
            _fx.Ring(at, _fx.Look.Core.Faded(light), Look.BlastRing, width);
            if (all) ClearBoard(at, width, light);
            for (int i = 0; i < Look.Smokes; i++)
            {
                float angle = (i + Random.value) * 2 * Mathf.PI / Look.Smokes;
                _fx.Over.Add(_fx.Look.Smoke, at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Look.SmokeAt * width), _fx.Look.Smokes.Faded(light), Look.BlastSmoke, width, false, angle);
            }
            _fx.Burst(at, Mathf.RoundToInt(_fx.Game.Particles.BlastPerCell * width), _fx.Game.Particles.BlastSpeed * Mathf.Sqrt(part), _fx.Mix(_fx.Look.Ember, _fx.Look.BlastGlow, _fx.Look.Core));
            _motion.Shove(at, Look.BlastPush, _screen.Push, part);
            _screen.Hit(x.Strength, at);
        }

        void ClearBoard(Vector2 at, float width, float light)
        {
            var colors = _fx.Look.Colors;
            for (int i = 0; i < Combos.BoardRingCount; i++) _fx.Ring(at, colors[i % colors.Length].Faded(light), Look.BlastRing, width * (1 - (i + 1) * Combos.BoardRings));
            int last = _fx.Sim.Board.Size - 1;
            for (int i = 0; i < last; i += 2) // around the rim
            {
                Bolt(new Vector2(i, 0)); Bolt(new Vector2(last, i)); Bolt(new Vector2(last - i, last)); Bolt(new Vector2(0, last - i));
            }
            void Bolt(Vector2 to) => _bolts.Add(new Bolt { From = at, To = to, Color = Color.Lerp(colors[_bolts.Count % colors.Length], Color.white, Look.BoltWhiteness), Life = Combos.BoardBolts });
        }

        void Zap(Zapped z)
        {
            var at = BoardFx.ToUnity(z.At);
            var color = Color.Lerp(_fx.Look.ColorOf(z.Color), Color.white, Look.BoltWhiteness);
            float left = Look.BoltAlone;
            foreach (var ball in _balls)
                if (ball.Alone && Vector2.Distance(ball.At, BoardFx.Middle(z.From)) < 0.1f) left = LifeOf(ball) - ball.Age;
            Piece target = null;
            foreach (var (cell, p) in _fx.Sim.Board.Pieces(Layer.Main))
                if (p.State != PieceState.Dying && Vector2.Distance(BoardFx.Middle(cell, p.Type) + BoardFx.ToUnity(p.Offset), at) < 0.05f) target = p;
            if (target != null && target.Type.HasColor) _marks[target] = new Mark { Start = _time, End = _time + left, At = at };
            _bolts.Add(new Bolt { From = BoardFx.Middle(z.From), To = at, Target = target, Color = color, Life = left });
            _fx.Flash(at, color, Look.BoltHit);
        }

        void Paint(Painted p)
        {
            var (at, color) = (BoardFx.Middle(p.Cell), _fx.Look.ColorOf(p.Color));
            _fx.Under.Add(_fx.Look.Glow, at, color, Look.Splash, 1, false);
            _fx.Flash(at, color, Look.Splash);
            _fx.Shatter(at, _fx.Game.Particles.BonusCount / 2, Vector2.zero, _fx.Around(color));
            _fx.Burst(at, _fx.Game.Particles.BonusCount, _fx.Game.Particles.BonusSpeed, _fx.Around(color));
            foreach (var cell in p.Cells)
                if (_fx.Sim.Board[cell] is { } painted) _motion.Play(painted, Look.Painted);
            _screen.Hit(_fx.Game.Screen.StrengthOf(p), at);
        }

        // --- Time ---

        public void Step(float dt)
        {
            _time += dt;
            _glare = Mathf.Max(0, _glare - Look.CrowdRest * dt);
            for (int i = _forms.Count - 1; i >= 0; i--)
            {
                var f = _forms[i];
                f.Left -= dt;
                _forms[i] = f;
                if (f.Left > 0) continue;
                _forms.RemoveAt(i);
                Shine(f.At);
                _screen.Hit(_fx.Game.Screen.BonusForms, f.At);
            }
            for (int i = 0; i < _fuses.Count; i++) { var f = _fuses[i]; f.Age += dt; _fuses[i] = f; } // until its Exploded
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var b = _bolts[i];
                b.Age += dt;
                if (b.Target != null && _marks.TryGetValue(b.Target, out var mark)) b.To = mark.At; // it may fall
                _bolts[i] = b;
                if (b.Age >= b.Life) _bolts.RemoveAt(i);
            }
            for (int i = _comets.Count - 1; i >= 0; i--)
            {
                var c = _comets[i];
                c.Age += dt;
                _comets[i] = c;
                if (c.Age >= _fx.Game.Finale.CometTime) _comets.RemoveAt(i);
            }
            StepBalls(dt);
            StepMelts(dt);
            StepRockets(dt);
            StepFlights(dt);
        }

        float LifeOf(in Ball ball) => ball.Alone ? Look.Rules.ColorCharge + Look.Rules.ColorTime + Look.Rules.ColorHold : Combos.Rules.TurnTime;

        // Its place in the curves of its work, 0 to 1. In a combo it is charged already.
        float WorkOf(in Ball ball)
        {
            var rules = Look.Rules;
            if (!ball.Alone) return Mathf.Lerp(Look.BallCharged, 1, ball.Age / Combos.Rules.TurnTime);
            if (ball.Age < rules.ColorCharge) return ball.Age / rules.ColorCharge * Look.BallCharged;
            if (ball.Age < rules.ColorCharge + rules.ColorTime) return Mathf.Lerp(Look.BallCharged, Look.BallDone, (ball.Age - rules.ColorCharge) / rules.ColorTime);
            return Mathf.Lerp(Look.BallDone, 1, (ball.Age - rules.ColorCharge - rules.ColorTime) / rules.ColorHold);
        }

        void StepBalls(float dt)
        {
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                var b = _balls[i];
                b.Age += dt;
                b.Turns += Look.BallSpin.Evaluate(WorkOf(b)) * dt;
                _balls[i] = b;
                if (b.Age < LifeOf(b)) continue;
                _balls.RemoveAt(i);
                _fx.Flash(b.At, _fx.Look.Charged.Faded(_screen.Light), Look.BallFlash);
                _fx.Flash(b.At, Color.white, Look.LaunchFlash);
                _fx.Burst(b.At, _fx.Game.Particles.BigCount, _fx.Game.Particles.BlastSpeed, _fx.Look.Colors);
                _fx.Shatter(b.At, _fx.Game.Particles.BonusCount, Vector2.zero, _fx.ShardsOf(_ball, null));
                if (!b.Alone) continue;
                _fx.Ring(b.At, _fx.Look.Core.Faded(_screen.Light), Look.BallRing);
                _motion.Shove(b.At, Look.BallPush, _screen.Push);
                _screen.Hit(_fx.Game.Screen.ColorBall, b.At);
            }
        }

        void StepMelts(float dt)
        {
            for (int i = _melts.Count - 1; i >= 0; i--)
            {
                var m = _melts[i];
                m.Age += dt;
                if (!m.Burst && m.Age >= Combos.Rules.MergeTime)
                {
                    m.Burst = true;
                    Burst(m.Combo);
                }
                _melts[i] = m;
                if (m.Burst && m.Age >= Combos.DarkTime) _melts.RemoveAt(i);
            }
        }

        void Burst(ComboStarted c)
        {
            var at = BoardFx.Middle(c.At);
            var (a, b) = (c.Dragged.Effect, c.Other.Effect);
            bool ball = a == Effect.Color || b == Effect.Color, fly = a == Effect.Fly || b == Effect.Fly;
            if (a == b && a is Effect.Color or Effect.Bomb) return; // Exploded shows it
            _fx.Flash(at, (ball ? _fx.Look.Charged : _fx.Look.BlastGlow).Faded(_screen.Light), Combos.Burst);
            _fx.Flash(at, _fx.Look.Core.Faded(_screen.Light), Combos.Core);
            _fx.Ring(at, _fx.Look.Core.Faded(_screen.Light), Combos.Ring);
            _fx.Burst(at, _fx.Game.Particles.BigCount, _fx.Game.Particles.BlastSpeed, _fx.Mix(_fx.Look.Gold, _fx.Look.Core, Color.white));
            _motion.Shove(at, Combos.Push, _screen.Push);
            _screen.Hit(Combos.Rules.Strength, at);
            if (ball) _balls.Add(new Ball { At = at });
            else if (fly) _sounds.Play(a == b ? _fx.Game.Sounds.Flutter : _fx.Game.Sounds.Carry);
        }

        void StepRockets(float dt)
        {
            float speed = Look.Rules.RocketSpeed;
            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                var r = _rockets[i];
                if (r.Leads && r.Age < 0 && r.Age + dt >= 0) _fx.Flash(r.From, _fx.Look.Gold, Look.LaunchFlash);
                r.Age += dt;
                _rockets[i] = r;
                float way = r.Age * speed;
                if (way > 0 && way < r.Edge + Look.RocketOut && Random.value < _fx.Game.Particles.SparkRate * dt)
                    _fx.Burst(r.From + r.Dir * way, 1, _fx.Game.Particles.SparkSpeed, _fx.Mix(_fx.Look.Flame, _fx.Look.Gold, Color.white));
                if (way > r.Edge + Look.RocketOut + Look.TrailLength && r.Age > r.Edge / speed + Look.RocketPush.Time) _rockets.RemoveAt(i);
            }
        }

        void StepFlights(float dt)
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.Age += dt;
                _flights[i] = f;
                if (Random.value < _fx.Game.Particles.DustRate * dt) _fx.Burst(BoardFx.ToUnity(f.Flyer.Pos), 1, _fx.Game.Particles.DustSpeed, _fx.Mix(_fx.Look.Gold, _fx.Look.Magic, Color.white));
                if (Flies(f.Flyer)) continue;
                _flights.RemoveAt(i);
                var at = BoardFx.ToUnity(f.Flyer.Pos);
                if (at.y < -0.5f) continue; // it found nothing and left
                _fx.Flash(at, _fx.Look.Gold, Look.LandFlash);
                _fx.Burst(at, _fx.Game.Particles.BonusCount, _fx.Game.Particles.BonusSpeed, _fx.Mix(_fx.Look.Gold, _fx.Look.Magic, Color.white));
                _motion.Shove(at, Look.LandPush, _screen.Push);
                _screen.Hit(_fx.Game.Screen.ButterflyHits, at);
            }
            for (int i = 0; i < _fx.Sim.Flyers.Count; i++) // a foreach over the interface makes garbage
            {
                bool known = false;
                foreach (var f in _flights) known |= f.Flyer == _fx.Sim.Flyers[i];
                if (!known) _flights.Add(new Flight { Flyer = _fx.Sim.Flyers[i] });
            }
        }

        bool Flies(Flyer flyer)
        {
            for (int i = 0; i < _fx.Sim.Flyers.Count; i++)
                if (_fx.Sim.Flyers[i] == flyer) return true;
            return false;
        }

        // --- What it does to the pieces on the board ---

        // A rocket pushes what is beside its way as it passes.
        public Vector2 SwayAt(Vector2 at)
        {
            var sum = Vector2.zero;
            var look = Look.RocketPush;
            foreach (var r in _rockets)
            {
                var off = at - r.From;
                float along = Vector2.Dot(off, r.Dir), since = r.Age - along / Look.Rules.RocketSpeed;
                if (along < 0 || since <= 0 || since >= look.Time) continue;
                var side = off - r.Dir * along;
                float distance = side.magnitude;
                if (distance < 0.5f || distance > look.Reach) continue; // in its way
                sum += side / distance * (look.Size * _screen.Push * look.ByDistance.Evaluate(distance / look.Reach) * look.OverTime.Evaluate(since / look.Time));
            }
            return sum;
        }

        // True for a candy that a colour ball has reached: it trembles in the light. at = where it is drawn, moves with it.
        public bool IsStruck(Piece p, ref Vector2 at, out Pose pose)
        {
            pose = Pose.Rest;
            if (_marks.Count == 0 || !_marks.TryGetValue(p, out var mark)) return false;
            if (_time >= mark.End) { _marks.Remove(p); return false; }
            mark.At = at;
            _marks[p] = mark;
            float t = (_time - mark.Start) * Look.TrembleSpeed, line = mark.Start * 100;
            at += (new Vector2(Mathf.PerlinNoise(t, line), Mathf.PerlinNoise(line, t)) - Vector2.one * 0.5f) * (2 * Look.Tremble);
            pose = Look.Struck.At((_time - mark.Start) / Look.Struck.Time);
            return true;
        }

        // --- Drawing ---

        // The strongest one counts.
        public void DrawDark()
        {
            float dark = 0;
            var at = Vector2.zero;
            foreach (var b in _balls)
                if (Look.BallDark.Evaluate(WorkOf(b)) is var d && d > dark) (dark, at) = (d, b.At);
            foreach (var m in _melts)
                if (Combos.Dark.Evaluate(m.Age / Combos.DarkTime) is var d && d > dark) (dark, at) = (d, BoardFx.Middle(m.Combo.At));
            _screen.DrawDark(at, dark);
        }

        public void Draw()
        {
            // First what stretches between two places: trails, then lightning.
            foreach (var c in _comets)
            {
                var look = _fx.Game.Finale;
                var from = new Vector2((_fx.Sim.Board.Size - 1) / 2f, -look.CometFrom);
                _fx.Painter.DrawBetween(_fx.Look.Trail, _fx.Look.Glow, from, c.To, look.CometWidth, _fx.Look.Gold.Faded(look.CometFade.Evaluate(c.Age / look.CometTime)));
            }
            foreach (var r in _rockets) DrawTrail(r);
            foreach (var f in _flights) DrawFlight(f);
            foreach (var b in _bolts) _fx.Painter.DrawBetween(_fx.Look.Lightning, _fx.Look.Glow, b.From, b.To, Look.BoltWidth, b.Color.Faded(Look.BoltFade.Evaluate(b.Age / b.Life)));
            foreach (var f in _fuses) AddFuse(f);
            foreach (var m in _melts) if (!m.Burst) AddMelt(m);
            foreach (var b in _balls) AddBall(b);
            foreach (var r in _rockets) AddRocket(r);
            _fx.Flush(_glows, light: true);
            _fx.Flush(_bodies);
            _fx.Flush(_swirls, _fx.Look.Swirl);
            _fx.Flush(_lights, light: true);
        }

        void AddGlow(List<BoardFx.Drawn> to, Vector2 at, float size, Color color) => to.Add(new BoardFx.Drawn { Sprite = _fx.Look.Glow, At = at, Size = Vector2.one * (size / _fx.Look.SpriteReach), Values = color });

        // Until its blast a fired bomb swells and shakes, and its fire flares.
        void AddFuse(in Fuse f)
        {
            float t = Mathf.Min(1, f.Age / Look.Rules.BombDelay);
            var pose = Look.BombCharge.At(t);
            var at = f.At + f.Shift * (1 - t);
            AddGlow(_glows, at, Look.BombGlow, _fx.Look.BlastGlow.Faded(t));
            AddBonus(_bomb, at, pose, 1);
        }

        void AddBonus(PieceType type, Vector2 at, in Pose pose, float light, float turns = 0)
        {
            var size = pose.Size * _fx.Look.PieceSize;
            var sprite = _fx.Look.SpriteOf(type, null);
            bool ball = type.Effect == Effect.Color;
            (ball ? _swirls : _bodies).Add(new BoardFx.Drawn { Sprite = sprite, At = at, Size = size, Values = ball ? Fx.Swirl(turns) : Color.white, Angle = pose.Angle });
            if (light > 0 && _fx.Look.LightOf(type, null) is { } lit) _lights.Add(new BoardFx.Drawn { Sprite = lit, At = at, Size = size, Values = Color.white.Faded(light), Angle = pose.Angle });
            if (pose.Light > 0) _lights.Add(new BoardFx.Drawn { Sprite = sprite, At = at, Size = size, Values = Color.white.Faded(pose.Light), Angle = pose.Angle });
        }

        // The other one comes to the dragged one, both circle each other and become a ball of light.
        void AddMelt(in Melt m)
        {
            float t = m.Age / Combos.Rules.MergeTime, turn = Combos.Circle.Evaluate(t) * Mathf.Deg2Rad;
            var at = BoardFx.Middle(m.Combo.At);
            var apart = (BoardFx.Middle(m.Combo.From) - at) * (1 - Combos.Way.Evaluate(t));
            var way = new Vector2(apart.x * Mathf.Cos(turn) - apart.y * Mathf.Sin(turn), apart.x * Mathf.Sin(turn) + apart.y * Mathf.Cos(turn));
            var pose = Combos.Melt.At(t);
            float glow = Combos.MeltGlow.Evaluate(t);
            AddGlow(_glows, at, glow, _fx.Look.BlastGlow.Faded(t));
            AddBonus(m.Combo.Other, at + way, pose, t, t);
            AddBonus(m.Combo.Dragged, at - way * Combos.DraggedWay, pose, t, t);
            AddGlow(_lights, at, glow * Combos.MeltCore, _fx.Look.Core.Faded(pose.Light));
        }

        void AddBall(in Ball b)
        {
            float t = WorkOf(b);
            var pose = Look.BallWork.At(t);
            var at = b.At + b.Shift * (1 - Mathf.Min(1, t / Look.BallCharged));
            AddGlow(_glows, at, Look.BallGlow * pose.Size.x, _fx.Look.Charged.Faded(Mathf.Min(1, t / Look.BallCharged)));
            _swirls.Add(new BoardFx.Drawn { Sprite = _fx.Look.SpriteOf(_ball, null), At = at, Size = pose.Size * _fx.Look.PieceSize, Values = Fx.Swirl(b.Turns, Mathf.Clamp01(Look.BallHeat.Evaluate(t))) });
            AddGlow(_lights, at, pose.Size.x * Look.BallCore, Color.white.Faded(pose.Light));
        }

        // 1 on the board, then less until it is gone.
        float LeftOf(in Rocket r) => 1 - Mathf.Clamp01((r.Age * Look.Rules.RocketSpeed - r.Edge) / Look.RocketOut);

        void DrawTrail(in Rocket r)
        {
            float way = r.Age * Look.Rules.RocketSpeed;
            if (way <= 0.05f) return;
            var (from, dir) = (r.From, r.Dir);
            float left = LeftOf(r);
            Trail(Look.TrailLength, Look.TrailWidth, _fx.Look.Flame);
            Trail(Look.TrailLength * Look.TrailCoreLength, Look.TrailCore, _fx.Look.Core);
            void Trail(float length, float width, Color color) =>
                _fx.Painter.DrawBetween(_fx.Look.Trail, _fx.Look.Glow, from + dir * Mathf.Max(0, way - length), from + dir * (way + _fx.Look.RocketHalfAt), width, color.Faded(left));
        }

        void AddRocket(in Rocket r)
        {
            float left = LeftOf(r), way = r.Age * Look.Rules.RocketSpeed, body = _fx.Look.PieceSize * Look.RocketSize;
            if (left <= 0) return;
            if (way < 0) // still in one piece: its halves press together
            {
                if (r.Dir.x + r.Dir.y < 0) return; // drawn with the other half
                float along = 1 + 2 * Look.RocketPullBack.Evaluate(1 + r.Age / Look.Rules.RocketDelay);
                AddBonus(r.Dir.x > 0 ? _row : _column, r.From, new Pose { Size = r.Dir.x > 0 ? new Vector2(along, 2 - along) : new Vector2(2 - along, along), Light = Mathf.Clamp01(1 + r.Age / Look.Rules.RocketDelay) * 0.5f }, 1);
                return;
            }
            if (way > 0.05f) AddGlow(_glows, r.From + r.Dir * (way + _fx.Look.RocketHalfAt), Look.HeadGlow, _fx.Look.Gold.Faded(left * Look.HeadGlowAlpha));
            float stretch = Look.RocketStretch.Evaluate(Mathf.Max(0, r.Age));
            var size = new Vector2(1 + stretch, 1 / (1 + stretch)) * body; // the picture points to the right
            _bodies.Add(new BoardFx.Drawn { Sprite = _fx.Look.RocketHalf, At = r.From + r.Dir * (way + _fx.Look.RocketHalfAt * body * _fx.Look.SpriteReach), Size = size, Values = Color.white.Faded(left), Angle = Mathf.Atan2(r.Dir.y, r.Dir.x) });
        }

        // Draws its trail and adds the rest.
        void DrawFlight(in Flight f)
        {
            var way = BoardFx.ToUnity(f.Flyer.Way);
            var at = BoardFx.ToUnity(f.Flyer.Pos) + new Vector2(-way.y, way.x) * Look.Sway.Loop(f.Age, Look.SwayTime);
            var pose = Look.TakeOff.At(Mathf.Min(1, f.Age / Look.TakeOff.Time));
            var cargo = f.Flyer.Cargo;
            float length = Mathf.Min(cargo != null ? Combos.CargoTrailLength : Look.FlyTrailLength, f.Age * Look.Rules.FlySpeed);
            if (length > 0.05f) _fx.Painter.DrawBetween(_fx.Look.Trail, _fx.Look.Glow, at - way * length, at, cargo != null ? Combos.CargoTrailWidth : Look.FlyTrailWidth, _fx.Look.Magic);
            AddGlow(_glows, at, Look.FlyGlow * pose.Size.x, _fx.Look.Gold.Faded(Look.FlyGlowAlpha));
            if (cargo != null)
            {
                var swing = Combos.CargoSwing.Loop(f.Age);
                swing.Size *= Combos.CargoSize;
                AddBonus(cargo, at + new Vector2(0, Combos.CargoDrop), swing, Combos.CargoLight, f.Age);
            }
            pose.Size.x *= Look.Flap.Loop(f.Age, Look.FlapTime);
            pose.Angle += Mathf.Clamp(way.x, -1, 1) * Look.FlyLean * Mathf.Deg2Rad;
            AddBonus(_butterfly, at, pose, 0);
        }
    }
}
