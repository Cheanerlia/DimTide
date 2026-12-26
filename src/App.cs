using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace DimTide
{
    public static class App
    {
        private static EventWaitHandle showEvent;
        private static RegisteredWaitHandle showRegistration;

        [STAThread]
        public static int Main(string[] args)
        {
            StartupOptions options;
            string optionError;
            if (!StartupOptions.TryParse(args, out options, out optionError))
            {
                MessageBox.Show(optionError + "\n\n" + StartupOptions.Usage,
                    "息潮 · 参数错误", MessageBoxButton.OK, MessageBoxImage.Information);
                return 2;
            }
            if (options.Help)
            {
                MessageBox.Show(StartupOptions.Usage, "息潮 · 命令行",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return 0;
            }

            bool firstInstance;
            Mutex mutex = new Mutex(true, @"Local\DimTide.SingleInstance", out firstInstance);
            if (!firstInstance)
            {
                try
                {
                    EventWaitHandle existing = EventWaitHandle.OpenExisting(@"Local\DimTide.Show");
                    existing.Set();
                    existing.Close();
                }
                catch { }
                mutex.Close();
                return 0;
            }

            showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DimTide.Show");
            Application application = new Application();
            application.ShutdownMode = ShutdownMode.OnMainWindowClose;
            application.DispatcherUnhandledException += OnUnhandledException;

            MainWindow window = new MainWindow(options);
            showRegistration = ThreadPool.RegisterWaitForSingleObject(showEvent,
                delegate
                {
                    application.Dispatcher.BeginInvoke(new Action(window.ShowFromTray));
                }, null, -1, true);

            try
            {
                return application.Run(window);
            }
            finally
            {
                if (showRegistration != null)
                    showRegistration.Unregister(null);
                showEvent.Close();
                mutex.ReleaseMutex();
                mutex.Close();
            }
        }

        private static void OnUnhandledException(object sender,
            DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DimTide");
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "error.log"),
                    DateTime.Now.ToString("s") + Environment.NewLine + e.Exception + Environment.NewLine);
            }
            catch { }

            e.Handled = true;
            MessageBox.Show("息潮遇到了一个界面错误。请重新打开程序确认计时状态。\n\n" +
                e.Exception.Message, "息潮 · DimTide", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
