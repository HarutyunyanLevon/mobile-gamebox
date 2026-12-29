namespace Gamebox.Merge.Rules.Tests;

public class OrderTests
{
    Shop _shop = null!;
    MergeGame Game => _shop.Game;

    [SetUp] public void Open() => _shop = new Shop();

    [Test]
    public void ServingTakesTheItemsAndPaysForTheirTaps()
    {
        _shop.Want("flower", 4, coins: 16);
        Assert.That(Game.CanServe(0), Is.False);
        _shop.Put(1, 1, "flower", 4).Put(2, 2, "flower", 4);
        string customer = Game.Orders[0].Customer;
        Assert.That(Game.Serve(0));
        Assert.That((_shop.Coins, _shop.Look(1, 1), _shop.Look(2, 2)), Is.EqualTo((1000 + 16, "", "flower4")));
        Assert.That(Game.ServedOf(customer), Is.EqualTo(1));
        Assert.That(Game.Serve(0), Is.False);
    }

    [Test]
    public void TwoOfTheSameNeedTwoItems()
    {
        _shop.State.Orders.Clear();
        _shop.Reopen();
        _ = Game;
        _shop.State.Orders[0].Wants = [new() { Kind = "flower", Level = 2 }, new() { Kind = "flower", Level = 2 }];
        _shop.Put(1, 1, "flower", 2);
        Assert.That(Game.CanServe(0), Is.False);
        _shop.Put(1, 2, "flower", 2);
        Assert.That(Game.CanServe(0));
    }

    [Test]
    public void TheNextOrderComesAfterAPause()
    {
        Game.FinishOrder(0);
        _shop.Wait(29);
        Assert.That(Game.Orders[0].ComesAt, Is.Not.Zero);
        Assert.That(Game.CanServe(0), Is.False, "an order that is not here asks for nothing");
        _shop.Wait(1);
        Assert.That((Game.Orders[0].ComesAt, Game.Orders[0].Wants.Count), Is.EqualTo((0L, 1)));
    }

    [Test]
    public void OrdersOnlyAskForWhatCanBeMadeInTheirSize()
    {
        for (int i = 0; i < 300; i++)
        {
            Game.ReplaceOrder(0);
            var want = Game.Orders[0].Wants.Single();
            Assert.That(want.Kind, Is.EqualTo("flower"), "there is no beehive yet");
            Assert.That(MergeConfig.TapsFor(want.Level), Is.InRange(2, 8));
        }
    }

    [Test]
    public void FreeItemsAreOnlyExtras()
    {
        (_shop.Cfg.Orders[0].PairChance, _shop.Cfg.Orders[0].FreeItems) = (1, true);
        _shop.Put(3, 3, "hive");
        for (int i = 0; i < 100; i++)
        {
            Game.ReplaceOrder(0);
            Assert.That(Game.Orders[0].Wants.Select(w => w.Kind), Is.EqualTo(new[] { "flower", "honey" }));
        }
    }

    [Test]
    public void TheFlowerOfTheDayIsAskedForOnceAndPaysDouble()
    {
        _shop.Cfg.Orders[0].AsksForDaily = true;
        _shop.Cfg.Orders[0].MaxTaps = 2; // else only the second level
        Assert.That(Game.Orders[0].Wants.Single().Level, Is.EqualTo(3));
        Assert.That(Game.Orders[0].Coins, Is.EqualTo(16));
        Game.FinishOrder(0);
        _shop.Wait(30);
        Assert.That(Game.Orders[0].Wants.Single().Level, Is.EqualTo(2));
        _shop.Day++;
        Game.FinishOrder(0);
        _shop.Wait(30);
        Assert.That(Game.Orders[0].Wants.Single().Level, Is.EqualTo(3));
        Assert.That(_shop.Events<DayChanged>().Count(), Is.EqualTo(1));
    }

    [Test]
    public void AnOrderKeepsItsPriceWhenTheDayChanges()
    {
        (_shop.Cfg.Orders[0].MinTaps, _shop.Cfg.Orders[0].MaxTaps, _shop.Cfg.DailyLevels) = (4, 4, [2, 3]); // the order asks for the third level
        while (Game.DailyLevel != 3) { _shop.Day++; Game.Tick(); }
        Game.ReplaceOrder(0);
        Assert.That((Game.Orders[0].Coins, Game.Orders[0].Wants[0].Daily), Is.EqualTo((16, true)));
        while (Game.DailyLevel == 3) { _shop.Day++; Game.Tick(); }
        _shop.Reopen();
        Assert.That((Game.Orders[0].Coins, Game.Orders[0].Wants[0].Daily), Is.EqualTo((16, true)));
        _shop.Put(1, 1, "flower", 3);
        Game.Serve(0);
        Assert.That(_shop.Coins, Is.EqualTo(1016));
    }

    [Test]
    public void AnOldOrderWithoutAPriceGetsTodays()
    {
        _shop.Want("flower", 3);
        _shop.Reopen();
        Assert.That(Game.Orders[0].Coins, Is.EqualTo(16));
    }

    [Test]
    public void AnOrderOfACustomerWhoLeftGoesToAnother()
    {
        _shop.Want("flower", 3);
        Game.Orders[0].Customer = "Nobody";
        _shop.Reopen();
        Assert.That(_shop.Cfg.Customers, Does.Contain(Game.Orders[0].Customer));
        Assert.That(Game.Orders[0].Wants[0].Level, Is.EqualTo(3));
    }

    [Test]
    public void TheHintLeavesWhatAnOrderNeeds()
    {
        _shop.Want("flower", 3);
        _shop.Put(1, 1, "flower", 3).Put(1, 2, "flower", 3);
        Assert.That(Game.FindPair(any: false), Is.Null);
        Assert.That(Game.FindPair(), Is.EqualTo((new Cell(1, 1), new Cell(1, 2))), "the lesson takes any");
        _shop.Put(1, 3, "flower", 3);
        Assert.That(Game.FindPair(any: false), Is.EqualTo((new Cell(1, 2), new Cell(1, 3))), "the order takes the first");
        Game.ClearItems();
        _shop.Put(1, 1, "flower", 3).Put(1, 2, "flower", 3).Put(3, 1, "flower").Put(3, 2, "flower");
        Assert.That(Game.FindPair(), Is.EqualTo((new Cell(3, 1), new Cell(3, 2))), "others come first");
    }

    [Test]
    public void EachThirdBigOrderBringsAGenerator()
    {
        _shop.Cfg.Orders[0].GiftEvery = 3;
        for (int i = 0; i < 6; i++)
        {
            Assert.That(Game.Orders[0].Gift, Is.EqualTo(i % 3 == 2 ? "bag" : ""));
            Game.FinishOrder(0);
            _shop.Wait(30);
        }
        Assert.That(Game.Gifts.Count, Is.EqualTo(2));
    }

    [Test]
    public void OtherOrdersComeOnlyForThoseThatAreHere()
    {
        _shop.Cfg.Orders = [_shop.Cfg.Orders[0], new() { MinTaps = 2, MaxTaps = 8, PairChance = 0 }];
        Game.FinishOrder(0);
        var (waits, here) = (Game.Orders[0], Game.Orders[1]);
        Game.ReplaceOrders();
        Assert.That(Game.Orders[0], Is.SameAs(waits));
        Assert.That(Game.Orders[1], Is.Not.SameAs(here));
        Assert.That(Game.Orders[1].ComesAt, Is.Zero);
    }

    [Test]
    public void TheLogTellsWhatHappenedAndPrintsTheBoard()
    {
        var log = new MergeLog(_shop.Cfg);
        _shop.Want("flower", 2, coins: 4);
        _shop.Put(0, 1, "flower").Put(0, 2, "flower");
        Game.Events.Clear();
        Game.Drop(new(0, 2), new(0, 1));
        Game.Serve(0);
        log.Read(Game);
        Assert.That(log.Visible.Select(e => e.Text), Does.Contain("Merged into Sprout (2) at (1,2)"));
        Assert.That(log.Visible.Last().Text, Does.Contain("Sprout (2), +4 coins"));
        log.Board(Game);
        Assert.That(log.Visible.Last().Text.Split('\n')[0], Is.EqualTo("S1  .   .   .  "));
        Assert.That(log.Export(Game), Does.Contain("Energy: 20"));
    }
}
