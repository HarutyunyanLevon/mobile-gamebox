namespace Gamebox.Match3.Rules;

public enum Limit { Time, Moves }

// Finished: a level without goals ended.
public enum Result { None, Finished, Won, Lost }

public class GameSession
{
    public Simulation Sim { get; }
    public Level Level { get; }
    // Can change mid-game: moves are always counted, the clock runs only while time is the limit.
    public Limit Limit { get; set; }
    public float Time { get; } // the limits it started with, chosen in the menu
    public int Moves { get; }
    public float TimeLeft { get; private set; }
    public int MovesLeft { get; private set; }
    public float Elapsed { get; private set; }
    public Result Result { get; private set; }
    public bool IsOver => Result != Result.None;
    public bool TakesInput => !IsOver && !Ending;
    public int Score { get; private set; }
    // The goals are reached, so nothing can take the win away: save it at once. Result.Won comes after the finale.
    public bool IsWon => Result == Result.None ? InFinale || GoalsReached : Result == Result.Won;
    public bool InFinale { get; private set; } // from FinaleStarted on

    // How many of each goal are still needed. All = until none is on the board, so this can grow too.
    public IEnumerable<(PieceType Type, int Left)> GoalsLeft => Level.Goals.Select((g, i) => (g.Type, LeftOf(i)));

    // The same for one of Level.Goals, without garbage.
    public int LeftOf(int goal)
    {
        var (type, wanted) = Level.Goals[goal];
        return Math.Max(0, Needed(type, wanted) + _shift.GetValueOrDefault(type.Id));
    }

    readonly GameConfig _cfg;
    readonly Dictionary<string, int> _killed = [];
    readonly HashSet<string> _reached = [];
    readonly Dictionary<string, int> _shift = []; // what cheats added to a goal
    float _skipped; // seconds of the finale
    double _due; // steps not run yet, less than one between frames

    public GameSession(GameConfig cfg, Random rng, Dictionary<string, PieceType> types, Level level, float? time = null, int? moves = null)
        : this(cfg, NewSim(cfg, rng, types, level), level, time, moves) { }

    public GameSession(GameConfig cfg, Simulation sim, Level level, float? time = null, int? moves = null)
    {
        (_cfg, Sim, Level) = (cfg, sim, level);
        (TimeLeft, MovesLeft) = (Time, Moves) = (time ?? cfg.Game.Duration, moves ?? cfg.Game.Moves);
        sim.Wanted = type => GoalsLeft.Any(g => g.Type.Id == type.Id && g.Left > 0);
    }

    static Simulation NewSim(GameConfig cfg, Random rng, Dictionary<string, PieceType> types, Level level)
    {
        var board = new Board(cfg.Game.BoardSize);
        foreach (var (cell, type) in level.Layout) board[cell, type.Layer] = new Piece(type);
        Generator.Fill(board, rng, cfg, types["gem"]);
        return new Simulation(board, rng, cfg, types, level.Spawn);
    }

    int Needed(PieceType type, int wanted) => wanted == Level.All ? OnBoard(type) : wanted - _killed.GetValueOrDefault(type.Id);
    int OnBoard(PieceType type)
    {
        int count = 0;
        foreach (var (_, p) in Sim.Board.Pieces(type.Layer))
            if (p.State != PieceState.Dying && p.Type.Id == type.Id) count++;
        return count;
    }

    bool GoalsReached
    {
        get
        {
            for (int i = 0; i < Level.Goals.Count; i++)
                if (LeftOf(i) > 0) return false;
            return Level.Goals.Count > 0;
        }
    }

    // Nothing new begins, but what the player set off still counts: the game is judged once the board is at rest.
    bool Ending => InFinale || GoalsReached || (Limit == Limit.Moves ? MovesLeft == 0 : TimeLeft <= 0);

    // With moves as the limit, every swap in flight may still cost one.
    bool HasMove => TakesInput && (Limit == Limit.Time || MovesLeft > Sim.MovesInFlight);
    public bool TrySwap(Cell a, Cell b) => HasMove && Sim.TrySwap(a, b);
    public bool TryFire(Cell at) => HasMove && Sim.TryFire(at); // a tap on a bonus costs a move, as a swap does
    public bool TryMove(Cell a, Cell b) => a == b ? TryFire(a) : TrySwap(a, b); // as Matcher.FindMove gives it
    public void DestroyAll() { if (TakesInput) Sim.DestroyAll(); }
    // It starts once the board is at rest, and never if the game ends before: charge for it at ReshuffleStarted.
    public bool TryReshuffle() => TakesInput && Sim.TryReshuffle();

    public bool TrySmash(Cell at) => TakesInput && Sim.TrySmash(at);

    // More time and moves, also after they ran out: a lost game goes on. Nothing can save a stuck board.
    public bool CanExtend => !IsWon && Result is Result.None or Result.Lost && !Sim.IsStuck;
    public void Extend(float time, int moves)
    {
        if (!CanExtend) return;
        (TimeLeft, MovesLeft, Result) = (TimeLeft + time, MovesLeft + moves, Result.None);
    }

    public void End()
    {
        if (!IsOver) Result = IsWon ? Result.Won : Level.Goals.Count > 0 ? Result.Lost : Result.Finished;
    }

    public bool ClockStopped { get; set; } // for a tutorial: moves still count

    // For cheats.
    public void ForceEnd(Result result) => Result = result;
    public bool LimitStopped { get; set; } // neither time nor moves run out

    // A goal that wants all on the board cannot want more than are there.
    public void SetGoal(PieceType type, int left)
    {
        foreach (var (goal, wanted) in Level.Goals)
            if (goal.Id == type.Id) _shift[type.Id] = Math.Clamp(left, 0, wanted == Level.All ? OnBoard(type) : int.MaxValue) - Needed(type, wanted);
    }

    // A piece that moves or dies is saved as if it rested in its cell.
    public BoardSave Save(int seed) => new()
    {
        Level = Level.Name, Seed = seed, ByMoves = Limit == Limit.Moves, Time = Time, TimeLeft = TimeLeft, Moves = Moves, MovesLeft = MovesLeft, Score = Score,
        Goals = [.. GoalsLeft.Select(g => new Amount { Piece = g.Type.Id, Count = g.Left })],
        Pieces = [.. from layer in Missing.Values<Layer>() from p in Sim.Board.Pieces(layer) where p.Piece.State != PieceState.Dying
            select new BoardSave.Entry { Row = p.At.Row, Col = p.At.Col, Piece = p.Piece.Type.Id, Color = (int?)p.Piece.Color ?? -1, Hp = p.Piece.Hp }],
    };

    // The seed starts anew, so the same swaps give the same game each time it is loaded.
    public static GameSession Load(BoardSave save, GameConfig cfg, Dictionary<string, PieceType> types, Level level)
    {
        var board = new Board(cfg.Game.BoardSize);
        foreach (var e in save.Pieces)
        {
            var at = new Cell(e.Row, e.Col);
            if (!types.TryGetValue(e.Piece, out var type) || !board.Fits(at, type) || e.Color >= cfg.Game.Colors || (type.HasColor && e.Color < 0)) throw new InvalidDataException($"Saved board: '{e.Piece}' cannot be at row {e.Row + 1}, column {e.Col + 1}");
            board[at, type.Layer] = new Piece(type, type.HasColor ? (PieceColor)e.Color : null) { Hp = Math.Clamp(e.Hp, 1, type.Hp) };
        }
        var session = new GameSession(cfg, new Simulation(board, new Random(save.Seed), cfg, types, level.Spawn), level, save.Time, save.Moves)
        {
            Limit = save.ByMoves ? Limit.Moves : Limit.Time, TimeLeft = save.TimeLeft, MovesLeft = save.MovesLeft, Score = save.Score,
        };
        foreach (var goal in save.Goals)
            if (types.TryGetValue(goal.Piece, out var type)) session.SetGoal(type, goal.Count);
        return session;
    }

    // How many fixed steps of 1 / StepsPerSecond are due after `time` more seconds; the rest carries over.
    public int Steps(float time)
    {
        _due += (double)time * _cfg.Game.StepsPerSecond;
        int steps = (int)_due;
        _due -= steps;
        return steps;
    }

    // Once over, the simulation stands still: at rest, unless End stopped it.
    public void Tick(float dt)
    {
        if (IsOver) { Sim.Events.Clear(); return; } // the last tick's events must not be read again
        if (!Sim.Reshuffling)
        {
            Elapsed += dt;
            if (Limit == Limit.Time && !Ending && !LimitStopped && !ClockStopped) TimeLeft = Math.Max(0, TimeLeft - dt);
        }
        (Sim.Ending, Sim.Limit) = (Ending, Limit);
        Sim.Tick(dt);
        for (int i = 0, count = Sim.Events.Count; i < count; i++) // Count adds more
            if (Sim.Events[i] is Killed k) Count(k);
            else if (Sim.Events[i].IsMove && !LimitStopped) MovesLeft = Math.Max(0, MovesLeft - 1);
            else if (Sim.Events[i] is FinaleBonus) PayForBonus();
        if (!Ending)
        {
            if (Sim.IsStuck) End();
            return;
        }
        if (!Sim.AllIdle() || (IsWon && !InFinale && StartFinale())) return;
        if (InFinale) Sim.Events.Add(new FinaleEnded());
        End();
    }

    bool StartFinale()
    {
        float left = Limit == Limit.Moves ? MovesLeft : TimeLeft / _cfg.Finale.SecondsPerBonus;
        return InFinale = Sim.StartFinale((int)Math.Min(left, _cfg.Finale.MaxBonuses));
    }

    void PayForBonus()
    {
        if (Limit == Limit.Moves) MovesLeft = Math.Max(0, MovesLeft - 1);
        else TimeLeft = Math.Max(0, TimeLeft - _cfg.Finale.SecondsPerBonus);
    }

    // Plays the rest of a won game fast, so the score is the same as for one who watches. Does nothing while the goals are open.
    // read = gets each event; enough = stop for now, call again to go on.
    public void SkipFinale(Action<SimEvent>? read = null, Func<bool>? enough = null)
    {
        if (!IsWon) return;
        float dt = 1f / _cfg.Game.StepsPerSecond;
        while (!IsOver && enough?.Invoke() != true)
        {
            Tick(dt);
            for (int i = 0; i < Sim.Events.Count; i++) read?.Invoke(Sim.Events[i]);
            if ((_skipped += dt) >= _cfg.Game.Duration) End(); // a limit, because the player waits
        }
    }

    void Count(Killed k)
    {
        Score += _cfg.Score.PointsOf(k);
        _killed[k.Type.Id] = _killed.GetValueOrDefault(k.Type.Id) + 1;
        if (GoalsLeft.Any(g => g.Type.Id == k.Type.Id && g.Left == 0) && _reached.Add(k.Type.Id)) Sim.Events.Add(new GoalReached(k.Type));
    }
}
