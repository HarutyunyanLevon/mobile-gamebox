namespace Gamebox.Merge.Rules.Tests;

public class MergeGameTests
{
    static readonly Cell Bag = new(0, 0), Near = new(0, 1), Far = new(3, 3);
    Shop _shop = null!;
    MergeGame Game => _shop.Game;

    [SetUp] public void Open() => _shop = new Shop();

    [Test]
    public void ATapCostsEnergyAndMakesAnItemInTheNearestCell()
    {
        Assert.That(Game.Tap(Bag));
        Assert.That((_shop.Look(0, 1), Game.Energy.Count), Is.EqualTo(("flower1", 19)));
        Assert.That(_shop.Events<Made>().Single().To, Is.EqualTo(Near));
    }

    [Test]
    public void DoubleCostsTwoAndMakesTheSecondLevel()
    {
        Game.Double = true;
        Game.Tap(Bag);
        Assert.That((_shop.Look(0, 1), Game.Energy.Count), Is.EqualTo(("flower2", 18)));
        _shop.Put(3, 3, "hive");
        Game.Tap(Far);
        Assert.That(Game.Cells.Any(c => Game[c] is { Kind: "honey", Level: 1 }), "what is free is never doubled");
        Assert.That(Game.Energy.Count, Is.EqualTo(18));
    }

    [Test]
    public void WithoutEnergyNothingHappensUntilItComesBack()
    {
        Assert.That(Game.Energy.TrySpend(20, "a test"));
        Assert.That(Game.Tap(Bag), Is.False);
        Assert.That(_shop.Events<Refused>().Single().Why, Is.EqualTo(Refusal.NoEnergy));
        _shop.Wait(59);
        Assert.That(Game.Energy.Count, Is.Zero);
        _shop.Wait(1);
        Assert.That(Game.Tap(Bag));
        _shop.Wait(100000);
        Assert.That(Game.Energy.Count, Is.EqualTo(10), "never over the most");
    }

    [Test]
    public void AGeneratorRestsAfterItsTapsAlsoWhileTheAppIsClosed()
    {
        for (int i = 0; i < 3; i++) Assert.That(Game.Tap(Bag));
        Assert.That(Game.Tap(Bag), Is.False);
        Assert.That(Game.Events.OfType<Refused>().Single().Why, Is.EqualTo(Refusal.Resting));
        Assert.That(Game.Energy.Count, Is.EqualTo(17), "a refused tap costs nothing");
        _shop.Reopen();
        _shop.Wait(99);
        Assert.That(Game.TapsLeft(Game[Bag]!), Is.Zero);
        _shop.Wait(1);
        Assert.That(Game.TapsLeft(Game[Bag]!), Is.EqualTo(3));
        Assert.That(_shop.Events<RestEnded>().Count(), Is.EqualTo(1));
    }

    [Test]
    public void AClockSetBackNeverMakesAWaitLonger()
    {
        for (int i = 0; i < 3; i++) Game.Tap(Bag);
        _shop.Wait(-100000);
        Assert.That(Game.RestLeft(Game[Bag]!).TotalSeconds, Is.EqualTo(100));
        _shop.Wait(100);
        Assert.That(Game.Tap(Bag));
    }

    [Test]
    public void AFullBoardRefusesATap()
    {
        foreach (var c in Game.Cells.Where(Game.IsFree).ToList()) Game.Place(c, "flower", 5);
        Assert.That(Game.Tap(Bag), Is.False);
        Assert.That(_shop.Events<Refused>().Single().Why, Is.EqualTo(Refusal.NoRoom));
        Assert.That(Game.Energy.Count, Is.EqualTo(20));
    }

    [Test]
    public void EqualItemsMergeIntoTheNext()
    {
        _shop.Put(1, 1, "flower", 2).Put(3, 3, "flower", 2);
        Assert.That(Game.CanMerge(Far, new(1, 1)));
        Assert.That(Game.Drop(Far, new(1, 1)));
        Assert.That((_shop.Look(1, 1), _shop.Look(3, 3)), Is.EqualTo(("flower3", "")));
    }

    [Test]
    public void TheLastLevelAndDifferentItemsChangePlaces()
    {
        _shop.Put(1, 1, "flower", 5).Put(3, 3, "flower", 5).Put(2, 2, "honey");
        Game.Drop(Far, new(1, 1));
        Assert.That(_shop.Events<Merged>(), Is.Empty);
        Game.Drop(new(2, 2), new(1, 1));
        Assert.That((_shop.Look(1, 1), _shop.Look(2, 2)), Is.EqualTo(("honey1", "flower5")));
        Game.Drop(new(1, 1), new(1, 0));
        Assert.That((_shop.Look(1, 0), _shop.Look(1, 1)), Is.EqualTo(("honey1", "")));
    }

    [Test]
    public void GeneratorsMergeAndStartFresh()
    {
        for (int i = 0; i < 3; i++) Game.Tap(Bag);
        _shop.Put(3, 3, "bag");
        Game.Drop(Far, Bag);
        Assert.That(Game[Bag]!.Level, Is.EqualTo(2));
        Assert.That(Game.TapsLeft(Game[Bag]!), Is.EqualTo(9));
    }

    [Test]
    public void MergingBesideWeedsClearsThemAndShowsWhatTheyHide()
    {
        (_shop.Cfg.OpenColumns, _shop.Cfg.OpenRows) = (2, 2); // the middle of 4x4: thin weeds around it
        _shop.Cfg.Start = [new() { Kind = "bag", Row = 1, Col = 1 }];
        _shop.Cfg.Hidden = [new() { Kind = "honey", Level = 2, Count = 99 }];
        Assert.That(Game.Cells.Count(c => Game.WeedsAt(c) == 1), Is.EqualTo(12));
        Assert.That(Game[new(0, 2)], Is.Null, "a secret");
        Assert.That(Game.Place(new(0, 2), "flower", 1), Is.False);
        _shop.Put(1, 2, "flower").Put(2, 2, "flower");
        Assert.That(Game.Drop(new(1, 2), new(0, 2)), Is.False);
        Game.Drop(new(2, 2), new(1, 2));
        Assert.That((_shop.Look(0, 2), _shop.Look(1, 3)), Is.EqualTo(("honey2", "honey2")));
        Assert.That(Game.Cells.Count(c => Game.WeedsAt(c) == 1), Is.EqualTo(10));
    }

    [Test]
    public void ThickWeedsNeedTwoMerges()
    {
        (_shop.Cfg.OpenColumns, _shop.Cfg.OpenRows, _shop.Cfg.ThickWeedsFrom) = (2, 2, 1);
        _shop.Cfg.Start = [new() { Kind = "bag", Row = 1, Col = 1 }];
        for (int i = 1; i >= 0; i--)
        {
            _shop.Put(1, 2, "flower").Put(2, 2, "flower");
            Game.Drop(new(2, 2), new(1, 2));
            Assert.That(Game.WeedsAt(new(0, 2)), Is.EqualTo(i));
        }
    }

    [Test]
    public void ABubbleIsPoppedForCoinsOrLeavesAFew()
    {
        (_shop.Cfg.BubbleChance, _shop.Cfg.BubbleFrom) = (1, 3);
        _shop.Put(1, 1, "flower", 2).Put(3, 3, "flower", 2);
        Game.Drop(Far, new(1, 1));
        var at = _shop.Events<Bubbled>().Single().At;
        Assert.That(Game.Drop(at, Far), Is.False, "a bubble cannot be moved");
        Assert.That(Game.Sell(at), Is.False);
        Assert.That(Game.Drop(new(1, 1), at), Is.False);
        Assert.That(Game.PopBubble(at));
        Assert.That((_shop.Coins, Game[at]!.IsBubble), Is.EqualTo((1000 - 4, false)));

        Game.Drop(new(1, 1), at); // level 4, and a bubble of it
        at = _shop.Events<Bubbled>().Last().At;
        _shop.Wait(59);
        Assert.That(Game[at], Is.Not.Null);
        _shop.Wait(1);
        Assert.That((Game[at], _shop.Coins), Is.EqualTo(((Piece?)null, 996 + 2)));
    }

    [Test]
    public void ASaleCanBeTakenBackOnce()
    {
        _shop.Put(1, 1, "flower", 4);
        Assert.That(Game.Sell(Bag), Is.False, "generators stay");
        Assert.That(Game.Sell(new(1, 1)));
        Assert.That((_shop.Look(1, 1), _shop.Coins), Is.EqualTo(("", 1004)));
        Assert.That(Game.Unsell());
        Assert.That((_shop.Look(1, 1), _shop.Coins), Is.EqualTo(("flower4", 1000)));
        Assert.That(Game.Unsell(), Is.False);
        Assert.That(_shop.Spent, Is.Zero, "nothing was bought");
    }

    [Test]
    public void TheBagHoldsPiecesAndGrows()
    {
        _shop.Put(1, 1, "flower", 4).Put(1, 2, "flower", 3).Put(1, 3, "honey");
        Assert.That(Game.ToBag(new(1, 1)) && Game.ToBag(new(1, 2)));
        Assert.That(Game.ToBag(new(1, 3)), Is.False);
        Assert.That(Game.GrowBag());
        Assert.That((_shop.Coins, Game.BagSlots, Game.BagPrice), Is.EqualTo((950, 3, (int?)null)));
        Assert.That(Game.ToBag(new(1, 3)));
        _shop.Reopen();
        Assert.That(Game.FromBag(0, Far));
        Assert.That((_shop.Look(3, 3), Game.Bag.Count), Is.EqualTo(("flower4", 2)));
    }

    [Test]
    public void AGeneratorAlsoRestsInTheBag()
    {
        for (int i = 0; i < 3; i++) Game.Tap(Bag);
        Game.ToBag(Bag);
        _shop.Wait(100);
        Assert.That(Game.TapsLeft(Game.Bag[0]), Is.EqualTo(3));
    }

    [Test]
    public void RestoringAPartCostsCoinsAndBringsGifts()
    {
        Assert.That(Game.Restore());
        Assert.That((_shop.Coins, Game.Restored, Game.Energy.Count, Game.Gifts.Single().Kind), Is.EqualTo((900, 1, 25, "hive")));
        Assert.That(Game.PlaceGift());
        Assert.That(Game.Cells.Count(c => Game[c] is { Kind: "hive" }), Is.EqualTo(1));
        _shop.Coins = 199;
        Assert.That(Game.Restore(), Is.False);
        _shop.Coins = 200;
        Assert.That(Game.Restore());
        Assert.That(Game.NextPart, Is.Null);
        Assert.That(Game.Restore(), Is.False);
    }

    [Test]
    public void ANewShopLeavesTheCoinsAndTheEnergy()
    {
        Game.Restore();
        Game.Tap(Bag);
        _shop.State.Started = false;
        _shop.Reopen();
        Assert.That((Game.Restored, _shop.Coins, Game.Energy.Count), Is.EqualTo((0, 900, 24)));
    }

    [Test]
    public void EveryChangeIsSavedAndNothingElse()
    {
        Game.Tick();
        int before = _shop.Changes;
        Game.Tick();
        Assert.That(_shop.Changes, Is.EqualTo(before));
        Game.Tap(Bag);
        Assert.That(_shop.Changes, Is.GreaterThan(before));
    }

    [Test]
    public void TheSameSeedPlaysTheSame()
    {
        string Play()
        {
            var shop = new Shop { Seed = 42 };
            shop.Cfg.BubbleChance = 0.5f;
            shop.Cfg.BubbleFrom = 2;
            var robot = new Robot(shop.Game);
            for (int i = 0; i < 40 && robot.Step(); i++) { }
            Assert.That(shop.Game.Seed, Is.EqualTo(42));
            return string.Join(' ', shop.Game.Cells.Select(c => shop.Look(c.Row, c.Col)));
        }
        Assert.That(Play(), Is.EqualTo(Play()));
    }

    [Test]
    public void WhatHasLeftTheGameLeavesTheSaveToo()
    {
        _shop.Put(1, 1, "honey", 3);
        Game.ToBag(new(1, 1));
        _shop.Put(1, 1, "honey", 3);
        _shop.Want("honey", 3);
        _shop.Cfg.Chains = _shop.Cfg.Chains[..1];
        _shop.Cfg.Generators = _shop.Cfg.Generators[..1];
        _shop.Reopen();
        Assert.That((_shop.Look(1, 1), Game.Bag.Count, Game.Orders[0].Wants[0].Kind), Is.EqualTo(("", 0, "flower")));
    }

    [Test]
    public void ALargerFirstBagGivesNoFreeSlots()
    {
        _ = Game;
        (_shop.Cfg.BagSlots, _shop.Cfg.MaxBagSlots) = (4, 6);
        _shop.Reopen();
        Assert.That((Game.BagSlots, Game.BagPrice ?? 0), Is.EqualTo((4, 50)));
    }

    [TestCase(5, 5)]
    [TestCase(2, 2)]
    public void ABoardOfAnotherSizeKeepsTheShop(int columns, int rows)
    {
        Game.Restore();
        Game.PlaceGift();
        _shop.Put(1, 2, "honey", 3).Put(1, 1, "flower", 5).Put(3, 3, "flower", 4).Put(3, 0, "flower", 2).Put(3, 1, "flower");
        Game.ToBag(new(1, 2));
        string Pieces() => string.Join(' ', Game.Cells.Select(c => Game[c]).OfType<Piece>().Concat(Game.Gifts).Select(p => $"{p.Kind}{p.Level}").OrderBy(p => p, StringComparer.Ordinal));
        string before = Pieces();
        var orders = Game.Orders[0].Wants[0];
        (_shop.Cfg.Columns, _shop.Cfg.Rows) = (columns, rows);
        _shop.Reopen();
        Assert.That((Game.Restored, _shop.Coins, Game.Bag.Single().Kind, Pieces()), Is.EqualTo((1, 900, "honey", before)));
        Assert.That((Game.Orders[0].Wants[0].Kind, Game.Orders[0].Wants[0].Level), Is.EqualTo((orders.Kind, orders.Level)));
        Assert.That(Game.Cells.Count(c => Game[c] is { } p && Game.IsGenerator(p)), Is.EqualTo(2), "generators find a cell first");
        Game.Tick();
    }

    [Test]
    public void ASmallerBoardLosesWeedsFirst()
    {
        (_shop.Cfg.OpenColumns, _shop.Cfg.OpenRows) = (2, 2);
        _shop.Cfg.Start = [new() { Kind = "bag", Row = 1, Col = 1 }];
        _ = Game;
        (_shop.Cfg.Columns, _shop.Cfg.Rows) = (3, 3);
        _shop.Reopen();
        Assert.That((_shop.Look(1, 1), Game.FreeCells, Game.Cells.Count(c => Game.WeedsAt(c) > 0)), Is.EqualTo(("bag1", 3, 5)));
    }

    [Test]
    public void ABrokenConfigIsRefused()
    {
        _shop.Cfg.Validate();
        _shop.Cfg.Generators[0].Makes = "stone";
        Assert.Throws<InvalidDataException>(() => _shop.Cfg.Validate());
    }
}
