using System;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>
    /// The time every timer and daily reset runs on. It never goes back: when the device clock does, the difference is
    /// kept as an offset and the time runs on from the latest moment seen, so nothing is given twice and no timer freezes.
    /// </summary>
    public class MetaClock
    {
        public const int DaySeconds = 86400;

        private static readonly DateTime Epoch = new DateTime(2020, 1, 1);

        private readonly SaveService _save;
        private readonly Func<long> _device;

        public MetaClock(SaveService save, Func<long> deviceUnixTime)
        {
            _save = save;
            _device = deviceUnixTime;
        }

        /// <summary>Unix seconds. The memory of the latest moment is written with the next save.</summary>
        public long Now
        {
            get
            {
                var data = _save.Data;
                long now = _device() + data.clockOffset;
                if (now < data.clockMax)
                {
                    data.clockOffset += data.clockMax - now;
                    now = data.clockMax;
                }

                data.clockMax = now;
                return now;
            }
        }

        /// <summary>The number of the local day; it changes at local midnight.</summary>
        public int Today => (int)(LocalNow.Date - Epoch).TotalDays;

        public int SecondsToMidnight => DaySeconds - (int)LocalNow.TimeOfDay.TotalSeconds;

        private DateTime LocalNow => DateTimeOffset.FromUnixTimeSeconds(Now).LocalDateTime;
    }
}
