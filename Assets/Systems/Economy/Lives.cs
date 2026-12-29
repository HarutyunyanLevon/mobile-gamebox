using System;
using Gamebox.Core;
using Gamebox.Plain;

namespace Gamebox.Economy
{
    // Lives come back one by one with real time, up to the most. Rewards can go over it.
    public class Lives
    {
        readonly Refill _refill;

        public event Action Changed;

        public Lives(SaveFile save, EconomyAsset config, Clock clock) =>
            _refill = new Refill(save.Part<RefillData>("lives"), config.MaxLives, TimeSpan.FromMinutes(config.MinutesPerLife), () => clock.UtcNow, () => { save.ChangedUrgently(); Changed?.Invoke(); });

        public int Max => _refill.Max;
        public int Count => _refill.Count;
        public bool IsFull => _refill.IsFull;
        public TimeSpan Next => _refill.Next;
        public void Add(int count) => _refill.Add(count);
        public bool TrySpend() => _refill.TrySpend();
    }
}
