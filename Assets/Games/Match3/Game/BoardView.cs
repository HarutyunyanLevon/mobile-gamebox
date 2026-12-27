using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using TMPro;
using UnityEngine;

namespace Gamebox.Match3
{
    // The board as the player sees it. It only reads the simulation. This draws the pieces that are there; what is destroyed is in Remains,
    // bonuses at work in BonusView, soft movement in Motion, and what shakes the whole screen in ScreenEffects.
    public class BoardView : MonoBehaviour
    {
        struct Ooze { public Vector2 From; public Piece Eaten; public float Start; } // From = cells to where a new slime comes from

        [SerializeField] LookAsset _look;
        [SerializeField] Painter _painter;
        [SerializeField] ParticleSystem _grains;
        [SerializeField] TextMeshPro _pointsLabel; // copied for each number
        [SerializeField] SpriteMask _mask;

        // Each frame's pieces by how they are drawn.
        readonly List<BoardFx.Drawn> _jellies = new(), _plain = new(), _shiny = new(), _balls = new(), _covers = new(), _lights = new(), _struck = new(), _struckLights = new();
        readonly Dictionary<Piece, Ooze> _oozes = new(); // by the new slime
        readonly List<(TextMeshPro Text, int Points)> _labels = new(); // and the number each shows
        FloatingPoints _points;
        BoardFx _fx;
        Motion _motion;
        ScreenEffects _screen;
        BonusView _bonuses;
        Remains _remains;
        Match3Asset _game;
        Simulation _sim;
        float _time;

        public void Show(Simulation sim, Match3Asset game, SoundPlayer sounds, Haptics haptics, Settings settings)
        {
            (_sim, _game, _time) = (sim, game, 0);
            _fx = new BoardFx(game, sim, _painter, _grains);
            _motion = new Motion(game);
            _screen = new ScreenEffects(_fx, haptics, settings);
            _bonuses = new BonusView(_fx, _motion, _screen, sounds);
            _remains = new Remains(_fx);
            _points = new FloatingPoints(_look, game.Score, sim.Board.Size);
            _oozes.Clear();
            ShockWaves.Clear();
            _mask.transform.localScale = Vector3.one * (sim.Board.Size + 0.15f); // the inside of the panel: halos at its edge stay whole
        }

        void OnDisable() => ShockWaves.Clear();

        // Null outside of the board.
        public Cell? CellAt(Vector2 world)
        {
            var at = (Vector2)transform.InverseTransformPoint(world);
            float half = _sim.Board.Size / 2f;
            var cell = new Cell(Mathf.FloorToInt(half - at.y), Mathf.FloorToInt(at.x + half));
            return _sim.Board.InBounds(cell) ? cell : null;
        }

        // The first use of a material stalls a cheap phone for a moment, so each one is drawn once behind the curtain, with the mask and without.
        public async Task WarmUp()
        {
            gameObject.SetActive(true);
            _painter.Begin(1, 1);
            foreach (bool clipped in new[] { true, false })
            {
                _painter.Clipped = clipped;
                foreach (bool light in new[] { true, false }) _painter.Draw(_look.Glow, Vector2.zero, Vector2.one, Color.white, light: light);
                foreach (var effect in new[] { _look.Dissolve, _look.Shine, _look.Outline, _look.Swirl, _look.Jelly, _look.Lightning, _look.Trail, _look.Vignette, _look.Spotlight })
                    _painter.DrawFx(effect, _look.Glow, Vector2.zero, Vector2.one, Color.white);
            }
            _painter.End();
            _grains.Emit(1);
            ShockWaves.Add(transform.position, new WaveLook { Strength = 0, Split = 0, Light = 0 });
            for (int frame = 0; frame < 2; frame++) await Awaitable.NextFrameAsync(destroyCancellationToken);
            _painter.Begin(1, 1);
            _painter.End();
            _grains.Clear();
            gameObject.SetActive(false);
        }

        // Without the shake.
        public Vector3 WorldOf(Cell cell) => transform.TransformPoint(_painter.Place(BoardFx.Middle(cell)));

        // Once per frame, with the player's time. Gives back what of it is left for the game: a hard hit makes it stand still for a moment.
        public float Pass(float time)
        {
            _fx.Pass(time);
            time = _screen.Pass(time);
            Fx.Step(time);
            ShockWaves.Step(time);
            return time;
        }

        // The finger came down on this piece.
        public void Press(Piece p) => _motion.Play(p, _game.Movement.Press);

        // Call after each simulation step: everything runs in game time, effects start from that step's events.
        public void Step(float dt)
        {
            _motion.Watch(_sim.Board, dt);
            if (_sim.Events.Count > 0) _points.Read(_sim.Events);
            foreach (var e in _sim.Events) Read(e);
            StepEffects(dt);
        }

        // What does not depend on the board; also finishes when the game is over and the simulation stands still.
        public void StepEffects(float dt)
        {
            _time += dt;
            _points.Step(dt);
            _motion.Step(dt);
            _fx.Step(dt);
            _remains.Step(dt);
            _bonuses.Step(dt);
        }

        void Read(SimEvent e)
        {
            _bonuses.Read(e);
            switch (e)
            {
                case Matched m: _screen.Hit(_game.Screen.StrengthOf(m), Vector2.zero); break;
                case Created c: _remains.Pull(c.From, c.Cell); break; // its candies' Killed came before
                case Killed { Cell: { Row: >= 0 } } k: Destroy(k); break; // not above the board
                case Damaged d: Damage(d); break;
                case Spread s: _oozes[_sim.Board[s.To]] = new Ooze { From = BoardFx.Middle(s.From) - BoardFx.Middle(s.To), Eaten = s.Eaten, Start = _time }; break;
                case Recolored r:
                    _motion.Play(_sim.Board[r.Cell], _game.Blockers.Recolored);
                    _fx.Burst(BoardFx.Middle(r.Cell), _game.Particles.BonusCount, _game.Particles.BurstSpeed, _look.Colors);
                    break;
                case SwappedBack b:
                    if (_sim.Board[b.A] is { } a) _motion.Play(a, _game.Movement.Refused);
                    if (_sim.Board[b.B] is { } other) _motion.Play(other, _game.Movement.Refused);
                    break;
            }
        }

        void Destroy(Killed k)
        {
            var at = BoardFx.Middle(k.Cell, k.Type);
            if (_fx.Find(at, k.Type, true, out var where) is { } p)
            {
                _motion.Forget(p);
                at = where;
            }
            if (k.Type.Combines) return; // it fires
            _remains.Add(k, at);
            if (!k.Type.IsLarge) return;
            _fx.Ring(at, _look.Core, _game.Blockers.LargeRing, k.Type.Width);
            _fx.Burst(at, _game.Blockers.LargeGrains, _game.Particles.BonusSpeed, _look.Colors);
            _screen.Hit(_game.Screen.LargePieceGoes, at);
        }

        void Damage(Damaged d)
        {
            var hit = _fx.Find(BoardFx.Middle(d.Cell, d.Type), d.Type, false, out var at);
            if (hit != null) _motion.Play(hit, _game.Blockers.Damaged);
            var color = _fx.ShardsOf(d.Type, null);
            _fx.Shatter(at, _game.Destruction.ChipShards, Vector2.zero, color);
            _fx.Burst(at, _game.Destruction.ChipGrains, _game.Particles.BurstSpeed, color);
        }

        // The rest was played without being shown: what waited for its events is over.
        public void Skip() => _bonuses.Clear();

        // For cheats: framed cells, and the piece that a click would place.
        public IReadOnlyList<Cell> Framed { get; set; } = System.Array.Empty<Cell>();
        public (PieceType Type, PieceColor? Color, Cell At)? Ghost { get; set; }

        // A possible swap to show (a bonus to tap: both cells are its own), and for how long it is shown already.
        public ((Cell A, Cell B) Swap, float Age)? Hint { get; set; }

        // Seconds since the last tick of the clock or move once few are left, else null.
        public float? Hurry { get; set; }

        // --- Drawing ---

        // pulse = seconds the selected piece has been selected.
        public void Draw(Cell? selected, float pulse)
        {
            _painter.transform.SetLocalPositionAndRotation(_screen.Shift, Quaternion.Euler(0, 0, _screen.Roll));
            _mask.transform.SetLocalPositionAndRotation(_screen.Shift, Quaternion.Euler(0, 0, _screen.Roll));
            _painter.Begin(_sim.Board.Size, _sim.Board.Size);
            var middle = Vector2.one * ((_sim.Board.Size - 1) / 2f);
            _painter.Draw(_look.Board, middle, Vector2.one * (_sim.Board.Size + 2 * _look.BoardMargin), Color.white);
            if (selected is { } s) _painter.Draw(_look.Selection, BoardFx.Middle(s), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);

            _painter.Clipped = true; // pieces that come in above the board stay hidden
            foreach (var (at, p) in _sim.Board.Pieces(Layer.Bottom)) if (p.State != PieceState.Dying) AddJelly(p, at);
            foreach (var (at, p) in _sim.Board.Pieces(Layer.Main)) if (p.State != PieceState.Dying) AddPiece(p, at, selected == at ? pulse : -1);
            foreach (var (at, p) in _sim.Board.Pieces(Layer.Cover)) if (p.State != PieceState.Dying) AddPiece(p, at, -1);
            _fx.Flush(_jellies, _look.Jelly);
            _fx.Under.Draw(_painter);
            _fx.Flush(_plain);
            _fx.Flush(_shiny, _look.Shine);
            _fx.Flush(_balls, _look.Swirl);
            _fx.Flush(_lights, light: true);
            _fx.Flush(_covers);
            _painter.Clipped = false; // what is hit may fly over the rim
            _remains.Draw();
            _fx.DrawShards();

            _bonuses.DrawDark();
            _fx.Flush(_struck);
            _fx.Flush(_struckLights, light: true);
            _bonuses.Draw();
            _fx.Over.Draw(_painter);
            _remains.DrawDrops();

            for (int i = 0; i < Framed.Count; i++) _painter.Draw(_look.Selection, BoardFx.Middle(Framed[i]), Vector2.one * (1 + 2 * _look.SelectionMargin), Color.white);
            if (Ghost is var (type, color, over)) _fx.Draw(_look.SpriteOf(type, color), BoardFx.Middle(over, type), new Vector2(type.Width, type.Height) * _look.PieceSize, Color.white.Faded(0.6f));
            _screen.DrawHurry(Hurry, _sim.Limit == Limit.Moves);
            _painter.End();
            DrawPoints();
        }

        void AddJelly(Piece p, Cell at)
        {
            var look = _game.Blockers;
            var pose = _motion.PoseOf(p);
            float amount = Mathf.Lerp(look.JellyRest, look.JellyLanding, _motion.ShockOf(_sim.Board[at]));
            _jellies.Add(new BoardFx.Drawn { Sprite = _look.SpriteOf(p.Type, p.Color, (float)p.Hp / p.Type.Hp), At = BoardFx.Middle(at, p.Type), Size = pose.Size * _look.PieceSize, Values = Fx.Jelly((at.Row * 3 + at.Col * 5) / 16f, amount), Angle = pose.Angle });
        }

        void AddPiece(Piece p, Cell at, float pulse)
        {
            var type = p.Type;
            var move = _game.Movement;
            float t = p.Progress;
            var offset = BoardFx.ToUnity(p.Offset);
            var pose = _motion.PoseOf(p);
            float stretch = _motion.StretchOf(p);

            // The rules move swaps and reshuffles at an even speed: here they follow their curves on the same way.
            if (p.State == PieceState.Swapping)
            {
                float along = move.SwapStretch.Evaluate(t);
                pose.Size *= offset.x != 0 ? Turned(Juice.Stretched(along)) : Juice.Stretched(along);
                if (t < 1) offset *= (1 - move.Swap.Evaluate(t)) / (1 - t);
            }
            else if (p.State == PieceState.Shuffling && t < 1)
            {
                offset *= (1 - move.Reshuffle.Evaluate(t)) / (1 - t);
                pose.Size *= move.ReshuffleSize.Evaluate(t);
            }

            var center = BoardFx.Middle(at, type) + offset;
            if (type.Layer == Layer.Main) center += Lean(at) + new Vector2(pose.Side, 0) + _motion.PushAt(center) + _bonuses.SwayAt(center);
            if (_oozes.TryGetValue(p, out var ooze)) FlowOut(p, ooze, ref center, ref pose);
            else if (p.State == PieceState.Growing) pose.Size *= move.Grow.Evaluate(t);

            if (pulse >= 0) pose *= move.Selected.Loop(pulse);
            if (type.IsBonus)
            {
                pose *= Hint is var (tap, shown) && tap.A == at && tap.B == at ? _game.Hints.Tap.Loop(shown) : _game.Bonuses.Waits.Loop(_time + (at.Row + at.Col) * _game.Bonuses.WaitsLater);
            }
            if (type.Act == Act.Spread) pose *= _game.Blockers.SlimeBreath.Loop(_time + at.Row * 0.4f + at.Col * 0.23f);
            bool struck = _bonuses.IsStruck(p, ref center, out var shock);
            if (struck) pose *= shock;

            var span = (new Vector2(type.Width, type.Height) - Vector2.one * (1 - _look.PieceSize)) / _look.PieceSize; // 1 for a single cell
            var size = pose.Size * Juice.Stretched(stretch) * span * _look.PieceSize;
            center.y -= stretch / 2 * _look.PieceSize * span.y; // its lower edge stays in place
            Add(p, at, center, size, pose, pulse >= 0, struck);
        }

        static Vector2 Turned(Vector2 v) => new(v.y, v.x);

        void Add(Piece p, Cell at, Vector2 center, Vector2 size, in Pose pose, bool selected, bool struck)
        {
            var type = p.Type;
            var drawn = new BoardFx.Drawn { Sprite = _look.SpriteOf(type, p.Color, (float)p.Hp / type.Hp), At = center, Size = size, Values = Color.white, Angle = pose.Angle };
            bool ball = type.Effect == Effect.Color;
            if (ball) drawn.Values = Fx.Swirl(_time * _game.Bonuses.BallTurns + at.Col * 0.3f);
            else if (type.IsBonus) drawn.Values = Fx.Shine((at.Row + at.Col) / 14f, _game.Bonuses.Shine);
            (struck ? _struck : ball ? _balls : type.IsBonus ? _shiny : type.Layer == Layer.Cover ? _covers : _plain).Add(drawn);
            if (selected) _fx.DrawFx(_look.Outline, drawn.Sprite, center, size, Fx.Outline(_game.Movement.SelectedOutline), pose.Angle); // its light, behind all pieces

            drawn.Values = Color.white;
            if (_look.CracksOf(type, p.Hp) is { } cracks) (type.Layer == Layer.Cover ? _covers : _plain).Add(new BoardFx.Drawn { Sprite = cracks, At = center, Size = size, Values = Color.white, Angle = pose.Angle });
            float light = LightOf(p, at);
            if (light > 0 && _look.LightOf(type, p.Color) is { } lit) _lights.Add(new BoardFx.Drawn { Sprite = lit, At = center, Size = size, Values = Color.white.Faded(light), Angle = pose.Angle });
            if (pose.Light <= 0) return;
            drawn.Values = Color.white.Faded(pose.Light);
            (struck ? _struckLights : _lights).Add(drawn);
        }

        // A new slime comes out of the one beside it and eats the candy.
        void FlowOut(Piece p, in Ooze ooze, ref Vector2 center, ref Pose pose)
        {
            var look = _game.Blockers;
            float t = (_time - ooze.Start) / look.OozeTime;
            if (t >= 1) { _oozes.Remove(p); return; }
            float eaten = look.OozeEaten.Evaluate(t);
            _plain.Add(new BoardFx.Drawn { Sprite = _look.SpriteOf(ooze.Eaten.Type, ooze.Eaten.Color), At = center, Size = Vector2.one * (_look.PieceSize * eaten), Values = Color.white.Faded(eaten) });
            center += ooze.From * (1 - look.OozeWay.Evaluate(t));
            var along = Juice.Stretched(look.OozeStretch.Evaluate(t));
            pose.Size *= ooze.From.x != 0 ? Turned(along) : along;
        }

        Vector2 Lean(Cell at)
        {
            if (Hint is not var ((a, b), age) || (at != a && at != b)) return Vector2.zero;
            return new Vector2(b.Col - a.Col, b.Row - a.Row) * ((at == a ? 1 : -1) * _game.Hints.Lean.Loop(age, _game.Hints.LeanTime));
        }

        // How bright the light part of a bonus or chameleon is now.
        float LightOf(Piece p, Cell at)
        {
            var type = p.Type;
            if (type.IsBonus) return _game.Bonuses.WaitLight;
            if (type.Act != Act.Recolor || p.State != PieceState.Idle || _sim.Board.IsHeld(at)) return 0;
            float near = Warning(type);
            return near > 0 ? near * _game.Blockers.WarnBlink.Loop(_time, _game.Blockers.WarnBlinkTime) : 0;
        }

        // 0..1: how near its next turn is.
        float Warning(PieceType type)
        {
            float left = _sim.UntilTurn(type);
            return _sim.Limit == Limit.Time ? Mathf.Max(0, 1 - left / _game.Blockers.WarnTime) : left <= 1 ? _game.Blockers.WarnByMoves : 0;
        }

        void DrawPoints()
        {
            var look = _game.Score;
            for (int i = 0; i < Mathf.Max(_labels.Count, _points.Labels.Count); i++)
            {
                if (i == _labels.Count) _labels.Add((Instantiate(_pointsLabel, _painter.transform), -1));
                var (text, points) = _labels[i];
                bool shown = i < _points.Labels.Count;
                if (text.gameObject.activeSelf != shown) text.gameObject.SetActive(shown);
                if (!shown) continue;
                var l = _points.Labels[i];
                float t = l.Quiet / look.PointsLife;
                l.Risen = Mathf.Max(l.Risen, look.PointsRise.Evaluate(t)); // more points must not pull it down again
                text.transform.localPosition = _painter.Place(l.At - new Vector2(0, l.Risen));
                text.transform.localScale = Vector3.one * (look.PointsPop.Evaluate(l.Age / look.PointsPopTime) * look.PointsSize.Evaluate(l.Points));
                if (points != l.Points)
                {
                    text.SetText("{0}", l.Points);
                    _labels[i] = (text, l.Points);
                }
                text.color = l.Color.Faded(look.PointsFade.Evaluate(t));
            }
        }
    }
}
