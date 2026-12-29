using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Gamebox.Tiles.Rules;

// Reads and writes the game's assets as text, without Unity. An asset keeps its guid; a new one gets the md5 of its path.
static class Assets
{
    const string Content = "Assets/Games/Tiles/Content/", Data = "Assets/Games/Tiles/Data/";
    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        var folder = new DirectoryInfo(Environment.CurrentDirectory);
        while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, Content))) folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("Start it inside the project");
    }

    static string Read(string path) => File.ReadAllText(Path.Combine(Root, path)).Replace("\r", "");
    static void Write(string path, string text) => File.WriteAllText(Path.Combine(Root, path), text);
    static string LevelPath(int level) => $"{Content}Level {level}.asset";
    const string LettersPath = Content + "Letters.asset";

    static string Guid(string path)
    {
        if (File.Exists(Path.Combine(Root, path + ".meta"))) return Regex.Match(Read(path + ".meta"), @"guid: (\w+)").Groups[1].Value;
        string guid = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("gamebox:" + path))).ToLowerInvariant();
        string like = path.EndsWith(".cs") ? Data + "TileLevelAsset.cs.meta" : Content + "Config.asset.meta";
        Write(path + ".meta", Regex.Replace(Read(like), @"guid: \w+", "guid: " + guid));
        return guid;
    }

    static void WriteAsset(string path, string script, string body)
    {
        Write(path, $$"""
            %YAML 1.1
            %TAG !u! tag:unity3d.com,2011:
            --- !u!114 &11400000
            MonoBehaviour:
              m_ObjectHideFlags: 0
              m_CorrespondingSourceObject: {fileID: 0}
              m_PrefabInstance: {fileID: 0}
              m_PrefabAsset: {fileID: 0}
              m_GameObject: {fileID: 0}
              m_Enabled: 1
              m_EditorHideFlags: 0
              m_Script: {fileID: 11500000, guid: {{Guid(Data + script + ".cs")}}, type: 3}
              m_Name: {{Path.GetFileNameWithoutExtension(path)}}
              m_EditorClassIdentifier: Gamebox.Tiles.Data::Gamebox.Tiles.{{script}}

            """.Replace("\r", "") + body);
        Guid(path);
    }

    // Unity writes arrays of numbers as their bytes, with a letter for the type.
    static string Hex(IEnumerable<int> values) => string.Concat(values.Select(v => Convert.ToHexString(BitConverter.GetBytes(v)).ToLowerInvariant())) is var hex && hex != "" ? hex + "i" : "";
    static int[] FromHex(string hex) => [.. Convert.FromHexString(hex.TrimEnd('i', 'u')).Chunk(4).Select(b => BitConverter.ToInt32(b))];
    static int Bit(bool on) => on ? 1 : 0;

    public static void Save(int level, TileLevel l) => WriteAsset(LevelPath(level), "TileLevelAsset", "  Level:\n    Spots:\n"
        + string.Concat(l.Spots.Select(s => $"    - X: {s.X}\n      Y: {s.Y}\n      Layer: {s.Layer}\n      Blocker: {(int)s.Blocker}\n      Pair: {s.Pair}\n      Wet: {Bit(s.Wet)}\n"))
        + $"    Kinds: {l.Kinds}\n    Gold: {Bit(l.Gold)}\n    Tangle: {l.Tangle}\n    Seeds: {Hex(l.Seeds.Select(s => (int)s)).Replace('i', 'u')}\n    TwoStars: {l.TwoStars}\n    ThreeStars: {l.ThreeStars}\n");

    public static void Save(TileLetter[] letters) => WriteAsset(LettersPath, "TileLettersAsset", "  Letters:\n"
        + string.Concat(letters.Select(l => $"  - Pile: {l.Pile}\n    Seals: {Hex(l.Seals)}\n    Kinds: {l.Kinds}\n    Tangle: {l.Tangle}\n    Seed: {l.Seed}\n    TwoStars: {l.TwoStars}\n    ThreeStars: {l.ThreeStars}\n")));

    // All that exist, in the game's list.
    public static void Link()
    {
        static string Ref(string path) => $"{{fileID: 11400000, guid: {Guid(path)}, type: 2}}";
        string game = Content + "Tiles.asset", text = Regex.Replace(Read(game), @"  Levels:\n(  - .*\n)*(  Letters: .*\n)?", "");
        text += "  Levels:\n" + string.Concat(Enumerable.Range(1, Plan.Route.Length).Where(n => File.Exists(Path.Combine(Root, LevelPath(n)))).Select(n => $"  - {Ref(LevelPath(n))}\n"));
        if (File.Exists(Path.Combine(Root, LettersPath))) text += $"  Letters: {Ref(LettersPath)}\n";
        Write(game, text);
    }

    // The fields of one thing by name, for text without nesting.
    static Dictionary<string, string> Fields(string text) => Regex.Matches(text, @"(\w+): ?(.*)").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim());

    static IEnumerable<Dictionary<string, string>> List(string text) => Regex.Split(text, @"^ *- ", RegexOptions.Multiline).Skip(1).Select(Fields);

    public static TileLevel Level(int level)
    {
        string text = Read(LevelPath(level));
        int spots = text.IndexOf("    Spots:\n"), rest = text.IndexOf("    Kinds:");
        var f = Fields(text[rest..]);
        return new()
        {
            Spots = [.. List(text[spots..rest]).Select(s => new TileSpot(int.Parse(s["X"]), int.Parse(s["Y"]), int.Parse(s["Layer"]), (Blocker)int.Parse(s["Blocker"]), int.Parse(s["Pair"]), s["Wet"] == "1"))],
            Kinds = int.Parse(f["Kinds"]), Gold = f["Gold"] == "1", Tangle = float.Parse(f["Tangle"]), Seeds = [.. FromHex(f["Seeds"]).Select(s => (uint)s)],
            TwoStars = int.Parse(f["TwoStars"]), ThreeStars = int.Parse(f["ThreeStars"]),
        };
    }

    public static TileLevel[] Route() => [.. Enumerable.Range(1, Plan.Route.Length).Select(Level)];

    public static TileLetter[] Letters() => [.. List(Read(LettersPath).Split("  Letters:\n")[1]).Select(f => new TileLetter
    {
        Pile = int.Parse(f["Pile"]), Seals = FromHex(f["Seals"]), Kinds = int.Parse(f["Kinds"]), Tangle = float.Parse(f["Tangle"]), Seed = uint.Parse(f["Seed"]),
        TwoStars = int.Parse(f["TwoStars"]), ThreeStars = int.Parse(f["ThreeStars"]),
    })];
}
