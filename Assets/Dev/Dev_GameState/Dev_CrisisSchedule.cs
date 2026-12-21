using System;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_CrisisSchedule
    {
        public Dev_CrisisSchedule(TimeSpan? startClockTime, double durationHours, double realSecondsPerGameHour,
            double waterSimulationSecondsPerGameHour = 1d)
        {
            StartClockTime = startClockTime;
            DurationHours = durationHours;
            RealSecondsPerGameHour = realSecondsPerGameHour;
            WaterSimulationSecondsPerGameHour = waterSimulationSecondsPerGameHour;
        }

        public TimeSpan? StartClockTime { get; }
        public double DurationHours { get; }
        public double RealSecondsPerGameHour { get; }
        public double WaterSimulationSecondsPerGameHour { get; }

        public bool TryValidate(out string error)
        {
            if (!StartClockTime.HasValue || StartClockTime < TimeSpan.Zero || StartClockTime >= TimeSpan.FromDays(1))
                error = "Crisis requires a start clock time within one day.";
            else if (!IsPositiveFinite(DurationHours))
                error = "Crisis duration in game hours must be finite and positive.";
            else if (!IsPositiveFinite(RealSecondsPerGameHour))
                error = "Real seconds per Crisis game hour must be finite and positive.";
            else if (!IsPositiveFinite(WaterSimulationSecondsPerGameHour))
                error = "Water simulation seconds per Crisis game hour must be finite and positive.";
            else
                error = null;

            return error == null;
        }

        internal static bool IsPositiveFinite(double value) => value > 0 && !double.IsInfinity(value);
    }

    public readonly struct Dev_CrisisTime
    {
        internal Dev_CrisisTime(TimeSpan startClockTime, double elapsedHours, double durationHours)
        {
            double clockHours = (startClockTime.TotalHours + elapsedHours % 24d) % 24d;
            ClockTime = TimeSpan.FromTicks((long)(clockHours * TimeSpan.TicksPerHour) % TimeSpan.TicksPerDay);
            ElapsedHours = elapsedHours;
            DurationHours = durationHours;
        }

        public TimeSpan ClockTime { get; }
        public double ElapsedHours { get; }
        public double DurationHours { get; }
    }

    public readonly struct Dev_CrisisTimeAdvance
    {
        internal Dev_CrisisTimeAdvance(Dev_CrisisTime previous, Dev_CrisisTime current, double waterSimulationSeconds)
        {
            Previous = previous;
            Current = current;
            WaterSimulationSeconds = waterSimulationSeconds;
        }

        public Dev_CrisisTime Previous { get; }
        public Dev_CrisisTime Current { get; }
        public double DeltaHours => Current.ElapsedHours - Previous.ElapsedHours;
        public double WaterSimulationSeconds { get; }
        public bool IsFinal => Current.ElapsedHours == Current.DurationHours;
    }
}
