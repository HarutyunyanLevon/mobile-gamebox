using System;

namespace Gamebox.Plain;

// Something that comes back one by one, up to the most: lives, energy, sniffs. Gifts can go over it. reason = a short text for the log.
public interface IRefill
{
    int Count { get; }
    int Max { get; }
    bool IsFull { get; }
    TimeSpan Next { get; } // until the next one, zero when full
    void Add(int count, string reason);
    bool TrySpend(int count, string reason);
    void Set(int count, string reason); // such as a visit that begins with a full dog
    void Step(float seconds); // of play: only what comes back in play time needs it
}
