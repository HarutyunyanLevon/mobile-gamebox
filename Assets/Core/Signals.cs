using System;

namespace Gamebox.Core
{
    // Saved in assets by number: add new ones at the end.
    public enum SignalKind { LevelWon, LevelLost, PieceCleared, BonusFired, ScoreGained, BoosterUsed, CoinsSpent, QuestClaimed, ItemMerged, OrderServed, PartRestored, ThingFound, VisitFinished, BundleTied, PageFilled }

    // Something happened in a game or system. Id says what exactly, for example the piece.
    public readonly struct Signal
    {
        public readonly SignalKind Kind;
        public readonly string Id;
        public readonly int Amount;

        public Signal(SignalKind kind, string id = "", int amount = 1) => (Kind, Id, Amount) = (kind, id, amount);
    }

    // How games tell the shared systems what happened, without knowing who listens.
    public class Signals
    {
        public event Action<Signal> Sent;
        public void Send(SignalKind kind, string id = "", int amount = 1) => Sent?.Invoke(new Signal(kind, id, amount));
    }
}
