using Gamebox.Match3;
using UnityEditor;

namespace Gamebox.Match3.Rules.Tests;

// The assets in Content, as Unity loads them.
public class ContentTests
{
    const string Folder = "Assets/Games/Match3/Content/";
    static readonly Match3Asset Game = AssetDatabase.LoadAssetAtPath<Match3Asset>(Folder + "Match3.asset");
    static readonly GameConfig Config = Game.CreateConfig();
    static readonly Dictionary<string, PieceType> Types = Game.CreateTypes();

    static LevelData[] Levels() =>
        [.. AssetDatabase.FindAssets($"t:{nameof(LevelAsset)}", [Folder + "Levels"]).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).Select(p => AssetDatabase.LoadAssetAtPath<LevelAsset>(p).Level)];

    // Without this the tests of the rules would try other values than the game has.
    [Test]
    public void TheConfigIsValidAndHasItsDefaults()
    {
        Config.Validate();
        var defaults = new GameConfig();
        Assert.Equal(defaults.Bonuses.Drops, Config.Bonuses.Drops);
        Assert.Equal(defaults.Finale.Gives, Config.Finale.Gives);
        Assert.Equal(defaults with
        {
            Bonuses = defaults.Bonuses with { Drops = Config.Bonuses.Drops }, // arrays are equal only if they are the same one
            Finale = defaults.Finale with { Gives = Config.Finale.Gives },
        }, Config);
    }

    [Test]
    public void EveryAssetIsSet()
    {
        foreach (var field in typeof(Match3Asset).GetFields().Where(f => typeof(UnityEngine.ScriptableObject).IsAssignableFrom(f.FieldType)))
            Assert.True((UnityEngine.Object)field.GetValue(Game) != null, field.Name);
        foreach (var type in Types.Values) Assert.True(Game.Look.SpriteOf(type, type.HasColor ? PieceColor.Red : null) != null, type.Id);
    }

    [Test]
    public void ThePiecesAreTheOnesTheTestsUse() => Assert.Equal(TestBoards.Types, Types);

    [TestCaseSource(nameof(Levels))]
    public void ALevelLoadsAndBuilds(LevelData data)
    {
        var level = Level.Create(data, Config, Types);
        for (int seed = 0; seed < 200; seed++)
        {
            var b = new GameSession(Config, new Random(seed), Types, level).Sim.Board;
            Assert.All(b.Cells, c => Assert.NotNull(b[c]));
            Assert.Empty(Matcher.FindRuns(b));
            Assert.NotNull(Matcher.FindMove(b));
        }
    }

    [Test]
    public void TheFirstLevelIsTheClassicGame()
    {
        Assert.Equal(14, Levels().Length);
        var level = Level.Create(Levels()[0], Config, Types);
        Assert.Equal("Classic", level.Name);
        Assert.Equal([(Types["gem"], 1)], level.Spawn);
        Assert.Empty(level.Goals);
        Assert.Empty(level.Layout);
    }

    [Test]
    public void PaintComesOnlyInItsOwnLevelAndInMix() => Assert.Equal(["Mix", "Paint"],
        Levels().Where(l => l.Spawn.Any(s => s.Piece == "paint") || l.Main.Contains(TestBoards.Paint.Symbol)).Select(l => l.Name).OrderBy(n => n, StringComparer.Ordinal));
}
