namespace Gamebox.Tiles.Rules.Tests;

public class CareerTests
{
    const int Levels = 30;

    readonly TilesConfig _cfg = new();
    TilesProgress _progress = new();
    Records _records = new();
    int _day = 100;
    TilesCareer _career = null!;

    [SetUp]
    public void Begin()
    {
        (_progress, _records, _day) = (new(), new(), 100);
        Reopen();
    }

    // In place of the app's.
    class Records : ILevelRecords
    {
        public readonly Dictionary<int, (int Stars, int Wins, int Best)> Levels = [];
        public int Stars(int level) => Levels.GetValueOrDefault(level).Stars;
        public int Wins(int level) => Levels.GetValueOrDefault(level).Wins;

        public void Add(int level, bool won, int score, int stars)
        {
            var old = Levels.GetValueOrDefault(level);
            Levels[level] = (Math.Max(old.Stars, stars), old.Wins + (won ? 1 : 0), Math.Max(old.Best, score));
        }
    }

    static TileLevel Level() => new() { Spots = Table.Pyramid().Spots, Kinds = 5, Seeds = [1, 2, 3], TwoStars = 100, ThreeStars = 5000 };

    void Reopen()
    {
        var file = new StringWriter();
        var xml = new System.Xml.Serialization.XmlSerializer(typeof(TilesProgress));
        xml.Serialize(file, _progress);
        _progress = (TilesProgress)xml.Deserialize(new StringReader(file.ToString()))!;
        var letters = Enumerable.Range(0, 56).Select(i => new TileLetter { Pile = 6, Seals = [0], Kinds = 5, Seed = (uint)i + 50, ThreeStars = 5000 }).ToArray();
        _career = new(_cfg, [.. Enumerable.Range(0, Levels).Select(_ => Level())], letters, _progress, _records, () => _day);
    }

    LevelEnd Win(int level) => End(_career.Play(level), true);
    LevelEnd Lose(int level) => End(_career.Play(level), false);

    LevelEnd End(TilesGame game, bool win)
    {
        game.Tap(game.Hint());
        if (win) game.Win();
        else game.Lose();
        return _career.End();
    }

    void OpenLetters() { for (int i = 1; i <= _cfg.LetterOpensAfter; i++) Win(i); }

    [Test]
    public void TheFirstWinPaysAndOpensTheNextLevel()
    {
        Assert.That((_career.Next, _career.IsOpen(1), _career.IsOpen(2)), Is.EqualTo((1, true, false)));
        Assert.Throws<ArgumentException>(() => _career.Play(2));
        var end = Win(1);
        Assert.That((end.Won, end.TakesLife, end.Stars, end.NewStars, end.Coins), Is.EqualTo((true, false, 2, 2, 30 + 2 * 5)));
        Assert.That((_career.Next, _career[1].Wins, _career[1].Stars), Is.EqualTo((2, 1, 2)));
        end = Win(1);
        Assert.That((end.Coins, end.Items.Count, _career[1].Wins), Is.EqualTo((0, 0, 2)), "again: only new stars");
        Assert.That(_records.Levels[1], Is.EqualTo((2, 2, end.Score)), "the app knows it");
        end = Win(2);
        Assert.That(end.Items, Is.EqualTo(new[] { new BoosterCount(Booster.Undo, 3) }));
        Assert.That((end.Opened.Single(), _career.IsOpen(Booster.Undo), _career.IsOpen(Booster.TakeOut)), Is.EqualTo((Booster.Undo, true, false)));
        Win(3); Win(4);
        end = Win(5);
        Assert.That((_career.IsHard(5), end.Coins), Is.EqualTo((true, 60 + 10 + end.Pages.Count * 100)));
        Assert.That(end.Items[0], Is.EqualTo(new BoosterCount(Booster.Undo, 1)));
        for (int i = 6; i <= Levels; i++) end = Win(i);
        Assert.That(end.Items[0].Booster, Is.EqualTo(Booster.Magnet), "level 30");
        Assert.That((_career.Next, _career.IsOpen(30)), Is.EqualTo((0, true)));
    }

    [Test]
    public void LossesChangeTheSeedAndBringHelp()
    {
        var seeds = new List<uint>();
        var help = new List<int>();
        for (int i = 0; i < 7; i++)
        {
            var game = _career.Play(1);
            seeds.Add(game.Seed);
            help.Add(game.FreeTakeOuts);
            Assert.That(End(game, false).TakesLife);
            Reopen();
        }
        Assert.That(seeds, Is.EqualTo(new uint[] { 1, 2, 3, 3, 3, 3, 3 }));
        Assert.That(help, Is.EqualTo(new[] { 0, 0, 0, 1, 1, 1, 2 }));
        var last = _career.Play(1);
        last.Tap(last.Hint());
        last.TakeOut();
        Assert.That(last.FreeTakeOuts, Is.EqualTo(1));
        last.Win();
        _career.End();
        Assert.That((_career.Play(1).Seed, _career[1].Losses), Is.EqualTo((1u, 0)), "a win forgets them");
    }

    [Test]
    public void LeavingCostsALifeOnlyAfterTheFirstTap()
    {
        Win(1);
        _career.Play(2);
        Assert.That((_career.Waiting, _career.WaitingCostsLife), Is.EqualTo((2, false)));
        Assert.That(_career.End().TakesLife, Is.False);
        Assert.That((_career[2].Losses, _records.Levels.ContainsKey(2)), Is.EqualTo((0, false)), "nothing was played");

        var game = _career.Play(2);
        game.Tap(game.Hint());
        Reopen();
        Assert.That((_career.Waiting, _career.WaitingCostsLife), Is.EqualTo((2, true)));
        Assert.Throws<InvalidOperationException>(() => _career.Play(1));
        Assert.That(_career.Play(2).Left, Is.EqualTo(29), "as it was left");
        Assert.That(_career.End().TakesLife);
        Assert.That(_career.Waiting, Is.Zero);
        _career.Play(1);
    }

    [Test]
    public void AFinishedLevelWaitsForItsWindow()
    {
        var game = _career.Play(1);
        game.Win();
        Reopen();
        Assert.That((_career.Waiting, _career.WaitingCostsLife), Is.EqualTo((1, false)));
        Assert.That(_career.Play(1).Result, Is.EqualTo(Result.Won));
        Assert.That(_career.End().Coins, Is.GreaterThanOrEqualTo(30));

        _career.Play(2).Tap(_career.Game!.Hint());
        _career.Game.Lose();
        Reopen();
        Assert.That((_career.Play(2).Result, _career.Game!.CanContinue), Is.EqualTo((Result.Lost, true)));
        _career.Game.Continue();
        Reopen();
        _career.Play(2).Lose();
        Assert.That(_career.Game!.CanContinue, Is.False, "once for each try, also after closing the app");
    }

    [Test]
    public void AWaitingLevelWithAnotherLayoutStartsAgainForFree()
    {
        var game = _career.Play(1);
        game.Tap(game.Hint());
        _progress.Route.Game.Pile++;
        _progress.Route.Game.Pictures = [1];
        Reopen();
        game = _career.Play(1);
        Assert.That((game.Left, game.Taps, _career.WaitingCostsLife), Is.EqualTo((30, 0, false)));
        Assert.That(_progress.Route.Game.Pictures.Length, Is.EqualTo(5));
    }

    [Test]
    public void ClearsFillTheAlbum()
    {
        var end = Lose(1);
        Assert.That(end.Album, Is.Empty);
        end = Win(1);
        Assert.That(end.Album.Sum(a => a.Now - a.Before), Is.EqualTo(10));
        Assert.That(_progress.Clears.Sum(), Is.EqualTo(10));
        int[] page = [.. Enumerable.Range(0, 6)];
        foreach (int i in page) _progress.Clears[i] = 2;
        Assert.That((_career.IsPageFull(0), _career.FullOn(0)), Is.EqualTo((false, 0)));
        _career.FillPage(0);
        Assert.That((_career.IsPageFull(0), _career.ClearsNeeded(0), _career.ClearsNeeded(29)), Is.EqualTo((true, 3, 5)));

        // also at the end of a lost level, and once
        end = Lose(2);
        Assert.That((end.Won, end.Pages.Single(), end.Coins, end.Items.Single()), Is.EqualTo((false, 0, 100, new BoosterCount(Booster.Magnet, 1))));
        Assert.That(Lose(2).Pages, Is.Empty);
        for (int i = 1; i < 5; i++) _career.FillPage(i);
        end = Lose(2);
        Assert.That((end.Pages.Count, end.AlbumFull, end.Coins), Is.EqualTo((4, true, 600)));
    }

    [Test]
    public void ALostLevelCountsItsClears()
    {
        var game = _career.Play(1);
        game.Magnet();
        game.Lose();
        Assert.That(_career.End().Album.Single().Now, Is.EqualTo(1));
    }

    [Test]
    public void PicturesComeFromOpenPagesNewOnesFirst()
    {
        for (uint seed = 1; seed < 200; seed++)
            for (int level = 1; level <= 30; level++)
            {
                var pictures = _cfg.ChoosePictures(level, level < 6 ? 11 : 14, seed);
                Assert.That(pictures, Is.Unique);
                Assert.That(pictures.All(p => p < _cfg.GoldPicture && _cfg.Pages[p / 6].OpensAt <= level));
                foreach (var pair in _cfg.Apart) Assert.That(pictures.Count(pair.Has), Is.LessThan(2), "never two that look alike");
                foreach (int page in new[] { 2, 3, 4 })
                    if (_cfg.Pages[page].OpensAt == level) Assert.That(pictures.Count(p => p / 6 == page), Is.EqualTo(page == 4 ? 5 : 6), "a new page comes first");
            }
        Assert.That(_cfg.ChoosePictures(20, 9, 5), Is.EqualTo(_cfg.ChoosePictures(20, 9, 5)));
        Assert.Throws<InvalidDataException>(() => _cfg.ChoosePictures(1, 12, 1), "teapot and watering can");
        Assert.That(_cfg.ChoosePictures(6, 4, 1).All(p => p / 6 == 2), "as many as fit");
    }

    [Test]
    public void TheLetterPaysOnceADay()
    {
        Assert.That(_career.Letter, Is.EqualTo(LetterState.Locked));
        Assert.Throws<InvalidOperationException>(() => _career.PlayLetter());
        OpenLetters();
        Assert.That(_career.Letter, Is.EqualTo(LetterState.New));
        var waiting = _career.Play(3);
        waiting.Tap(waiting.Hint());

        var game = _career.PlayLetter();
        Assert.That((game.Seed, _career.IsLetter, _career.Level), Is.EqualTo((100u % 56 + 50, true, 100)));
        var end = End(game, false);
        Assert.That((end.TakesLife, end.IsLetter), Is.EqualTo((false, true)));
        Assert.That(_career.PlayLetter().Seed, Is.EqualTo(game.Seed), "the same deal until it is won");
        end = End(_career.Game!, true);
        Assert.That(end.Coins - 100 * end.Pages.Count - (end.AlbumFull ? 200 : 0), Is.EqualTo(50), "and nothing for stars");
        Assert.That((_career.Letter, _career.LettersWon), Is.EqualTo((LetterState.Delivered, 1)));
        Assert.That((_career.Waiting, _career.Play(3).Left), Is.EqualTo((3, 29)), "the route waits as it was");
        _career.End();

        // the clock set back: it can be played, but does not pay
        _day = 99;
        Assert.That((_career.Letter, _career.LetterPays), Is.EqualTo((LetterState.New, false)));
        end = End(_career.PlayLetter(), true);
        Assert.That((end.Coins - 100 * end.Pages.Count, _career.LettersWon), Is.EqualTo((0, 1)));

        // set ahead: it pays, and then nothing until that day
        _day = 200;
        Assert.That(_career.LetterPays);
        Assert.That(End(_career.PlayLetter(), true).Coins, Is.GreaterThanOrEqualTo(50));
        _day = 101;
        end = End(_career.PlayLetter(), true);
        Assert.That(end.Coins, Is.EqualTo(100 * end.Pages.Count));
    }

    [Test]
    public void ALetterOfYesterdayCanBeFinished()
    {
        OpenLetters();
        _career.PlayLetter();
        _day = 101;
        Assert.That(_career.PlayLetter().Seed, Is.EqualTo(101u % 56 + 50), "not begun: today's");
        _career.Game!.Tap(_career.Game.Hint());
        _day = 102;
        Reopen();
        Assert.That(_career.Letter, Is.EqualTo(LetterState.Waiting));
        var end = End(_career.PlayLetter(), true);
        Assert.That((end.Level, end.Coins >= 50, _career.Letter), Is.EqualTo((101, true, LetterState.New)), "then today's opens");
    }

    [Test]
    public void EverySeventhLetterBringsBoosters()
    {
        OpenLetters();
        for (int i = 0; i < 5; i++) _career.FillPage(i);
        Win(1);
        for (int i = 1; i <= 14; i++, _day++)
            Assert.That(End(_career.PlayLetter(), true).Items.Select(x => x.Booster), Is.EqualTo(i % 7 == 0 ? new[] { Booster.TakeOut, Booster.Magnet } : []), $"letter {i}");
    }

    [Test]
    public void CheatsMoveTheCareer()
    {
        var game = _career.Jump(20);
        Assert.That(_career.RestartWithNextSeed().Seed, Is.EqualTo(2));
        Assert.That(_career.Restart(77).Seed, Is.EqualTo(77));
        game = _career.Game!;
        var saved = _progress.Route.Game.Copy();
        game.Tap(game.Hint());
        Assert.That(_career.Load(false, 20, saved).Left, Is.EqualTo(30));
        _career.OpenAll(3);
        Assert.That((_career.Next, _career[30].Stars, _career.Letter), Is.EqualTo((0, 3, LetterState.New)));
        End(_career.JumpToLetter(), true);
        Assert.That(_career.Letter, Is.EqualTo(LetterState.Delivered));
        _career.ForgetLetter();
        Assert.That(_career.Letter, Is.EqualTo(LetterState.New));
        _career.ForgetAlbum();
        Assert.That(_progress.Clears.Sum() + _progress.PaidPages.Count, Is.Zero);
    }

    [Test]
    public void ALostLevelThatACheatWentToCanBeTriedAgain()
    {
        _career.Jump(20);
        Assert.That(_career.End().Won, Is.False);
        Assert.That(_career.Play(20).Result, Is.EqualTo(Result.Playing));
        Assert.Throws<ArgumentException>(() => _career.Play(21));
    }

    [Test]
    public void ASavedPileOpensItsOwnLevelOrLetter()
    {
        var game = _career.Jump(20);
        game.Tap(game.Hint());
        var level = _progress.Route.Game.Copy();
        game = _career.JumpToLetter();
        game.Tap(game.Hint());
        var letter = _progress.Letter.Game.Copy();
        int left = game.Left;
        _day++;
        _career.Jump(3);
        Assert.That((_career.Load(false, 20, level).Left, _career.Level, _career.Waiting), Is.EqualTo((29, 20, 20)));
        Assert.That((_career.Load(true, 100, letter).Left, _career.Level, _career.IsLetter), Is.EqualTo((left, 100, true)));

        var look = _career.Game;
        Assert.Throws<InvalidDataException>(() => _career.Load(false, Levels + 1, level.Copy()), "no such level");
        Assert.Throws<InvalidDataException>(() => _career.Load(false, 0, new()), "an empty file");
        Assert.Throws<InvalidDataException>(() => _career.Load(true, 100, level.Copy()), "another layout");
        Assert.That((_career.Game, _career.Level), Is.EqualTo((look, 100)), "a refused one changes nothing");
    }

    [Test]
    public void CheatsChangeThePile()
    {
        var t = new Table(Table.Hill());
        t.Level.Gold = true;
        var game = t.Game;
        int covered = Enumerable.Range(0, 90).First(i => !game.IsFree(i) && game.IsSeen(i)), free = Enumerable.Range(0, 90).First(game.IsFree);
        foreach (var blocker in new[] { Blocker.Seal, Blocker.String, Blocker.Ink, Blocker.None })
        {
            Assert.That(game.SetBlocker(free, blocker), $"{blocker}");
            Assert.That(game.BlockerOn(free), Is.EqualTo(blocker));
        }
        Assert.That(game.SetBlocker(free, Blocker.Envelope), Is.False, "nothing covers it");
        Assert.That(game.SetBlocker(covered, Blocker.Envelope) && game.IsClosed(covered));
        Assert.That(game.SetBlocker(covered, Blocker.None) && !game.IsClosed(covered));
        Assert.That(game.SetKind(free, 3) && game.KindOf(free) == 3);
        Assert.That(t.State.Kinds.GroupBy(k => k).All(g => g.Count() % 3 == 0));
        game.RaiseExpress();
        Assert.That(game.Express, Is.EqualTo(1));
        Assert.That(game.ClearGold());
        Assert.That(t.Told(TilesEventKind.Courier), Is.Not.Empty);
        Assert.That(game.ClearGold(), Is.False);
        game.Fill(6);
        Assert.That((game.Tray.Count, game.Result), Is.EqualTo((6, Result.Playing)));
        t.Reopen();
        Assert.That(t.Game.Tray.Count, Is.EqualTo(6), "a changed blocker does not start the level again");
    }

    [Test]
    public void TheLogSaysWhatHappened()
    {
        var t = Table.Apart([new(2, 0, 0, Blocker.Seal), new(0, 0, 0), new(4, 0, 0, Blocker.Ink, wet: true), new(4, 0, 1)], 1, 0, 1, 0, 0, TileLevel.GoldKind, TileLevel.GoldKind, TileLevel.GoldKind, 1).Tap(1, 3, 4, 5, 6, 7);
        t.Game.Tap(2);
        var log = new TilesLog(new()) { Time = 12 };
        log.Read(t.Game);
        log.Pile(t.Game);
        log.Hint(t.Game, 0);
        log.End(t.Game, 12, 1);
        var lines = log.Visible.Select(e => e.Text).ToArray();
        Assert.That(lines, Does.Contain("tap 3 tulip, shelf 2").And.Contain("clear tulip, Express 1, +100").And.Contain("seal 0 broken by 1").And.Contain("clear gold, Express 1, +100")
            .And.Contain("ink 2 dry").And.Contain("refused 2, ink").And.Contain("next tap: 0 cactus").And.Contain($"level 12 seed 12345 try 1: lost, 3 left, 12 s, tap 6, boosters 0"));
        Assert.That(log.Visible.First(e => e.Text.StartsWith("clear tulip")).Cells.Select(c => c.Row), Is.EqualTo(new[] { 1, 3, 4 }));
        Assert.That(lines, Has.Some.Contains("layer 0").And.Some.Contains("b~"));
    }
}
