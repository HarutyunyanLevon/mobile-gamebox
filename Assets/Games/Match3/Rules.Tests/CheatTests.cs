using System;
using System.Linq;
using NUnit.Framework;

namespace Gamebox.Match3.Rules.Tests;

public class CheatTests
{
    static readonly GameConfig Cfg = new();
    static readonly float Dt = 1f / Cfg.Game.StepsPerSecond;

    static GameSession New(int seed = 1, Limit limit = Limit.Time) => new(Cfg, new Random(seed), TestBoards.Types, new Level("Test", [(TestBoards.Gem, 1)])
    {
        Goals = [(TestBoards.Gem, 30), (TestBoards.Ice, Level.All), (TestBoards.Cake, 1)],
        Layout = [(new Cell(0, 0), TestBoards.Ice), (new Cell(0, 5), TestBoards.Ice), (new Cell(4, 4), TestBoards.Cake)],
    }, 60, 30) { Limit = limit };

    static int Left(GameSession s, PieceType type) => s.GoalsLeft.First(g => g.Type.Id == type.Id).Left;

    static void Play(GameSession s, int ticks)
    {
        for (int i = 0; i < ticks && !s.IsOver; i++)
        {
            if (i % 100 == 0 && Matcher.FindMove(s.Sim.Board) is var (a, b)) s.TryMove(a, b);
            s.Tick(Dt);
        }
    }

    static string Look(GameSession s) => $"{s.Score} {s.TimeLeft} {s.MovesLeft} " + string.Join(' ', s.GoalsLeft.Select(g => g.Left)) + string.Join(' ',
        from layer in Enum.GetValues(typeof(Layer)).Cast<Layer>() from p in s.Sim.Board.Pieces(layer) select $"{p.At}{p.Piece.Type.Id}{p.Piece.Color}{p.Piece.Hp}{p.Piece.State}");

    [Test]
    public void AGoalCanBeRaisedLoweredAndFinished()
    {
        var s = New();
        s.SetGoal(TestBoards.Gem, 31);
        Assert.Equal(31, Left(s, TestBoards.Gem));
        s.SetGoal(TestBoards.Gem, -5);
        Assert.Equal(0, Left(s, TestBoards.Gem));
        s.SetGoal(TestBoards.Gem, 2);
        Play(s, 3000);
        Assert.Equal(0, Left(s, TestBoards.Gem)); // candies still count after a cheat
    }

    [Test]
    public void AGoalForAllNeverWantsMoreThanThereAre()
    {
        var s = New();
        s.SetGoal(TestBoards.Ice, 9);
        Assert.Equal(2, Left(s, TestBoards.Ice));
        s.SetGoal(TestBoards.Ice, 1);
        Assert.Equal(1, Left(s, TestBoards.Ice));
    }

    [Test]
    public void FinishingEveryGoalWins()
    {
        var s = New();
        foreach (var (type, _) in s.GoalsLeft.ToArray()) s.SetGoal(type, 0);
        s.Tick(Dt);
        Assert.True(s.IsWon);
        for (int i = 0; i < 6000 && !s.IsOver; i++) s.Tick(Dt);
        Assert.Equal(Result.Won, s.Result);
    }

    [TestCase(Limit.Time)]
    [TestCase(Limit.Moves)]
    public void AStoppedLimitDoesNotRunOut(Limit limit)
    {
        var s = New(limit: limit);
        s.LimitStopped = true;
        Play(s, 2000);
        Assert.True(s.Score > 0);
        Assert.Equal((60f, 30), (s.TimeLeft, s.MovesLeft));
        s.LimitStopped = false;
        Play(s, 500);
        Assert.True(limit == Limit.Time ? s.TimeLeft < 60 : s.MovesLeft < 30);
    }

    [Test]
    public void ALoadedBoardIsTheSavedOneAndReplaysTheSame()
    {
        var s = New(limit: Limit.Moves);
        s.LimitStopped = true;
        Play(s, 900);
        for (int i = 0; i < 5000 && !s.Sim.AllIdle(); i++) s.Tick(Dt);
        s.SetGoal(TestBoards.Gem, 200);
        var save = s.Save(7);
        var one = GameSession.Load(save, Cfg, TestBoards.Types, s.Level);
        var two = GameSession.Load(save, Cfg, TestBoards.Types, s.Level);
        Assert.Equal(Look(s), Look(one));
        Play(one, 1500);
        Play(two, 1500);
        Assert.Equal(Look(one), Look(two));
        Assert.NotEqual(Look(s), Look(one));
    }

    [Test]
    public void ALogLineKnowsItsCells()
    {
        var s = New();
        var log = new GameLog();
        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        s.TrySwap(a, b);
        for (int i = 0; i < 500; i++)
        {
            s.Tick(Dt);
            log.Read(s);
        }
        Assert.Equal([a, b], log.Visible.First(e => e.Flag == LogFlag.Swaps).Cells);
        Assert.True(log.Visible.First(e => e.Text.StartsWith("Matched")).Cells.Count >= 3);
    }

    [Test]
    public void ABrokenSaveIsRefused()
    {
        var save = New().Save(1);
        save.Pieces[0].Row = 99;
        Assert.Throws<System.IO.InvalidDataException>(() => GameSession.Load(save, Cfg, TestBoards.Types, New().Level));
    }
}
