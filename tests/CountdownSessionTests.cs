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

        Console.WriteLine();
        if (failures == 0)
        {
            Console.WriteLine("全部 10 项测试通过；未执行任何电源命令。");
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
