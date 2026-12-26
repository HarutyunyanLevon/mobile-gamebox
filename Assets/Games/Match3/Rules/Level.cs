namespace Gamebox.Match3.Rules;

// A piece and how many of it: a goal's count, or a weight for what falls in.
[Serializable]
public record Amount
{
    public string Piece = "";
    public int Count = 1;
}

// A level as it is edited. Grids have one line per row and one symbol per cell; an empty grid holds nothing.
[Serializable]
public record LevelData
{
    public string Name = "";
    public bool Squares = true; // 2x2 squares match, and new bonuses drop
    public string[] Shows = []; // pieces the menu shows
    public Amount[] Goals = []; // none = best score; count 0 = all on the board
    public Amount[] Spawn = []; // none = only candies
    public string Bottom = "", Main = "", Cover = "";
}

// A checked level. Main cells the layout leaves free get random candies.
public record Level(string Name, IReadOnlyList<(PieceType Type, int Weight)> Spawn)
{
    public IReadOnlyList<PieceType> Shows { get; init; } = [];
    public IReadOnlyList<(PieceType Type, int Wanted)> Goals { get; init; } = [];
    public IReadOnlyList<(Cell Cell, PieceType Type)> Layout { get; init; } = [];
    public bool Squares { get; init; } = true;

    public const int All = 0; // as Wanted: the goal is reached once none is on the board

    const string Candy = "gem"; // the default spawn, and what a free main cell gets

    public static Level Create(LevelData data, GameConfig cfg, IReadOnlyDictionary<string, PieceType> types)
    {
        if (data.Name == "") throw Bad("Name", "is missing");
        var layout = new List<(Cell Cell, PieceType Type)>();
        foreach (var (layer, grid) in new[] { (Layer.Bottom, data.Bottom), (Layer.Main, data.Main), (Layer.Cover, data.Cover) }) ReadGrid(layer, grid);

        var spawn = data.Spawn.Length > 0 ? Amounts("Spawn", data.Spawn, 1) : [(types[Candy], 1)];
        foreach (var type in spawn.Select(s => s.Type).Append(types[Candy])) // the free cells start with candies
            if (type is not { Layer: Layer.Main, IsLarge: false, CanFall: true }) throw Bad("Spawn", $"{type.Id} cannot fall in");

        var goals = Amounts("Goals", data.Goals, All);
        foreach (var (type, wanted) in goals)
        {
            int there = layout.Count(p => p.Type == type);
            if (type.Id == Candy) there += cfg.BoardSize * cfg.BoardSize - layout.Where(p => p.Type.Layer == Layer.Main).Sum(p => p.Type.Width * p.Type.Height);
            bool fallsIn = spawn.Any(s => s.Type == type);
            if (wanted == All && (there == 0 || fallsIn)) throw Bad("Goals", $"all needs {type.Id} in the level and none falling in");
            // More can come: it falls in, matches and drops make it, or it spreads.
            if (fallsIn || type.Effect is Effect.LineH or Effect.LineV or Effect.Bomb || (data.Squares && type.Effect != Effect.None) || (type.Act == Act.Spread && there > 0)) continue;
            if (wanted > there) throw Bad("Goals", $"{wanted} {type.Id} wanted, but the level has {there}");
        }
        return new(data.Name, spawn)
        {
            Shows = [.. data.Shows.Select(id => Piece("Shows", id))],
            Goals = goals,
            Layout = layout,
            Squares = data.Squares,
        };

        InvalidDataException Bad(string field, string problem) => new($"Level '{data.Name}', {field}: {problem}");

        void ReadGrid(Layer layer, string grid)
        {
            var rows = grid.Split('\n').Select(row => row.Trim()).Where(row => row != "").ToArray();
            if (rows.Length == 0) return;
            if (rows.Length != cfg.BoardSize) throw Bad($"{layer}", $"needs {cfg.BoardSize} rows, not {rows.Length}");
            for (int r = 0; r < rows.Length; r++)
                if (rows[r].Length != cfg.BoardSize) throw Bad($"{layer} row {r + 1}", $"needs {cfg.BoardSize} cells, not {rows[r].Length}");
            var board = new Board(cfg.BoardSize); // the cells covered so far
            foreach (var cell in board.Cells) // the first cell of a large piece is its top-left one
            {
                char symbol = rows[cell.Row][cell.Col];
                if (symbol == PieceTypes.NoPiece) continue;
                string row = $"{layer} row {cell.Row + 1}";
                var type = types.Values.FirstOrDefault(t => t.Symbol == symbol) ?? throw Bad(row, $"unknown symbol '{symbol}'");
                if (type.Layer != layer) throw Bad(row, $"{type.Id} belongs to {type.Layer}");
                if (board[cell, layer] != null) continue;
                if (!board.Fits(cell, type) || !type.CellsFrom(cell).All(o => rows[o.Row][o.Col] == symbol && board[o, layer] == null))
                    throw Bad(row, $"{type.Id} at column {cell.Col + 1} needs '{symbol}' in {type.Width}x{type.Height} cells");
                board[cell, layer] = new Piece(type);
                layout.Add((cell, type));
            }
        }

        PieceType Piece(string field, string id) => types.TryGetValue(id, out var type) ? type : throw Bad(field, $"unknown piece '{id}'");

        List<(PieceType Type, int)> Amounts(string field, Amount[] from, int min)
        {
            var amounts = new List<(PieceType Type, int)>();
            foreach (var amount in from)
            {
                var type = Piece(field, amount.Piece);
                if (amount.Count < min) throw Bad(field, $"{amount.Count} {type.Id} is too few");
                if (amounts.Any(a => a.Type == type)) throw Bad(field, $"{type.Id} is there twice");
                amounts.Add((type, amount.Count));
            }
            return amounts;
        }
    }
}
