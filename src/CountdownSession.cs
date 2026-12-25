using System;

namespace DimTide
{
    public enum PowerMode
    {
        Hibernate = 0,
        Shutdown = 1
    }

    /// <summary>
    /// Absolute-deadline countdown. It intentionally uses wall-clock time so the
    /// remaining time stays correct when the desktop is busy or wakes from sleep.
    /// This class contains no UI and never invokes a power command.
    /// </summary>
    public sealed class CountdownSession
    {
        public static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(7);

        public PowerMode Mode { get; private set; }
        public DateTimeOffset StartedAt { get; private set; }
        public DateTimeOffset DueAt { get; private set; }
        public TimeSpan Duration { get; private set; }

        public CountdownSession(PowerMode mode, TimeSpan duration, DateTimeOffset now)
        {
            ValidateDuration(duration);
            Mode = mode;
            StartedAt = now;
            Duration = duration;
            DueAt = now.Add(duration);
        }

        private CountdownSession(PowerMode mode, DateTimeOffset startedAt,
            DateTimeOffset dueAt, TimeSpan duration)
        {
            Mode = mode;
            StartedAt = startedAt;
            DueAt = dueAt;
            Duration = duration;
        }

        public static CountdownSession Restore(PowerMode mode, TimeSpan duration,
            DateTimeOffset dueAt)
        {
            ValidateDuration(duration);
            return new CountdownSession(mode, dueAt.Subtract(duration), dueAt, duration);
        }

        public TimeSpan Remaining(DateTimeOffset now)
        {
            TimeSpan remaining = DueAt.Subtract(now);
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        public double FractionRemaining(DateTimeOffset now)
        {
            if (Duration.TotalSeconds <= 0)
                return 0;

            double value = Remaining(now).TotalSeconds / Duration.TotalSeconds;
            return Math.Max(0, Math.Min(1, value));
        }

        public CountdownSession WithMode(PowerMode mode)
        {
            return new CountdownSession(mode, StartedAt, DueAt, Duration);
        }

        public CountdownSession WithAdjustment(TimeSpan adjustment, DateTimeOffset now)
        {
            DateTimeOffset newDue = DueAt.Add(adjustment);
            DateTimeOffset maximumDue = StartedAt.Add(MaximumDuration);
            if (newDue > maximumDue)
                newDue = maximumDue;

            DateTimeOffset minimumDue = now.AddSeconds(5);
            if (newDue < minimumDue && maximumDue >= minimumDue)
                newDue = minimumDue;

            return new CountdownSession(Mode, StartedAt, newDue,
                newDue.Subtract(StartedAt));
        }

        private static void ValidateDuration(TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero || duration > MaximumDuration)
                throw new ArgumentOutOfRangeException("duration",
                    "Countdown must be positive and no longer than seven days.");
        }
    }

    public static class TimeDisplay
    {
        public static string Remaining(TimeSpan value)
        {
            int totalSeconds = Math.Max(0, (int)Math.Ceiling(value.TotalSeconds));
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;

            return hours > 0
                ? string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds)
                : string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        public static string Duration(TimeSpan value)
        {
            int hours = (int)value.TotalHours;
            int minutes = value.Minutes;
            int seconds = value.Seconds;
            if (hours > 0)
                return string.Format("{0} 小时 {1} 分钟", hours, minutes);
            if (minutes > 0)
                return string.Format("{0} 分钟", minutes);
            return string.Format("{0} 秒", seconds);
        }

        public static string FriendlyDue(DateTimeOffset due)
        {
            DateTime local = due.LocalDateTime;
            string day;
            if (local.Date == DateTime.Today)
                day = "今天";
            else if (local.Date == DateTime.Today.AddDays(1))
                day = "明天";
            else
                day = local.ToString("M月d日");

            return day + " " + local.ToString("HH:mm");
        }
    }
}
