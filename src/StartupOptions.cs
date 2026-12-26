using System;

namespace DimTide
{
    public sealed class StartupOptions
    {
        public bool DryRun { get; set; }
        public bool Start { get; set; }
        public bool Mini { get; set; }
        public bool Help { get; set; }
        public bool HasMode { get; set; }
        public PowerMode Mode { get; set; }
        public bool HasDuration { get; set; }
        public TimeSpan Duration { get; set; }
        public string AbsoluteText { get; set; }
        public string Note { get; set; }

        public static bool TryParse(string[] args, out StartupOptions options, out string error)
        {
            options = new StartupOptions();
            error = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].ToLowerInvariant();
                if (arg == "--dry-run") options.DryRun = true;
                else if (arg == "--start") options.Start = true;
                else if (arg == "--mini") options.Mini = true;
                else if (arg == "--help" || arg == "-h") options.Help = true;
                else if (arg == "--hibernate")
                {
                    options.HasMode = true;
                    options.Mode = PowerMode.Hibernate;
                }
                else if (arg == "--shutdown")
                {
                    options.HasMode = true;
                    options.Mode = PowerMode.Shutdown;
                }
                else if (arg == "--in" || arg == "--at" || arg == "--note")
                {
                    if (i + 1 >= args.Length)
                    {
                        error = "参数缺少值：" + args[i];
                        return false;
                    }
                    string value = args[++i];
                    if (arg == "--in")
                    {
                        if (options.AbsoluteText != null)
                        {
                            error = "--in 与 --at 不能同时使用。";
                            return false;
                        }
                        TimeSpan duration;
                        if (!TimeParser.TryParseDuration(value, out duration))
                        {
                            error = "无效倒计时：" + value + "。示例：30s、45m、2h、1d。";
                            return false;
                        }
                        options.HasDuration = true;
                        options.Duration = duration;
                    }
                    else if (arg == "--at")
                    {
                        if (options.HasDuration)
                        {
                            error = "--in 与 --at 不能同时使用。";
                            return false;
                        }
                        DateTimeOffset ignored;
                        if (!TimeParser.TryParseAbsolute(value, DateTimeOffset.Now, out ignored))
                        {
                            error = "无效或已过期的时间：" + value;
                            return false;
                        }
                        options.AbsoluteText = value;
                    }
                    else
                    {
                        if (value.Length > 80)
                        {
                            error = "念想备注不能超过 80 个字符。";
                            return false;
                        }
                        options.Note = value;
                    }
                }
                else
                {
                    error = "未知参数：" + args[i];
                    return false;
                }
            }

            return true;
        }

        public static string Usage
        {
            get
            {
                return "息潮 · DimTide 命令行\n\n" +
                    "DimTide.exe --hibernate --in 45m --mini --start\n" +
                    "DimTide.exe --shutdown --at 23:30 --start\n" +
                    "DimTide.exe --in 10s --dry-run --start\n\n" +
                    "--hibernate / --shutdown  电源模式\n" +
                    "--in <时长>              支持 s、m、h、d\n" +
                    "--at <时间>              HH:mm、明天 HH:mm 或完整日期\n" +
                    "--note <文本>            一句念想\n" +
                    "--mini                   使用迷你潮汐窗口\n" +
                    "--start                  立即开始\n" +
                    "--dry-run                演示模式，绝不执行电源操作";
            }
        }
    }
}
