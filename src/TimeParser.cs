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

    public static class AbsoluteSelection
    {
        public static bool TryCreate(DateTime? date, string hourText, string minuteText,
            DateTimeOffset now, out DateTimeOffset due, out string error)
        {
            due = DateTimeOffset.MinValue;
            error = "";
            if (!date.HasValue)
            {
                error = "请选择一个日期";
                return false;
            }

            int hour, minute;
            if (!int.TryParse(hourText, out hour) || !int.TryParse(minuteText, out minute) ||
                hour < 0 || hour > 23 || minute < 0 || minute > 59)
            {
                error = "请输入 0–23 时、0–59 分";
                return false;
            }

            DateTime day = date.Value.Date;
            if (day < now.Date)
            {
                error = "这个日期已经过去，请选择今天或之后的日期";
                return false;
            }
            if (day > now.Date.AddDays(7))
            {
                error = "最多可设置未来 7 天内的时间";
                return false;
            }

            due = new DateTimeOffset(day.Year, day.Month, day.Day,
                hour, minute, 0, now.Offset);
            if (due <= now.AddSeconds(1))
            {
                error = day == now.Date
                    ? "今天这个时间已过，可选择明天或调整时分"
                    : "请选择未来时间";
                due = DateTimeOffset.MinValue;
                return false;
            }
            if (due > now.Add(CountdownSession.MaximumDuration))
            {
                error = "最多可设置未来 7 天内的时间";
                due = DateTimeOffset.MinValue;
                return false;
            }
            return true;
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
