using System;

namespace Gamebox.Plain;

// Since = UTC ticks the next one counts from, or ticks of Played.
[Serializable]
public class RefillData
{
    public bool Started;
    public int Count;
    public long Since;
    public long Played; // ticks of play time so far, where that counts
}

// With real time it goes on while the app is closed, with play time only when a game steps it.
public class Refill : IRefill
{
    readonly RefillData _data;
    readonly Func<DateTime> _utcNow;
    readonly Action _changed;

    public event Action<int, string>? Counted; // by how many, and why

    // utcNow = null for play time.
    public Refill(RefillData data, int max, TimeSpan each, Func<DateTime>? utcNow, Action changed, int? start = null)
    {
        (_data, Max, Each, _utcNow, _changed) = (data, max, each, utcNow ?? (() => new DateTime(data.Played, DateTimeKind.Utc)), changed);
        // a damaged save must stay playable
        (data.Count, data.Since, data.Played) = (Math.Max(0, data.Count), Math.Max(0, data.Since), Math.Clamp(data.Played, 0, DateTime.MaxValue.Ticks / 2));
        if (_data.Started) return;
        (_data.Started, _data.Count) = (true, start ?? max);
        changed();
    }

    public int Max { get; }
    public TimeSpan Each { get; }
    public int Count { get { Update(); return _data.Count; } }
    public bool IsFull => Count >= Max;

    public TimeSpan Next => IsFull ? TimeSpan.Zero : new DateTime(_data.Since, DateTimeKind.Utc) + Each - _utcNow();

    // Never below nothing. Without a reason only in tests and where nobody logs.
    public void Add(int count, string reason = "") => Set((int)Math.Clamp((long)Count + count, 0, int.MaxValue), reason);

    public bool TrySpend(int count = 1, string reason = "")
    {
        if (Count < count) return false;
        Set(_data.Count - count, reason);
        return true;
    }

    public void Set(int count, string reason)
    {
        Update();
        if (_data.Count >= Max && count < Max) _data.Since = _utcNow().Ticks;
        Change(count, reason);
    }

    public void Step(float seconds) => _data.Played += (long)(seconds * TimeSpan.TicksPerSecond);

    void Change(int count, string reason)
    {
        int by = count - _data.Count;
        _data.Count = count;
        _changed();
        if (by != 0) Counted?.Invoke(by, reason);
    }

    void Update()
    {
        if (_data.Count >= Max) return;
        long now = _utcNow().Ticks;
        if (_data.Since > now) _data.Since = now; // the phone's clock was set back
        long more = (now - _data.Since) / Each.Ticks;
        if (more == 0) return;
        _data.Since += more * Each.Ticks;
        Change((int)Math.Min(Max, _data.Count + more), "waiting");
    }
}
