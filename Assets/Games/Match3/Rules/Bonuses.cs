using System.Numerics;

namespace Gamebox.Match3.Rules;

// Which bonus a match creates, and what fired bonuses do; all of it waits until the match or hit that fired it is done.
// A combo is made of what single bonuses do: rockets, blasts, butterflies and volleys, only larger or more of them.
class Bonuses(Simulation sim, GameConfig cfg, Random rng, Dictionary<string, PieceType> types)
{
    public IReadOnlyList<Destroyer> Destroyers => _destroyers;
    public IReadOnlyList<Flyer> Flyers => _flyers;
    public bool Active => _destroyers.Count > 0 || _fuses.Count > 0 || _flyers.Count > 0 || _splashes.Count > 0 || _volleys.Count > 0 || _combos.Count > 0;

    readonly List<Destroyer> _destroyers = [];
    readonly List<(Cell At, int Id, float T)> _fuses = [];
    readonly List<Flyer> _flyers = [];
    readonly List<(Cell At, PieceColor Color)> _splashes = [];
    readonly List<Volley> _volleys = [];
    readonly List<(Cell At, PieceType A, PieceType B, int Id, float T)> _combos = [];
    int _lastId;
    Board Board => sim.Board;

    static Vector2 Middle(Cell at) => new(at.Col, at.Row);

    // 5+ in a line -> colour ball; H x V crossing -> bomb; exactly 4 -> rocket across the run; a 2x2 square -> butterfly. The first that applies wins.
    // destroyed = the matched cells whose candy died: only they can hold it.
    public (Cell, PieceType)? For(List<Run> group, List<Cell> destroyed, IReadOnlyList<Cell> moved)
    {
        var runs = group.FindAll(r => !r.IsSquare);
        var cross = runs.Where(r => r.IsHorizontal).SelectMany(r => r.Cells)
            .Intersect(runs.Where(r => !r.IsHorizontal).SelectMany(r => r.Cells)).ToList();
        string? type = runs.Exists(r => r.Cells.Count >= cfg.Bonuses.BallRun) ? "color_ball"
            : cross.Count > 0 ? "bomb"
            : runs.Find(r => r.Cells.Count == cfg.Bonuses.RocketRun) is { } line ? line.IsHorizontal ? "line_v" : "line_h"
            : runs.Count < group.Count ? "butterfly" : null;
        if (type == null || destroyed.Count == 0) return null;
        // Placement: the piece moved last, else the crossing (for a bomb the other way round), else lowest-then-leftmost (16, 24).
        var (last, middle) = (destroyed.Where(moved.Contains), cross.Where(destroyed.Contains));
        var at = (type == "bomb" ? middle.Concat(last) : last.Concat(middle))
            .Append(destroyed.OrderByDescending(c => c.Row).ThenBy(c => c.Col).First()).First();
        return (at, types[type]);
    }

    // Seconds from Fired to what it does.
    public float WaitOf(Effect effect) => effect switch
    {
        Effect.Bomb => cfg.Bonuses.BombDelay,
        Effect.LineH or Effect.LineV => cfg.Bonuses.RocketDelay,
        Effect.Color => cfg.Bonuses.ColorCharge + cfg.Bonuses.ColorTime + cfg.Bonuses.ColorHold,
        _ => 0,
    };

    // at = the cell it is drawn in, pos = where exactly. with = the colour of what it was swapped with, if that fired it.
    public void Fire(Cell at, Vector2 pos, Effect effect, PieceColor? color, FiredBy by, PieceColor? with = null)
    {
        int id = ++_lastId;
        sim.Events.Add(new Fired(at, effect, color, by, id));
        switch (effect)
        {
            case Effect.Bomb: _fuses.Add((at, id, 0)); break;
            case Effect.LineH or Effect.LineV: Launch(at, effect == Effect.LineH, effect == Effect.LineV, 0, id); break;
            case Effect.Fly: _flyers.Add(new(pos, id)); break;
            case Effect.Paint when color is { } paint: _splashes.Add((at, paint)); break;
            case Effect.Color: _volleys.Add(new(at, id, FiredBy.ColorBall) { Color = with, T = -cfg.Bonuses.ColorCharge, Time = cfg.Bonuses.ColorTime, Pause = cfg.Bonuses.ColorHold }); break;
        }
    }

    // Two bonuses that were swapped with each other are used up: they melt together before anything happens.
    public void Combine(Cell at, Cell from, PieceType dragged, PieceType other)
    {
        sim.Events.Add(new ComboStarted(at, from, dragged, other, ++_lastId));
        _combos.Add((at, dragged, other, _lastId, 0));
    }

    // The left over moves: random candies turn into bonuses and go off. False if there is none.
    public bool StartFinale(int count, IReadOnlyList<(PieceType Type, int Weight)> gives)
    {
        var plain = Board.Cells.Where(sim.IsPlain).Select(c => Board[c]).ToArray();
        rng.Shuffle(plain);
        count = Math.Min(count, plain.Length);
        if (count <= 0) return false;
        var f = cfg.Finale;
        sim.Events.Add(new FinaleStarted(count));
        _volleys.Add(new(default, ++_lastId, FiredBy.Finale) { Targets = plain[..count], Into = () => Generator.Pick(rng, gives), Time = f.TurnGap * count, Pause = f.Pause, FireTime = f.FireGap * count });
        return true;
    }

    public void Tick(float dt)
    {
        Combos(dt);
        Fuses(dt);
        Flights(dt);
        Flutter(dt);
        Splash();
        Volleys(dt);
    }

    void Combos(float dt)
    {
        for (int i = _combos.Count - 1; i >= 0; i--)
        {
            var (at, a, b, id, t) = _combos[i];
            if ((t += dt) < cfg.Combos.MergeTime) { _combos[i] = (at, a, b, id, t); continue; }
            _combos.RemoveAt(i);
            Combo(at, a, b, id);
        }
    }

    void Combo(Cell at, PieceType a, PieceType b, int id)
    {
        var c = cfg.Combos;
        if (With(Effect.Color) is { } turned)
        {
            if (turned.Effect == Effect.Color) Blast(at, Board.Size, c.BoardStrength, id);
            else _volleys.Add(new(at, id, FiredBy.ColorBall) { Into = () => turned.IsRocket ? types[rng.Next(2) == 0 ? "line_h" : "line_v"] : turned, Time = c.TurnTime, Pause = c.TurnPause, FireTime = c.FireTime });
        }
        else if (With(Effect.Fly) is { } carried)
        {
            int count = carried.Effect == Effect.Fly ? c.Butterflies : 1;
            for (int i = 0; i < count; i++) _flyers.Add(new(Middle(at), id, carried.Effect == Effect.Fly ? null : carried));
        }
        else if (With(Effect.Bomb) is { } other)
        {
            if (other.Effect == Effect.Bomb) Blast(at, c.BigBombRadius, c.Strength, id);
            else Launch(at, true, true, c.RocketBombReach, id);
        }
        else Launch(at, true, true, 0, id);

        // What this effect is combined with; null if it is not in the combo.
        PieceType? With(Effect effect) => a.Effect == effect ? b : b.Effect == effect ? a : null;
    }

    void Launch(Cell at, bool row, bool column, int reach, int id)
    {
        sim.Events.Add(new Launched(at, row, column, reach, id));
        var hit = new HashSet<Piece>();
        for (int side = -reach; side <= reach; side++)
            for (int dir = -1; dir <= 1; dir += 2)
            {
                if (row) Add(new(at.Row + side, at.Col), new(dir, 0));
                if (column) Add(new(at.Row, at.Col + side), new(0, dir));
            }

        void Add(Cell from, Vector2 dir) { if (Board.InBounds(from)) _destroyers.Add(new(from, dir, id, hit) { Dist = -cfg.Bonuses.RocketDelay * cfg.Bonuses.RocketSpeed }); }
    }

    void Blast(Cell at, int radius, int strength, int id)
    {
        sim.Events.Add(new Exploded(at, radius, strength, id));
        var once = new HashSet<Piece>();
        for (int r = -radius; r <= radius; r++)
            for (int c = -radius; c <= radius; c++)
                sim.Hit(new(at.Row + r, at.Col + c), Cause.Bonus, once, new(Source.Blast, Middle(at)));
    }

    void Fuses(float dt)
    {
        for (int i = _fuses.Count - 1; i >= 0; i--)
        {
            var (at, id, t) = _fuses[i];
            if ((t += dt) < cfg.Bonuses.BombDelay) { _fuses[i] = (at, id, t); continue; }
            _fuses.RemoveAt(i);
            Blast(at, cfg.Bonuses.BombRadius, cfg.Bonuses.BombStrength, id);
        }
    }

    // Destroyers hit each cell when they reach its centre and vanish once past the edge (spec 20-22).
    void Flights(float dt)
    {
        if (_destroyers.Count == 0) return;
        foreach (var d in _destroyers.ToList())
        {
            d.Dist += cfg.Bonuses.RocketSpeed * dt;
            Cell at = d.From;
            var blow = new Blow(Source.Rocket, Middle(d.From));
            while (d.Done < (int)d.Dist && Board.InBounds(at))
            {
                d.Done++;
                at = new(d.From.Row + (int)d.Dir.Y * d.Done, d.From.Col + (int)d.Dir.X * d.Done);
                sim.Hit(at, Cause.Bonus, d.Hit, blow);
                // A piece falling past may have just crossed into the cell behind.
                if (d.Dir.Y < 0) sim.Hit(at with { Row = at.Row + 1 }, Cause.Bonus, d.Hit, blow);
            }
            if (!Board.InBounds(at)) _destroyers.Remove(d);
        }
    }

    // Butterflies follow their target, also while it falls, and hit it once. Without one they leave over the top edge, but first drop what they carry.
    void Flutter(float dt)
    {
        if (_flyers.Count == 0) return;
        foreach (var f in _flyers.ToList())
        {
            if (!f.Leaving && (f.Target is not { Type.HitByBonus: true } || sim.PosOf(f.Target) == null)) f.Leaving = (f.Target = Choose(f)) == null;
            var way = !f.Leaving ? sim.PosOf(f.Target!)!.Value - f.Pos : f.Cargo != null ? Vector2.Zero : new(0, -1 - f.Pos.Y);
            float step = cfg.Bonuses.FlySpeed * dt;
            if (way.Length() > step)
            {
                f.Way = Vector2.Normalize(way);
                f.Pos += f.Way * step;
                continue;
            }
            _flyers.Remove(f);
            var from = f.Pos;
            f.Pos += way;
            if (!f.Leaving) sim.Strike(f.Target!, new(Source.Butterfly, from));
            if (f.Cargo is { } cargo) Fire(new(OnBoard(f.Pos.Y), OnBoard(f.Pos.X)), f.Pos, cargo.Effect, null, FiredBy.Butterfly);
        }

        int OnBoard(float place) => Math.Clamp((int)MathF.Floor(place + 0.5f), 0, Board.Size - 1);
    }

    // A random piece whose hit brings a goal nearer, if it can one no other butterfly is after, or one that needs more hits than it gets; else a random candy.
    Piece? Choose(Flyer flyer)
    {
        bool Wanted(Piece? p) => p is { State: not PieceState.Dying } && (p.Type.HitByBonus || p.Type.HitByAbove) && sim.Wanted(p.Type);
        var others = _flyers.Where(f => f != flyer && f.Target != null).Select(f => f.Target).ToList();
        var hits = Board.Cells.Select(at => (At: at, sim.Target(at, Cause.Bonus)?.Piece)).Where(t => t.Piece != null).ToList();
        // Of the piece hit, what it covers (unless a free cell of that can be hit), and the jelly under it.
        bool Helps(Cell at, Piece hit) => Wanted(hit) || (hit.Type.Layer == Layer.Cover && Wanted(Board[at]) && !hits.Exists(t => t.Piece == Board[at])) || Wanted(Board[at, Layer.Bottom]);
        var goals = hits.Where(t => Helps(t.At, t.Piece!)).Select(t => t.Piece!).Distinct().ToArray();
        var candies = hits.Where(t => t.Piece!.Color != null).Select(t => t.Piece!).Distinct().ToArray();
        Piece[] Free(Piece[] from) => [.. from.Where(p => !others.Contains(p))];
        var from = new[] { Free(goals), [.. goals.Where(p => others.Count(o => o == p) < p.Hp)], Free(candies), goals, candies }.FirstOrDefault(c => c.Length > 0);
        return from?[rng.Next(from.Length)];
    }

    void Splash()
    {
        if (_splashes.Count == 0) return;
        foreach (var (center, color) in _splashes)
        {
            var cells = new List<Cell>();
            foreach (var (from, at, p) in sim.Shown())
            {
                if (p.Color == null || Board.IsHeld(from) || Math.Max(Math.Abs(at.Row - center.Row), Math.Abs(at.Col - center.Col)) > cfg.Bonuses.PaintRadius) continue;
                p.Color = color;
                cells.Add(at);
            }
            sim.Events.Add(new Painted(center, color, cells));
        }
        _splashes.Clear();
    }

    void Volleys(float dt)
    {
        for (int i = _volleys.Count - 1; i >= 0; i--) // new ones come at the end
        {
            var v = _volleys[i];
            v.T += dt;
            if (v.T < 0) continue; // still charging
            v.Targets ??= Candies(v.From, v.Color);
            int count = v.Targets.Length;
            for (; v.Done < count && v.T >= v.Time * v.Done / count; v.Done++) v.Targets[v.Done] = Reach(v, v.Targets[v.Done]!);
            if (v.Done < count) continue;
            if (v.Into != null)
            {
                for (; v.Fired < count && v.T >= v.Time + v.Pause + v.FireTime * v.Fired / count; v.Fired++)
                    if (v.Targets[v.Fired] is { } bonus) sim.Fire(bonus, v.By);
                if (v.Fired < count) continue;
            }
            else
            {
                if (v.T < v.Time + v.Pause) continue;
                foreach (var p in v.Targets)
                    if (p != null) sim.Strike(p, new(Source.Zap, Middle(v.From)));
            }
            _volleys.RemoveAt(i);
        }
    }

    // Without Into the candy is hit later, with all others. Else it turns into the bonus that this returns; what is under ice or has its own ways is only hit.
    Piece? Reach(Volley v, Piece p)
    {
        if (sim.PosOf(p) is not { } pos) return null;
        bool finale = v.By == FiredBy.Finale;
        if (!finale) sim.Events.Add(new Zapped(v.From, pos, p.Color, v.Id));
        if (v.Into == null) return p;
        if (sim.Turn(p, v.Into) is var (at, bonus))
        {
            sim.Events.Add(finale ? new FinaleBonus(at, bonus.Type, v.Done, v.Targets!.Length) : new Transformed(at, bonus.Type, v.Id));
            return bonus;
        }
        sim.Strike(p, new(Source.Zap, Middle(v.From)));
        return null;
    }

    // All of the colour, else of the most common one, the nearest first. What another colour ball is after is as good as gone.
    Piece[] Candies(Cell from, PieceColor? color)
    {
        var all = sim.Shown().Where(s => s.Piece.Color != null && !_volleys.Exists(v => v.Targets != null && v.Targets.Contains(s.Piece))).ToList();
        color ??= all.GroupBy(s => s.Piece.Color).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault()?.Key;
        return [.. all.Where(s => s.Piece.Color == color).OrderBy(s => Vector2.DistanceSquared(Middle(s.At), Middle(from))).Select(s => s.Piece).Distinct()];
    }

    // Candies that are reached one after another within Time, and after a pause are all hit at once. With Into each turns into a bonus, and after the pause they go off in the same order.
    class Volley(Cell from, int id, FiredBy by)
    {
        public readonly Cell From = from;
        public readonly int Id = id;
        public readonly FiredBy By = by;
        public PieceColor? Color; // null = the most common one
        public Func<PieceType>? Into;
        public float Time, Pause, FireTime;
        public Piece?[]? Targets; // null until it is charged: then the match or hit that fired it is done too
        public int Done, Fired;
        public float T;
    }
}
