using UnityEditor;

namespace Gamebox.Tiles.Rules.Tests;

// The shipped levels: every seed of the route and of the letters can be won in its own order. How hard they are says Tools/Tiles/Levels.
public class ContentTests
{
    static readonly TilesAsset Asset = AssetDatabase.LoadAssetAtPath<TilesAsset>("Assets/Games/Tiles/Content/Tiles.asset");
    static TilesConfig Cfg => Asset.Config.Config;

    static void Check(string name, TileLevel level, int number)
    {
        level.Validate();
        foreach (uint seed in level.Seeds)
        {
            Assert.That(Cfg.ChoosePictures(number, level.Kinds, seed).Length, Is.EqualTo(level.Kinds));
            var table = new Table(level, seed) { Cfg = Cfg };
            var all = Enumerable.Range(0, table.Game.Pile.Count).ToArray();
            Assert.That(all.Count(table.Game.IsFree), Is.GreaterThanOrEqualTo(6), $"{name}: free at the start");
            Assert.That(all.Count(i => table.Game.IsFree(i) && table.Game.BlockerOn(i) == Blocker.None), Is.GreaterThanOrEqualTo(4), $"{name}: without a blocker");
            Assert.That(all.Count(i => !table.Game.Pile.IsSeen(i, default)), Is.LessThanOrEqualTo(all.Length * 0.18), $"{name}: hidden");
            table.Tap(table.State.Order);
            Assert.That(table.Game.Result, Is.EqualTo(Result.Won), $"{name}, seed {seed}");
        }
    }

    [Test]
    public void EveryLevelCanBeWon()
    {
        Cfg.Validate();
        Assert.That(Asset.Levels.Length, Is.EqualTo(30));
        for (int i = 0; i < Asset.Levels.Length; i++) Check(Asset.Levels[i].name, Asset.Levels[i].Level, i + 1);
    }

    [Test]
    public void EveryLetterCanBeWon()
    {
        var route = Array.ConvertAll(Asset.Levels, l => l.Level);
        Assert.That(Asset.Letters.Letters.Length % 7, Is.Zero, "whole weeks");
        for (int day = 0; day < Asset.Letters.Letters.Length; day++) Check($"Letter {day}", Asset.Letters.Letters[day].On(route), route.Length);
    }

    [Test]
    public void TheFirstLevelBeginsWithThreeTulips()
    {
        var level = Asset.Levels[0].Level;
        var state = new TilesState { Pictures = Cfg.ChoosePictures(1, level.Kinds, level.Seeds[0]) };
        var game = new TilesGame(Cfg, level, state, level.Seeds[0]);
        Assert.That(Enumerable.Range(0, game.Pile.Count).Count(i => game.IsFree(i) && Cfg.Pictures[game.PictureOf(i)] == "tulip"), Is.GreaterThanOrEqualTo(3));
    }

    [Test]
    public void PicturesAndSlotsFitTheLook()
    {
        Assert.That(Asset.Look.Faces, Has.All.Not.Null);
        Assert.That(Asset.Look.Tray.Slots, Is.EqualTo(Cfg.Slots));
    }
}
