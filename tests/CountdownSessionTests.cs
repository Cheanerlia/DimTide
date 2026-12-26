using System;
using DimTide;
using DimTide.Services;

internal static class CountdownSessionTests
{
    private static int failures;

    private static int Main()
    {
        Run("绝对截止时间", AbsoluteDeadline);
        Run("剩余时间向上取整", RemainingRoundsUp);
        Run("进度始终处于零到一", ProgressIsClamped);
        Run("顺延保持原开始时间", AdjustmentKeepsStart);
        Run("缩短时保留五秒取消窗口", AdjustmentKeepsCancelWindow);
        Run("顺延永不超过七天上限", AdjustmentNeverExceedsMaximum);
        Run("切换模式不改变截止时间", ModeSwitchKeepsDeadline);
        Run("持久化恢复保持截止时间", RestoreKeepsDeadline);
        Run("休眠使用系统休眠参数", HibernateArguments);
        Run("关机不强制结束应用", ShutdownArgumentsAreNotForced);
        Run("命令行时长格式解析", DurationFormatsParse);
        Run("到点时间自动跨午夜", AbsoluteTimeRollsForward);
        Run("明天到点解析", TomorrowParses);
        Run("完整日期到点解析", ExplicitDateParses);
        Run("无效与过期到点被拒绝", InvalidAbsoluteTimesAreRejected);
        Run("命令行迷你与念想参数", CliParsesFullOptions);
        Run("命令行到点与演示参数", CliParsesAbsoluteAndDryRun);
        Run("命令行拒绝冲突与无效参数", CliRejectsInvalidArguments);
        Run("迷你窗口恢复可见位置", MiniPlacementClampsToScreen);
        Run("迷你窗口支持负坐标显示器", MiniPlacementSupportsMultipleMonitors);
        Run("日历选择组合具体日期与时间", CalendarSelectionCombinesDateAndTime);
        Run("日历选择检查时分输入", CalendarSelectionValidatesClockInput);
        Run("日历选择解释今天时间已过", CalendarSelectionExplainsPastTime);
        Run("日历选择限制未来七天", CalendarSelectionEnforcesSevenDays);

        Console.WriteLine();
        if (failures == 0)
        {
            Console.WriteLine("全部 24 项测试通过；未执行任何电源命令。");
            return 0;
        }

        Console.Error.WriteLine(failures + " 项测试失败；未执行任何电源命令。");
        return 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            Console.WriteLine("[PASS] " + name);
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine("[FAIL] " + name + " — " + ex.Message);
        }
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual))
            throw new Exception("期望 " + expected + "，实际 " + actual);
    }

    private static void AbsoluteDeadline()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 25, 23, 0, 0, TimeSpan.FromHours(8));
        CountdownSession session = new CountdownSession(PowerMode.Hibernate,
            TimeSpan.FromMinutes(30), now);
        Equal(now.AddMinutes(30), session.DueAt);
        Equal(TimeSpan.FromMinutes(20), session.Remaining(now.AddMinutes(10)));
        Equal(TimeSpan.Zero, session.Remaining(now.AddMinutes(31)));
    }

    private static void RemainingRoundsUp()
    {
        Equal("01:00", TimeDisplay.Remaining(TimeSpan.FromSeconds(59.1)));
        Equal("00:01", TimeDisplay.Remaining(TimeSpan.FromSeconds(0.2)));
        Equal("01:00:00", TimeDisplay.Remaining(TimeSpan.FromHours(1)));
        Equal("00:00", TimeDisplay.Remaining(TimeSpan.FromSeconds(-1)));
    }

    private static void ProgressIsClamped()
    {
        DateTimeOffset now = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        CountdownSession session = new CountdownSession(PowerMode.Shutdown,
            TimeSpan.FromMinutes(10), now);
        Equal(0.5, session.FractionRemaining(now.AddMinutes(5)));
        Equal(0.0, session.FractionRemaining(now.AddHours(1)));
        Equal(1.0, session.FractionRemaining(now.AddMinutes(-1)));
    }

    private static void AdjustmentKeepsStart()
    {
        DateTimeOffset now = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        CountdownSession original = new CountdownSession(PowerMode.Hibernate,
            TimeSpan.FromMinutes(30), now);
        CountdownSession adjusted = original.WithAdjustment(TimeSpan.FromMinutes(5),
            now.AddMinutes(2));
        Equal(original.StartedAt, adjusted.StartedAt);
        Equal(original.DueAt.AddMinutes(5), adjusted.DueAt);
        Equal(TimeSpan.FromMinutes(35), adjusted.Duration);
    }

    private static void AdjustmentKeepsCancelWindow()
    {
        DateTimeOffset now = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        CountdownSession session = new CountdownSession(PowerMode.Shutdown,
            TimeSpan.FromMinutes(30), now).WithAdjustment(TimeSpan.FromHours(-2),
                now.AddMinutes(10));
        Equal(now.AddMinutes(10).AddSeconds(5), session.DueAt);
    }

    private static void AdjustmentNeverExceedsMaximum()
    {
        DateTimeOffset now = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        CountdownSession original = new CountdownSession(PowerMode.Hibernate,
            CountdownSession.MaximumDuration, now);
        CountdownSession adjusted = original.WithAdjustment(TimeSpan.FromMinutes(5),
            now.AddDays(7).AddSeconds(-2));
        Equal(CountdownSession.MaximumDuration, adjusted.Duration);
        Equal(original.DueAt, adjusted.DueAt);
    }

    private static void ModeSwitchKeepsDeadline()
    {
        DateTimeOffset now = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        CountdownSession session = new CountdownSession(PowerMode.Hibernate,
            TimeSpan.FromMinutes(30), now);
        CountdownSession changed = session.WithMode(PowerMode.Shutdown);
        Equal(PowerMode.Shutdown, changed.Mode);
        Equal(session.DueAt, changed.DueAt);
    }

    private static void RestoreKeepsDeadline()
    {
        DateTimeOffset due = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero).AddHours(2);
        CountdownSession restored = CountdownSession.Restore(PowerMode.Hibernate,
            TimeSpan.FromMinutes(30), due);
        Equal(due, restored.DueAt);
        Equal(due.AddMinutes(-30), restored.StartedAt);
    }

    private static void DurationFormatsParse()
    {
        TimeSpan value;
        Equal(true, TimeParser.TryParseDuration("45m", out value));
        Equal(TimeSpan.FromMinutes(45), value);
        Equal(true, TimeParser.TryParseDuration("30s", out value));
        Equal(TimeSpan.FromSeconds(30), value);
        Equal(true, TimeParser.TryParseDuration("1.5h", out value));
        Equal(TimeSpan.FromHours(1.5), value);
        Equal(false, TimeParser.TryParseDuration("0m", out value));
        Equal(false, TimeParser.TryParseDuration("8d", out value));
    }

    private static void AbsoluteTimeRollsForward()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 25, 23, 0, 0, TimeSpan.FromHours(8));
        DateTimeOffset due;
        Equal(true, TimeParser.TryParseAbsolute("23:30", now, out due));
        Equal(new DateTimeOffset(2026, 12, 25, 23, 30, 0, now.Offset), due);
        Equal(true, TimeParser.TryParseAbsolute("22:00", now, out due));
        Equal(new DateTimeOffset(2026, 12, 26, 22, 0, 0, now.Offset), due);
    }

    private static void TomorrowParses()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 25, 23, 0, 0, TimeSpan.FromHours(8));
        DateTimeOffset due;
        Equal(true, TimeParser.TryParseAbsolute("明天 07:00", now, out due));
        Equal(new DateTimeOffset(2026, 12, 26, 7, 0, 0, now.Offset), due);
    }

    private static void ExplicitDateParses()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 25, 23, 0, 0, TimeSpan.Zero);
        DateTimeOffset due;
        Equal(true, TimeParser.TryParseAbsolute("2026-12-31 23:59", now, out due));
        Equal(new DateTime(2026, 12, 31, 23, 59, 0), due.DateTime);
    }

    private static void InvalidAbsoluteTimesAreRejected()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 25, 23, 0, 0, TimeSpan.Zero);
        DateTimeOffset due;
        Equal(false, TimeParser.TryParseAbsolute("2020-01-01 00:00", now, out due));
        Equal(false, TimeParser.TryParseAbsolute("2027-02-01 00:00", now, out due));
        Equal(false, TimeParser.TryParseAbsolute("not a time", now, out due));
    }

    private static void CliParsesFullOptions()
    {
        StartupOptions options;
        string error;
        bool parsed = StartupOptions.TryParse(new string[] {
            "--shutdown", "--in", "45m", "--mini", "--start", "--note", "rest", "--dry-run"
        }, out options, out error);
        Equal(true, parsed);
        Equal(PowerMode.Shutdown, options.Mode);
        Equal(TimeSpan.FromMinutes(45), options.Duration);
        Equal(true, options.Mini);
        Equal(true, options.Start);
        Equal(true, options.DryRun);
        Equal("rest", options.Note);
    }

    private static void CliParsesAbsoluteAndDryRun()
    {
        StartupOptions options;
        string error;
        Equal(true, StartupOptions.TryParse(new string[] {
            "--hibernate", "--at", "23:30", "--dry-run"
        }, out options, out error));
        Equal("23:30", options.AbsoluteText);
        Equal(true, options.DryRun);
        Equal(false, options.HasDuration);
    }

    private static void CliRejectsInvalidArguments()
    {
        StartupOptions options;
        string error;
        Equal(false, StartupOptions.TryParse(new string[] {
            "--in", "45m", "--at", "23:30"
        }, out options, out error));
        Equal(false, StartupOptions.TryParse(new string[] { "--unknown" }, out options, out error));
        Equal(false, StartupOptions.TryParse(new string[] { "--in" }, out options, out error));
        Equal(false, StartupOptions.TryParse(new string[] {
            "--note", new string('x', 81)
        }, out options, out error));
    }

    private static void MiniPlacementClampsToScreen()
    {
        double left, top;
        MiniPlacement.Clamp(9999, -50, 244, 76, 0, 0, 1920, 1080, out left, out top);
        Equal(1668.0, left);
        Equal(8.0, top);
    }

    private static void MiniPlacementSupportsMultipleMonitors()
    {
        double left, top;
        MiniPlacement.Clamp(-5000, 5000, 244, 76, -1280, 0, 1280, 1024, out left, out top);
        Equal(-1272.0, left);
        Equal(940.0, top);
    }

    private static void CalendarSelectionCombinesDateAndTime()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.FromHours(8));
        DateTimeOffset due;
        string error;
        Equal(true, AbsoluteSelection.TryCreate(new DateTime(2026, 12, 31),
            "23", "59", now, out due, out error));
        Equal(new DateTimeOffset(2026, 12, 31, 23, 59, 0, now.Offset), due);
        Equal("", error);
    }

    private static void CalendarSelectionValidatesClockInput()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset due;
        string error;
        Equal(false, AbsoluteSelection.TryCreate(now.Date, "24", "00", now, out due, out error));
        Equal(false, AbsoluteSelection.TryCreate(now.Date, "12", "xx", now, out due, out error));
        Equal(false, AbsoluteSelection.TryCreate(null, "12", "00", now, out due, out error));
    }

    private static void CalendarSelectionExplainsPastTime()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset due;
        string error;
        Equal(false, AbsoluteSelection.TryCreate(now.Date, "09", "59", now, out due, out error));
        if (!error.Contains("明天")) throw new Exception("过去时间提示应引导用户选择明天");
    }

    private static void CalendarSelectionEnforcesSevenDays()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset due;
        string error;
        Equal(true, AbsoluteSelection.TryCreate(now.Date.AddDays(7),
            "10", "00", now, out due, out error));
        Equal(false, AbsoluteSelection.TryCreate(now.Date.AddDays(8),
            "10", "00", now, out due, out error));
    }

    private static void HibernateArguments()
    {
        Equal("/h", PowerService.GetArguments(PowerMode.Hibernate));
    }

    private static void ShutdownArgumentsAreNotForced()
    {
        string arguments = PowerService.GetArguments(PowerMode.Shutdown);
        Equal("/s /t 0", arguments);
        if (arguments.Contains("/f"))
            throw new Exception("关机命令不得包含 /f");
    }
}
