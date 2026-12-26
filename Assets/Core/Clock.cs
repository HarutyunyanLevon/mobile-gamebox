using System;

namespace Gamebox.Core
{
    // The only source of real time, so that tests and cheats can move it.
    public class Clock
    {
        readonly Func<DateTime> _utcNow;

        public Clock() : this(() => DateTime.UtcNow) { }
        public Clock(Func<DateTime> utcNow) => _utcNow = utcNow;

        public TimeSpan Shift { get; set; }
        public DateTime UtcNow => _utcNow() + Shift;
        public int Today => (int)(UtcNow.ToLocalTime().Date - DateTime.UnixEpoch).TotalDays; // the player's own day
    }
}
