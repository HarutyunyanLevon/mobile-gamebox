using System;

namespace Gamebox.Plain;

// Since = UTC ticks the next one counts from.
[Serializable]
public class RefillData
{
    public bool Started;
    public int Count;
    public long Since;
}

// Something that comes back one by one with real time, up to the most: lives, energy. Gifts can go over it.
public class Refill
{
    readonly RefillData _data;
    readonly Func<DateTime> _utcNow;
    readonly Action _changed;

    public Refill(RefillData data, int max, TimeSpan each, Func<DateTime> utcNow, Action changed, int? start = null)
    {
        (_data, Max, Each, _utcNow, _changed) = (data, max, each, utcNow, changed);
        if (_data.Started) return;
        (_data.Started, _data.Count) = (true, start ?? max);
        changed();
    }

    public int Max { get; }
    public TimeSpan Each { get; }
    public int Count { get { Update(); return _data.Count; } }
    public bool IsFull => Count >= Max;

    // Until the next one, zero when full.
    public TimeSpan Next => IsFull ? TimeSpan.Zero : new DateTime(_data.Since, DateTimeKind.Utc) + Each - _utcNow();

    public void Add(int count)
    {
        Update();
        _data.Count += count;
        _changed();
    }

    public bool TrySpend(int count = 1)
    {
        Update();
        if (_data.Count < count) return false;
        if (_data.Count >= Max && _data.Count - count < Max) _data.Since = _utcNow().Ticks;
        _data.Count -= count;
        _changed();
        return true;
    }

    void Update()
    {
        if (_data.Count >= Max) return;
        long now = _utcNow().Ticks;
        if (_data.Since > now) _data.Since = now; // the phone's clock was set back
        long more = (now - _data.Since) / Each.Ticks;
        if (more == 0) return;
        _data.Count = (int)Math.Min(Max, _data.Count + more);
        _data.Since += more * Each.Ticks;
        _changed();
    }
}
