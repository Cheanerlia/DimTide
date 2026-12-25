using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace DimTide.Services
{
    /// <summary>Only this class is allowed to start a system power command.</summary>
    public sealed class PowerService
    {
        private readonly bool dryRun;

        public PowerService(bool dryRun)
        {
            this.dryRun = dryRun;
        }

        public bool IsDryRun { get { return dryRun; } }

        public static string GetArguments(PowerMode mode)
        {
            // Deliberately no /f: applications get a chance to save their work.
            return mode == PowerMode.Hibernate ? "/h" : "/s /t 0";
        }

        public void ExecuteAsync(PowerMode mode, Action<bool, string> completed)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool success;
                string message;

                if (dryRun)
                {
                    Thread.Sleep(500);
                    success = true;
                    message = "演示模式：未执行电源操作";
                }
                else
                {
                    Execute(mode, out success, out message);
                }

                completed(success, message);
            });
        }

        private static void Execute(PowerMode mode, out bool success, out string message)
        {
            try
            {
                string shutdownPath = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
                ProcessStartInfo start = new ProcessStartInfo(shutdownPath, GetArguments(mode));
                start.UseShellExecute = false;
                start.CreateNoWindow = true;
                start.WorkingDirectory = Environment.SystemDirectory;
                start.RedirectStandardOutput = true;
                start.RedirectStandardError = true;

                using (Process process = Process.Start(start))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    success = process.ExitCode == 0;
                    message = success ? "电源请求已发送" : (error + " " + output).Trim();
                    if (!success && string.IsNullOrWhiteSpace(message))
                        message = "shutdown.exe 返回代码 " + process.ExitCode;
                }
            }
            catch (Exception ex)
            {
                success = false;
                message = ex.Message;
            }

            if (!success && mode == PowerMode.Hibernate)
            {
                message += Environment.NewLine + Environment.NewLine +
                    "请确认系统已启用休眠。可在管理员终端运行：powercfg /hibernate on";
            }
        }
    }
}
