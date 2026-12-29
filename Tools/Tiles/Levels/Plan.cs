using Gamebox.Tiles.Rules;

// One level as the design wants it (docs/gamedev/games/tiles.md, section 5). Target = how often the average robot wins, in percent. Strings = pairs.
record Plan(string Name, string Mask, string Layers, int Target, bool Gold, int Seals, int Strings, int Envelopes, int Ink)
{
    public static readonly Plan[] Route =
    [
        new("Two stamps", "XXX.XXX/XXX.XXX", "FCCR", 99, false, 0, 0, 0, 0),
        new("Postcard", "XXXXX/XXXXX/XXXXX", "FRDRD", 98, false, 0, 0, 0, 0),
        new("Letter", "XXXXXX/XXXXXX/XXXXXX", "FDRD", 97, false, 0, 0, 0, 0),
        new("Stairs", "XX...../XXXX.../XXXXXX./XXXXXXX", "FLLKQQ", 96, false, 0, 0, 0, 0),
        new("Parcel", "XXXXX/XXXXX/XXXXX/XXXXX/XXXXX", "FRCRD", 90, false, 0, 0, 0, 0),
        new("Post box", ".XXX./XXXXX/XXXXX/XXXXX/.XXX.", "FQCLQS", 96, false, 2, 0, 0, 0),
        new("Bridge", "XXXXXXX/XXXXXXX/XX...XX/XX...XX", "FSDSDR", 95, false, 2, 0, 0, 0),
        new("Ring", ".XXXXX./XXXXXXX/XX...XX/XX...XX/XXXXXXX/.XXXXX.", "FSDRDR", 93, false, 4, 0, 0, 0),
        new("Cross", "..XXX../..XXX../XXXXXXX/XXXXXXX/XXXXXXX/..XXX../..XXX..", "FRD", 92, true, 0, 0, 0, 0),
        new("House", "...X.../..XXX../.XXXXX./XXXXXXX/.XXXXX./.XXXXX./.XXXXX.", "FRDRC", 80, true, 3, 0, 0, 0),
        new("Twin towers", "XXX.XXX/XXX.XXX/XXX.XXX/XXX.XXX/XXX.XXX", "FRD", 95, false, 0, 2, 0, 0),
        new("Diamond", "...X.../..XXX../.XXXXX./XXXXXXX/.XXXXX./..XXX../...X...", "FDQRCQ", 93, true, 0, 0, 0, 0),
        new("Heart", ".XX.XX./XXXXXXX/XXXXXXX/.XXXXX./..XXX../...X...", "FSCKQ", 91, true, 0, 3, 0, 0),
        new("Boat", "...X.../...XX../...XXX./...X.../XXXXXXX/.XXXXX./.XXXXX.", "FFKSCL", 88, false, 3, 2, 0, 0),
        new("Clock", "..XXX../.XXXXX./XXXXXXX/XXXXXXX/XXXXXXX/.XXXXX./..XXX..", "FKQKQ", 74, true, 3, 3, 0, 0),
        new("Tree", "..XXX../.XXXXX./XXXXXXX/.XXXXX./...X.../...X.../..XXX..", "FFDRD", 94, false, 0, 0, 4, 0),
        new("Butterfly", "XX...XX/XXX.XXX/XXXXXXX/..XXX../XXXXXXX/XXX.XXX/XX...XX", "FRDRD", 92, true, 0, 0, 4, 0),
        new("Cup", "XXXXX../XXXXXXX/XXXXX.X/XXXXXXX/XXXXX../.XXX...", "FQCQDL", 90, false, 4, 0, 4, 0),
        new("Flower", "..XXX../XXXXXXX/XXX.XXX/XXXXXXX/..XXX../...X.../..XXX..", "FFKRD", 87, true, 0, 3, 0, 0),
        new("Mail van", "XXXXX../XXXXXX./XXXXXXX/XXXXXXX/XXXXXXX/.XX.XX.", "FRCLQ", 68, true, 4, 2, 5, 0),
        new("Four parcels", "XXX.XXX/XXX.XXX/XXX.XXX/......./XXX.XXX/XXX.XXX/XXX.XXX", "FRDRD", 93, false, 0, 0, 0, 3),
        new("Umbrella", "...X.../.XXXXX./XXXXXXX/XXXXXXX/...X.../...X.../.XXX...", "FFCLQQ", 90, true, 0, 0, 0, 4),
        new("Fish", "..XXX.X/.XXXXXX/XXXXXXX/XXXXXXX/.XXXXXX/..XXX.X", "FKQKQ", 87, false, 0, 3, 4, 0),
        new("Crown", "X..X..X/XX.X.XX/XXXXXXX/XXXXXXX/XXXXXXX", "FFLS", 85, true, 4, 0, 0, 4),
        new("Post horn", ".XXXX.X/XXXXXXX/XX..XXX/XX..XXX/XXXXXXX/.XXXX.X", "FFKKQ", 62, true, 4, 3, 0, 4),
        new("Key", ".XXX.../XXXXX../XX.XX../XXXXX../.XXXXXX/...XXXX/....X.X", "FFKK", 92, true, 0, 0, 0, 0),
        new("Star", "...X.../..XXX../XXXXXXX/.XXXXX./.XXXXX./XXX.XXX/XX...XX", "FSDRDR", 88, false, 5, 0, 6, 0),
        new("Windmill", "XX..XXX/XXX.XXX/.XXXXX./..XXX../.XXXXX./XXX.XXX/XXX..XX", "FKDSDL", 85, true, 0, 3, 0, 5),
        new("Town gate", "XX.X.XX/XXXXXXX/XXXXXXX/XXX.XXX/XX...XX/XX...XX/XX...XX", "FFLR", 82, false, 4, 3, 4, 0),
        new("Main post office", "...X.../..XXX../XXXXXXX/XXXXXXX/XXXXXXX/XXX.XXX/XXX.XXX", "FFDSDQ", 55, true, 4, 3, 5, 4),
    ];

    // By weekday of the letter, from day 0 on: the clock counts from a Thursday.
    public static readonly int[] LetterTargets = [85, 80, 70, 90, 95, 92, 88];
    public const int Letters = 56;

    public int Blockers => Seals + Strings + Envelopes + Ink;

    // Half tiles to the right and down, by layer.
    static readonly (int X, int Y)[] Shift = [(0, 0), (1, 1), (0, 1), (1, 0), (0, 0), (1, 1)];

    // Which places of the mask a layer uses.
    static bool Uses(char letter, int c, int r) => letter switch
    {
        'F' => true, 'C' => c % 2 == 0, 'D' => c % 2 == 1, 'R' => r % 2 == 0, 'S' => r % 2 == 1,
        'K' => (c + r) % 2 == 0, 'L' => (c + r) % 2 == 1, 'Q' => c % 2 == 0 && r % 2 == 0, _ => throw new ArgumentException($"Layer {letter}"),
    };

    public TileSpot[] Spots()
    {
        var rows = Mask.Split('/');
        bool Has(int c, int r) => r < rows.Length && c < rows[r].Length && rows[r][c] == 'X';
        var spots = new List<TileSpot>();
        for (int layer = 0; layer < Layers.Length; layer++)
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    var (sx, sy) = Shift[layer];
                    int x = 2 * c + sx, y = 2 * r + sy;
                    bool fits = Has(c, r) && Has(c + sx, r) && Has(c, r + sy) && Has(c + sx, r + sy);
                    bool lies = layer == 0 || spots.Any(s => s.Layer == layer - 1 && Math.Abs(s.X - x) < 2 && Math.Abs(s.Y - y) < 2);
                    if (fits && lies && Uses(Layers[layer], c, r)) spots.Add(new(x, y, layer));
                }
        return [.. spots];
    }
}
