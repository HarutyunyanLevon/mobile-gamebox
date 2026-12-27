using System.Numerics;

namespace Gamebox.Match3.Rules;

// Runs the phases of a tick in order and owns what they share: the events, the chain and how a piece is hit and dies.
public class Simulation
{
    public Board Board { get; }
    public List<SimEvent> Events { get; } = [];
    public IReadOnlyList<Destroyer> Destroyers => _bonuses.Destroyers;
    public IReadOnlyList<Flyer> Flyers => _bonuses.Flyers;
    public int Chain { get; private set; } // match passes since the board was last fully idle, at most MaxMultiplier
    public Dictionary<string, PieceType> Types { get; }
    public bool Reshuffling => _reshuffler.Active;
    public bool IsStuck { get; private set; } // no moves were left and no reshuffle could make one: the game is over
    public bool Ending { get; set; } // the game is over once the board is at rest: no reshuffle starts any more, and no piece acts
    public Func<PieceType, bool> Wanted { get; set; } = _ => false; // what the goals still need: butterflies go there first
    public Limit Limit { get; set; }
    public int MovesInFlight => _swaps.Count + _taps.Count; // each may still cost a move

    static readonly Layer[] Layers = Missing.Values<Layer>();
    readonly GameConfig _cfg;
    readonly Random _rng;
    readonly Falling _falling;
    readonly Swaps _swaps;
    readonly Bonuses _bonuses;
    readonly Reshuffler _reshuffler;
    readonly Actors _actors;
    readonly List<Cell> _smashes = [], _taps = [];
    readonly IReadOnlyList<(PieceType Type, int Weight)> _drops, _finaleGives;
    bool _destroyAll, _reshuffle;
    bool _rested; // still since the last search for a possible move

    public Simulation(Board board, Random rng, GameConfig cfg, Dictionary<string, PieceType> types, IReadOnlyList<(PieceType Type, int Weight)> spawn)
    {
        (Board, Types, _cfg, _rng) = (board, types, cfg, rng);
        _falling = new(board, rng, cfg, spawn, Events);
        _swaps = new(board, cfg, Events);
        _bonuses = new(this, cfg, rng, types);
        _reshuffler = new(board, rng, cfg);
        _actors = new(board, rng, cfg, Events);
        _drops = Weights("Drops", cfg.Bonuses.Drops);
        _finaleGives = Weights("Finale", cfg.Finale.Gives);
    }

    List<(PieceType, int)> Weights(string name, Amount[] from) => [.. from.Select(a =>
        Types.GetValueOrDefault(a.Piece) is { Layer: Layer.Main, IsLarge: false } type && a.Count > 0 ? (type, a.Count) : throw new InvalidDataException($"{name}: '{a.Piece}' is no Main piece of one cell, or its weight is not above 0"))];

    public bool TrySwap(Cell a, Cell b) => !_taps.Contains(a) && !_taps.Contains(b) && _swaps.TryStart(a, b);

    // A tap on a bonus. It fires in the next Tick, because only events of a Tick are scored and logged.
    public bool TryFire(Cell at)
    {
        if (Reshuffling || _taps.Contains(at) || !Matcher.CanFire(Board, at)) return false;
        _taps.Add(at);
        return true;
    }

    // Left over moves turn candies into bonuses that go off. False if there is nothing to turn.
    internal bool StartFinale(int count) => _finaleGives.Count > 0 && _bonuses.StartFinale(count, _finaleGives);

    // Replaces the resting pieces (or fills the empty cells) on the type's layer, with the top-left cell here; the next Tick finds any match.
    public bool Place(Cell at, PieceType type, PieceColor? color)
    {
        if (!Board.Fits(at, type) || type.CellsFrom(at).Any(c => Busy(c, type.Layer))) return false;
        Board[at, type.Layer] = new Piece(type, color);
        _rested = false;
        return true;
    }

    // Also an empty cell that a piece may still be falling or sliding through, on its way to one further down, or is dying in.
    bool Busy(Cell at, Layer layer) => Board[at, layer] is { State: not PieceState.Idle }
        || (layer == Layer.Main && Board[at] == null && Board.Cells.Any(c => c.Row > at.Row && Math.Abs(c.Col - at.Col) <= 1 && Board[c] is { } p && (p.State == PieceState.Falling || p.Offset.Y < 0)));

    // Runs inside the next Tick, because only events of a Tick are scored and logged.
    public void DestroyAll() => _destroyAll = true;

    // A hit from outside on what is drawn here, as from a bonus. False if it would hit nothing.
    public bool TrySmash(Cell at)
    {
        if (Reshuffling || Target(at, Cause.Bonus) == null) return false;
        _smashes.Add(at);
        return true;
    }

    // Waits until the board is at rest. False if one waits or runs already.
    public bool TryReshuffle()
    {
        if (Reshuffling || _reshuffle) return false;
        return _reshuffle = true;
    }

    public float UntilTurn(PieceType type) => _actors.Left(type, Limit); // seconds or moves, infinite if it never acts

    public void Tick(float dt)
    {
        Events.Clear();
        Tap();
        if (_destroyAll && !Reshuffling) KillAll();
        Smash();
        Deaths(dt);
        _bonuses.Tick(dt);
        _falling.Gravity();
        _falling.Fall(dt);
        // Swaps resolve after gravity so a finished swap's match is caught by the pass below before anything can fall.
        _swaps.Tick(dt);
        if (!_reshuffler.Tick(dt) && Matcher.FindMove(Board) == null)
        {
            IsStuck = _rested = true; // no new search, so no new try, until something changes
            Events.Add(new NoMoves());
        }
        FireSwapped();
        Collect();
        bool atRest = !Matches() && AllIdle();
        if (!Ending && !Reshuffling && _actors.Tick(dt, Types, Limit, atRest)) atRest = false;
        if (atRest) Rest();
        else _rested = false;
    }

    void Tap()
    {
        if (_taps.Count == 0) return;
        foreach (var at in _taps)
            if (Matcher.CanFire(Board, at)) Kill(at, Layer.Main, new(Source.Fired, Middle(at)), FiredBy.Tap); // a cheat may have replaced it
        _taps.Clear();
    }

    // Two bonuses make a combo where the dragged one is now. One alone fires, unless it is in a match now and fires with that.
    void FireSwapped()
    {
        if (_swaps.CutShort.Count > 0)
        {
            for (int i = 0; i < _swaps.CutShort.Count; i++) Fire(_swaps.CutShort[i], FiredBy.Swap); // may add another
            _swaps.CutShort.Clear();
        }
        if (_swaps.Moved.Count == 0) return;
        var runs = Matcher.FindRuns(Board);
        for (int i = 0; i < _swaps.Moved.Count; i += 2) // pairs
        {
            var (from, to) = (_swaps.Moved[i], _swaps.Moved[i + 1]);
            var (other, dragged) = (Board[from]!, Board[to]!);
            if (other.Type.Combines && dragged.Type.Combines)
            {
                _bonuses.Combine(to, from, dragged.Type, other.Type);
                foreach (var at in new[] { to, from }) Kill(at, Layer.Main, new(Source.Combo, Middle(to)), fires: false, wait: _cfg.Combos.MergeTime);
                continue;
            }
            foreach (var (at, p, with) in new[] { (to, dragged, other), (from, other, dragged) })
                if (p.Type.IsBonus && !runs.Any(r => r.Cells.Contains(at))) Kill(at, Layer.Main, new(Source.Fired, Middle(at)), FiredBy.Swap, with.Color);
        }
    }

    static Vector2 Middle(Cell at) => new(at.Col, at.Row);

    void Collect()
    {
        for (int c = 0; c < Board.Size; c++)
        {
            var at = new Cell(Board.Size - 1, c);
            if (Board[at] is not { State: PieceState.Idle, Type.Collect: true } || Board.IsHeld(at)) continue;
            Kill(at, Layer.Main, new(Source.Collect, Middle(at)));
        }
    }

    void KillAll()
    {
        _destroyAll = _rested = false;
        Chain = Math.Max(1, Chain);
        foreach (var layer in Layers)
            foreach (var (at, _) in Board.Pieces(layer)) Kill(at, layer, new(Source.Cheat, Middle(at)));
    }

    void Smash()
    {
        if (_smashes.Count == 0) return;
        _rested = false;
        Chain = Math.Max(1, Chain);
        foreach (var at in _smashes) Hit(at, Cause.Bonus, [], new(Source.Hammer, Middle(at)));
        _smashes.Clear();
    }

    void Deaths(float dt)
    {
        foreach (var layer in Layers)
            foreach (var (at, p) in Board.Pieces(layer))
            {
                if (p.State is not (PieceState.Dying or PieceState.Cracked) || (p.Progress += dt / (p.State == PieceState.Dying ? _cfg.Movement.DeathTime : _cfg.Blockers.CrackTime)) < 1) continue;
                if (p.State == PieceState.Cracked)
                {
                    p.State = PieceState.Idle;
                    p.Progress = 0;
                    continue;
                }
                Board[at, layer] = null;
                Events.Add(new Destroyed(at));
                // Only now, so that what destroyed the piece does not hit its drop too. A collected piece leaves none.
                if (layer == Layer.Main && !p.Type.Collect && p.Type.DropChance > 0 && _rng.NextSingle() < p.Type.DropChance)
                    Drop(at with { Row = at.Row + p.Type.Height - 1 }, p.Offset); // at the bottom of a large piece
            }
    }

    void Drop(Cell at, Vector2 offset)
    {
        if (_drops.Count == 0) return;
        var type = Generator.Pick(_rng, _drops);
        Board[at] = new Piece(type) { Offset = offset, State = offset == Vector2.Zero ? PieceState.Growing : PieceState.Falling };
        if (type.HasColor) Generator.Recolor(Board, _rng, _cfg.Game.Colors, at);
        Events.Add(new Dropped(DrawnAt(at), type));
    }

    internal bool IsPlain(Cell at) => !Board.IsHeld(at) && Board[at] is { State: PieceState.Idle, Type.IsPlain: true };

    void RewardChain()
    {
        var plain = Board.Cells.Where(IsPlain).ToArray();
        if (plain.Length > 0) Drop(plain[_rng.Next(plain.Length)], Vector2.Zero);
    }

    // Apart from Match, whose lambdas make garbage even when there is nothing to match.
    bool Matches() => Matcher.FindRuns(Board) is { Count: > 0 } runs && Match(runs);

    bool Match(IReadOnlyList<Run> found)
    {
        // A match that can hit nothing now, such as one under cracked ice only, waits.
        var groups = Matcher.Groups(found).Select(g => (Runs: g, Cells: g.SelectMany(r => r.Cells).Distinct().ToList()))
            .Where(g => g.Cells.Any(c => Target(c, Cause.Match) != null)).ToList();
        if (groups.Count == 0) return false;
        int before = Chain;
        Chain = Math.Min(Chain + 1, _cfg.Score.MaxMultiplier);
        var matched = new List<(PieceColor?, List<Cell>, int)>();
        var all = groups.SelectMany(g => g.Cells).ToHashSet();
        foreach (var (runs, cells) in groups)
        {
            int kills = Events.Count(e => e is Killed);
            var once = new HashSet<Piece>();
            var by = new Blow(Source.Match, cells.Aggregate(Vector2.Zero, (sum, c) => sum + Middle(c)) / cells.Count);
            foreach (var cell in cells) Hit(cell, Cause.Match, once, by);
            foreach (var cell in cells.SelectMany(c => c.Neighbours()).Distinct().Where(c => !all.Contains(c))) Hit(cell, Cause.Near, once, by);
            matched.Add((Board[cells[0]]!.Color, cells, Events.Count(e => e is Killed) - kills));
            // The candy at the bonus cell dies too (and fires if it is a bonus).
            if (_bonuses.For(runs, cells.FindAll(c => Board[c]!.State == PieceState.Dying), _swaps.Moved) is not var (at, type)) continue;
            Board[at, type.Layer] = new Piece(type, Board[at]!.Color);
            Events.Add(new Created(at, type, cells));
        }
        Events.Add(new Matched(matched, Chain));
        if (before < _cfg.Bonuses.ChainBonus && Chain >= _cfg.Bonuses.ChainBonus) RewardChain();
        return true;
    }

    void Rest()
    {
        if (Ending) Chain = 0; // the finale starts anew
        if (Ending || (_rested && !_reshuffle)) return;
        _rested = true;
        Chain = 0;
        bool dead = Matcher.FindMove(Board) == null;
        if (!dead && !_reshuffle) return;
        _reshuffle = false;
        _reshuffler.Start();
        Events.Add(new ReshuffleStarted(!dead));
    }

    // The cell a grid cell's piece is drawn in: its centre is inside. May be above the board; swapping pieces count by their grid cell.
    Cell DrawnAt(Cell at)
    {
        if (Board[at] is not { State: not PieceState.Swapping } p) return at;
        int row = (int)MathF.Floor(at.Row + p.Offset.Y + 0.5f);
        return new(row, row == at.Row ? at.Col : at.Col + Math.Sign(p.Offset.X)); // a slide crosses both borders at once
    }

    // The living Main pieces that are drawn on the board: their grid cell and the one they are drawn in, for each cell of a large one.
    internal IEnumerable<(Cell From, Cell At, Piece Piece)> Shown() => Board.Cells
        .Where(c => Board[c] is { State: not PieceState.Dying }).Select(c => (c, DrawnAt(c), Board[c]!)).Where(s => Board.InBounds(s.Item2));

    // Where the middle of a piece is drawn (X = col, Y = row); null once it is dying or gone.
    internal Vector2? PosOf(Piece p) => p.State != PieceState.Dying && CellOf(p) is { } at ? p.Type.Middle(at) + p.Offset : null;
    Cell? CellOf(Piece p)
    {
        foreach (var at in Board.Cells)
            if (Board[at, p.Type.Layer] == p) return at;
        return null;
    }

    // The top-most piece in the cell that the cause can damage, and its grid cell; a Main piece counts where it is drawn, even mid-fall or slide.
    internal (Cell From, Piece Piece)? Target(Cell at, Cause cause)
    {
        if (!Board.InBounds(at)) return null;
        if (Board[at, Layer.Cover] is { } cover && cover.Type.HitBy(cause)) // protects what is under it until it is gone
            return cover.State == PieceState.Dying || (cause == Cause.Match && cover.State == PieceState.Cracked) ? null : (at, cover);
        foreach (var from in Board.Cells)
        {
            if (Math.Abs(from.Col - at.Col) > 1 || Board[from] is not { State: not PieceState.Dying } p || DrawnAt(from) != at) continue;
            if (p.Type.HitBy(cause)) return (from, p);
            break;
        }
        return Board[at, Layer.Bottom] is { State: not PieceState.Dying } bottom && bottom.Type.HitBy(cause) ? (at, bottom) : null;
    }

    // The one way to damage: takes 1 hp. once = the pieces this match, blast or flight has already hit.
    internal void Hit(Cell at, Cause cause, HashSet<Piece> once, Blow by)
    {
        if (Target(at, cause) is var (from, p) && once.Add(p)) Damage(from, p, cause, by);
    }

    // A bonus hits this very piece, wherever it is now; a cover over all of it takes the hit.
    internal void Strike(Piece p, Blow by)
    {
        if (CellOf(p) is not { } at) return;
        if (p.Type.Layer != Layer.Main || p.Type.CellsFrom(at).All(c => Board[c, Layer.Cover] is { Type.HitByBonus: true })) Hit(at, Cause.Bonus, [], by);
        else if (p.State != PieceState.Dying && p.Type.HitByBonus) Damage(at, p, Cause.Bonus, by);
    }

    // This very bonus goes off by itself, wherever it is now.
    internal void Fire(Piece p, FiredBy why)
    {
        if (CellOf(p) is { } at) Kill(at, Layer.Main, new(Source.Fired, p.Type.Middle(at) + p.Offset), why);
    }

    // An ordinary candy that nothing holds becomes a bonus on the spot, also in the air. Returns the cell it is drawn in.
    internal (Cell At, Piece Bonus)? Turn(Piece p, Func<PieceType> into)
    {
        if (!p.Type.IsPlain || p.State == PieceState.Dying || CellOf(p) is not { } at || Board.IsHeld(at)) return null;
        var bonus = Board[at] = new Piece(into()) { State = p.State, Offset = p.Offset, Progress = p.Progress, Velocity = p.Velocity };
        return (DrawnAt(at), bonus!);
    }

    void Damage(Cell from, Piece p, Cause cause, Blow by)
    {
        from = Board.Origin(from, p.Type.Layer);
        if (--p.Hp <= 0)
        {
            Kill(from, p.Type.Layer, by, cause == Cause.Match ? FiredBy.Match : FiredBy.Hit);
            return;
        }
        if (cause == Cause.Match) p.State = PieceState.Cracked;
        Events.Add(new Damaged(p.Type.Layer == Layer.Main ? DrawnAt(from) : from, p.Type, p.Hp));
    }

    // The one way a piece is destroyed: it dies, scores and fires where it is drawn (spec 19, 22, 27, 28). at = any of its cells; with = the colour of its swap partner, if that fires it; wait = seconds it keeps its cell before it dies, so that nothing falls into a bonus at work.
    void Kill(Cell at, Layer layer, Blow by, FiredBy why = FiredBy.Hit, PieceColor? with = null, bool fires = true, float wait = 0)
    {
        if (Board[at, layer] is not { } p || p.State == PieceState.Dying) return;
        var drawn = at = Board.Origin(at, layer);
        if (layer == Layer.Main)
        {
            drawn = DrawnAt(at);
            _swaps.Cancel(at);
            if (p.State == PieceState.Swapping) p.Offset = Vector2.Zero;
        }
        var pos = p.Type.Middle(at) + p.Offset;
        p.State = PieceState.Dying;
        p.Velocity = 0;
        if (fires) wait = _bonuses.WaitOf(p.Type.Effect);
        if (by.Source == Source.Blast && wait == 0) wait = _cfg.Movement.BlastDeathTime - _cfg.Movement.DeathTime;
        p.Progress = -wait / _cfg.Movement.DeathTime;
        int chain = Math.Max(1, Chain); // only matches make it longer; a piece collected by a swap dies before the first one
        Events.Add(by.Source == Source.Collect ? new Collected(drawn, p.Type, p.Color, chain, by) : new Killed(drawn, p.Type, p.Color, chain, by));
        if (fires && p.Type.Effect != Effect.None)
            _bonuses.Fire(new(drawn.Row + (p.Type.Height - 1) / 2, drawn.Col + (p.Type.Width - 1) / 2), pos, p.Type.Effect, p.Color, why, with);
        if (layer != Layer.Main) return;
        var once = new HashSet<Piece>();
        foreach (var cell in p.Type.CellsFrom(drawn)) Hit(cell, Cause.Above, once, new(Source.Above, pos));
    }

    public bool AllIdle()
    {
        if (_bonuses.Active) return false;
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
            {
                if (Board[r, c] == null) return false;
                foreach (var layer in Layers)
                    if (Board[r, c, layer] is { State: not PieceState.Idle }) return false;
            }
        return true;
    }
}
