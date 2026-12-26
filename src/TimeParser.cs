using System;
using System.Globalization;

namespace DimTide
{
    public enum ScheduleKind
    {
        Duration = 0,
        Absolute = 1
    }

    public static class TimeParser
    {
        public static bool TryParseDuration(string text, out TimeSpan duration)
        {
            duration = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            text = text.Trim().ToLowerInvariant();
            string number = text;
            char unit = 'm';
            char last = text[text.Length - 1];
            if (last == 's' || last == 'm' || last == 'h' || last == 'd')
            {
                unit = last;
                number = text.Substring(0, text.Length - 1);
            }

            double value;
            if (!double.TryParse(number, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out value) || value <= 0)
                return false;

            try
            {
                if (unit == 's') duration = TimeSpan.FromSeconds(value);
                if (unit == 'm') duration = TimeSpan.FromMinutes(value);
                if (unit == 'h') duration = TimeSpan.FromHours(value);
                if (unit == 'd') duration = TimeSpan.FromDays(value);
            }
            catch (OverflowException)
            {
                return false;
            }

            return duration >= TimeSpan.FromSeconds(1) &&
                duration <= CountdownSession.MaximumDuration;
        }

        public static bool TryParseAbsolute(string text, DateTimeOffset now,
            out DateTimeOffset due)
        {
            due = DateTimeOffset.MinValue;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            text = text.Trim();
            bool tomorrow = false;
            if (text.StartsWith("明天", StringComparison.Ordinal))
            {
                tomorrow = true;
                text = text.Substring(2).Trim();
            }
            else if (text.StartsWith("tomorrow", StringComparison.OrdinalIgnoreCase))
            {
                tomorrow = true;
                text = text.Substring(8).Trim();
            }

            string[] clockFormats = { "H:m", "HH:mm", "H:m:s", "HH:mm:ss" };
            DateTime clock;
            if (DateTime.TryParseExact(text, clockFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out clock))
            {
                DateTimeOffset date = now.Date.AddDays(tomorrow ? 1 : 0);
                due = new DateTimeOffset(date.Year, date.Month, date.Day,
                    clock.Hour, clock.Minute, clock.Second, now.Offset);
                if (!tomorrow && due <= now)
                    due = due.AddDays(1);
            }
            else
            {
                string[] dateFormats = {
                    "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss",
                    "yyyy/MM/dd HH:mm", "yyyy/MM/dd HH:mm:ss",
                    "yyyy-MM-dd H:m", "yyyy/MM/dd H:m"
                };
                if (!DateTimeOffset.TryParseExact(text, dateFormats,
                    CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out due))
                    return false;
            }

            return due > now.AddSeconds(1) && due <= now.Add(CountdownSession.MaximumDuration);
        }
    }

    public static class MiniPlacement
    {
        public static void Clamp(double left, double top, double width, double height,
            double screenLeft, double screenTop, double screenWidth, double screenHeight,
            out double safeLeft, out double safeTop)
        {
            const double margin = 8;
            safeLeft = Math.Max(screenLeft + margin,
                Math.Min(left, screenLeft + screenWidth - width - margin));
            safeTop = Math.Max(screenTop + margin,
                Math.Min(top, screenTop + screenHeight - height - margin));
        }
    }
}
