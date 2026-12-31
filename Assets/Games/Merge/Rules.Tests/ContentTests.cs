using System.Linq;
using Gamebox.UI;
using NUnit.Framework;
using UnityEditor;

namespace Gamebox.Merge.Rules.Tests;

// The shipped settings: they fit together, and the shop is repaired in about the planned time.
public class ContentTests
{
    static readonly MergeAsset Asset = AssetDatabase.LoadAssetAtPath<MergeAsset>("Assets/Games/Merge/Content/Merge.asset");
    static MergeConfig Cfg => Asset.Config.Config;

    // Not read from the asset in the parallel runs below.
    static Func<Func<DateTime>, IRefill> Energy()
    {
        var (most, start, each) = (Asset.Energy.Most, Asset.Energy.Start, TimeSpan.FromSeconds(Asset.Energy.Seconds));
        return utcNow => new Refill(new RefillData(), most, each, utcNow, () => { }, start);
    }

    [Test]
    public void EveryPieceHasPicturesAndEveryCustomerAFace()
    {
        Cfg.Validate();
        foreach (var chain in Cfg.Chains) Assert.That(Asset.Look.Of(chain.Id).Sprites, Has.Length.EqualTo(chain.Items.Length).And.All.Not.Null, chain.Id);
        foreach (var generator in Cfg.Generators) Assert.That(Asset.Look.SpriteOf(generator.Id, 1), Is.Not.Null, generator.Id);
        foreach (string name in Cfg.Customers) Assert.That(Asset.CustomerOf(name).Portrait, Is.Not.Null, name);
        Assert.That(Asset.PartTalks, Has.Length.EqualTo(Cfg.Parts.Length).And.All.Not.Null);
    }

    [Test]
    public void NoTextIsMissing()
    {
        foreach (var field in typeof(MergeWordsAsset).GetFields().Where(f => f.FieldType == typeof(string))) Assert.That(field.GetValue(Asset.Words), Is.Not.Empty, field.Name);
        var ask = Asset.Words.MoreEnergy;
        Assert.That(new[] { ask.Title, ask.Text, ask.Yes, ask.No }, Has.All.Not.Empty);
    }

    // The robot visits three times a day. A person takes up to four times as long.
    [Test]
    public void TheShopIsRepairedInAFewDays()
    {
        const int days = 10, startCoins = 200;
        var energy = Energy();
        var runs = Enumerable.Range(1, 20).AsParallel().Select(seed =>
        {
            var run = new Balance(Cfg, energy, (uint)seed * 7919, startCoins);
            run.Play(days);
            return run;
        }).ToArray();
        var done = runs.Where(r => r.PartHours.Count == Cfg.Parts.Length).Select(r => r.PartHours[^1] / 24).OrderBy(d => d).ToArray();
        Assert.That(done.Length, Is.EqualTo(runs.Length), "shops that are whole after ten days");
        Assert.That(done[done.Length / 2], Is.InRange(2, 8), "days to the last part");
        Assert.That(runs.Max(r => r.PartMinutes[0]), Is.LessThan(5), "minutes of play to the first part");
    }

    [Test]
    public void ALazyPlayerHardlyWaitsInTheFirstTenMinutes()
    {
        const int minutes = 10, startCoins = 200;
        var energy = Energy();
        var waits = Enumerable.Range(1, 200).AsParallel().Select(seed =>
        {
            var player = new LazyPlayer(Cfg, energy, seed, startCoins);
            player.Play(minutes);
            return player.Waited;
        }).ToArray();
        Assert.That(waits.Average(), Is.LessThan(0.5), "minutes of waiting");
        Assert.That(waits.Count(w => w >= 1), Is.LessThan(waits.Length * 0.15), "shops with a minute of waiting");
    }
}
