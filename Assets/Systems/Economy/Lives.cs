using System;
using Gamebox.Core;

namespace Gamebox.Economy
{
    // Lives come back one by one with real time, up to the most. Rewards can go over it.
    public class Lives
    {
        [Serializable] class Data { public bool Started; public int Count; public long Since; } // Since = UTC ticks the next life counts from

        readonly SaveFile _save;
        readonly EconomyAsset _config;
        readonly Clock _clock;
        readonly Data _data;

        public Lives(SaveFile save, EconomyAsset config, Clock clock)
        {
            (_save, _config, _clock) = (save, config, clock);
            _data = save.Part<Data>("lives");
            if (_data.Started) return;
            (_data.Started, _data.Count) = (true, config.MaxLives);
            save.Changed();
        }

        TimeSpan PerLife => TimeSpan.FromMinutes(_config.MinutesPerLife);
        public int Max => _config.MaxLives;
        public int Count { get { Refill(); return _data.Count; } }
        public bool IsFull => Count >= Max;

        // Until the next life, zero when full.
        public TimeSpan Next => IsFull ? TimeSpan.Zero : new DateTime(_data.Since, DateTimeKind.Utc) + PerLife - _clock.UtcNow;

        public void Add(int count)
        {
            Refill();
            _data.Count += count;
            _save.Changed();
        }

        public bool TrySpend()
        {
            Refill();
            if (_data.Count <= 0) return false;
            if (_data.Count == Max) _data.Since = _clock.UtcNow.Ticks;
            _data.Count--;
            _save.Changed();
            return true;
        }

        void Refill()
        {
            if (_data.Count >= Max) return;
            long now = _clock.UtcNow.Ticks;
            if (_data.Since > now) _data.Since = now; // the phone's clock was set back
            long lives = (now - _data.Since) / PerLife.Ticks;
            if (lives == 0) return;
            _data.Count = (int)Math.Min(Max, _data.Count + lives);
            _data.Since += lives * PerLife.Ticks;
            _save.Changed();
        }
    }
}
