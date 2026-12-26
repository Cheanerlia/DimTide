using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using DimTide.Controls;
using DimTide.Services;
using WF = System.Windows.Forms;

namespace DimTide
{
    public sealed class MainWindow : Window
    {
        private readonly StateStore store = new StateStore();
        private readonly PowerService powerService;
        private readonly DispatcherTimer timer;
        private readonly StartupOptions startupOptions;

        private CountdownSession session;
        private PowerMode selectedMode = PowerMode.Hibernate;
        private ScheduleKind scheduleKind = ScheduleKind.Duration;
        private TimeSpan selectedDuration = TimeSpan.FromMinutes(30);
        private string selectedNote = "";
        private bool commandSent;
        private bool warningShown;
        private bool isPinned;
        private bool exiting;
        private bool trayHintShown;
        private bool inputUpdateInProgress;
        private bool isMiniMode;
        private bool restoredMini;
        private bool hasMiniPosition;
        private double miniLeft;
        private double miniTop;
        private int lastTraySecond = -1;

        private Grid titleBar;
        private CountdownRing tideRing;
        private TextBlock headlineText;
        private TextBlock subtitleText;
        private TextBlock timeCaption;
        private TextBlock timeText;
        private TextBlock dueText;
        private TextBlock statusText;
        private TextBlock warningText;
        private TextBlock modeHint;
        private TextBlock scheduleHint;
        private Border dryRunBadge;
        private Border warningBanner;
        private StackPanel setupPanel;
        private UniformGrid presetPanel;
        private Grid durationInputs;
        private Button hibernateButton;
        private Button shutdownButton;
        private Button durationModeButton;
        private Button absoluteModeButton;
        private Button actionButton;
        private Button adjustButton;
        private Button pinButton;
        private Button miniButton;
        private TextBox hoursInput;
        private TextBox minutesInput;
        private TextBox secondsInput;
        private string absoluteText = "";
        private StackPanel absoluteEditor;
        private DatePicker absoluteDatePicker;
        private TextBox absoluteHourInput;
        private TextBox absoluteMinuteInput;
        private Button todayButton;
        private Button tomorrowButton;
        private TextBox noteInput;

        private MiniWindow miniWindow;
        private WF.NotifyIcon trayIcon;
        private WF.ToolStripMenuItem cancelMenuItem;
        private WF.ToolStripMenuItem miniMenuItem;
        private System.Drawing.Icon trayDrawingIcon;

        public MainWindow(StartupOptions options)
        {
            startupOptions = options;
            Width = 450;
            Height = 850;
            Title = "息潮 · DimTide";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Foreground = new SolidColorBrush(Color.FromRgb(232, 239, 237));
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            SnapsToDevicePixels = true;
            AutomationProperties.SetAutomationId(this, "MainWindow");

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "DimTide.MainWindow.xaml"))
            {
                if (stream == null)
                    throw new InvalidOperationException("Missing embedded interface resource.");
                Content = XamlReader.Load(stream);
            }

            BindControls();
            powerService = new PowerService(options.DryRun);
            dryRunBadge.Visibility = options.DryRun ? Visibility.Visible : Visibility.Collapsed;
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(200);
            timer.Tick += TimerTick;

            WireEvents();
            InitializeMiniWindow();
            InitializeTray();
            RestoreState();
            ApplyStartupOptions();
            UpdateInterface();

            Loaded += delegate
            {
                if (startupOptions.Start)
                    StartSession();
                if (startupOptions.Mini || restoredMini)
                    EnterMiniMode();
            };
        }

        private T Find<T>(string name) where T : class
        {
            T control = ((FrameworkElement)Content).FindName(name) as T;
            if (control == null)
                throw new InvalidOperationException("Missing control: " + name);
            return control;
        }

        private void BindControls()
        {
            titleBar = Find<Grid>("TitleBar");
            tideRing = Find<CountdownRing>("TideRing");
            headlineText = Find<TextBlock>("HeadlineText");
            subtitleText = Find<TextBlock>("SubtitleText");
            timeCaption = Find<TextBlock>("TimeCaption");
            timeText = Find<TextBlock>("TimeText");
            dueText = Find<TextBlock>("DueText");
            statusText = Find<TextBlock>("StatusText");
            warningText = Find<TextBlock>("WarningText");
            modeHint = Find<TextBlock>("ModeHint");
            scheduleHint = Find<TextBlock>("ScheduleHint");
            warningBanner = Find<Border>("WarningBanner");
            dryRunBadge = Find<Border>("DryRunBadge");
            setupPanel = Find<StackPanel>("SetupPanel");
            presetPanel = Find<UniformGrid>("PresetPanel");
            durationInputs = Find<Grid>("DurationInputs");
            hibernateButton = Find<Button>("HibernateButton");
            shutdownButton = Find<Button>("ShutdownButton");
            durationModeButton = Find<Button>("DurationModeButton");
            absoluteModeButton = Find<Button>("AbsoluteModeButton");
            actionButton = Find<Button>("ActionButton");
            adjustButton = Find<Button>("AdjustButton");
            pinButton = Find<Button>("PinButton");
            miniButton = Find<Button>("MiniButton");
            hoursInput = Find<TextBox>("HoursInput");
            minutesInput = Find<TextBox>("MinutesInput");
            secondsInput = Find<TextBox>("SecondsInput");
            absoluteEditor = Find<StackPanel>("AbsoluteEditor");
            absoluteDatePicker = Find<DatePicker>("AbsoluteDatePicker");
            absoluteHourInput = Find<TextBox>("AbsoluteHourInput");
            absoluteMinuteInput = Find<TextBox>("AbsoluteMinuteInput");
            todayButton = Find<Button>("TodayButton");
            tomorrowButton = Find<Button>("TomorrowButton");
            noteInput = Find<TextBox>("NoteInput");
            hoursInput.MaxLength = 3;
        }

        private void WireEvents()
        {
            titleBar.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                    DragMove();
            };
            Find<Button>("MinimizeButton").Click += delegate { WindowState = WindowState.Minimized; };
            Find<Button>("CloseButton").Click += delegate { Close(); };
            miniButton.Click += delegate { EnterMiniMode(); };
            pinButton.Click += delegate
            {
                isPinned = !isPinned;
                Topmost = isPinned || warningShown;
                UpdatePinVisual();
            };

            hibernateButton.Click += delegate { SetMode(PowerMode.Hibernate); };
            shutdownButton.Click += delegate { SetMode(PowerMode.Shutdown); };
            durationModeButton.Click += delegate { SetScheduleKind(ScheduleKind.Duration); };
            absoluteModeButton.Click += delegate { SetScheduleKind(ScheduleKind.Absolute); };
            actionButton.Click += delegate
            {
                if (session != null) CancelSession();
                else StartSession();
            };
            adjustButton.Click += delegate { AdjustTime(TimeSpan.FromMinutes(5)); };
            tideRing.MouseWheel += TideRingMouseWheel;
            tideRing.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) EnterMiniMode();
            };

            BindPreset("Preset15", TimeSpan.FromMinutes(15));
            BindPreset("Preset30", TimeSpan.FromMinutes(30));
            BindPreset("Preset60", TimeSpan.FromHours(1));
            BindPreset("Preset120", TimeSpan.FromHours(2));
            hoursInput.TextChanged += DurationInputChanged;
            minutesInput.TextChanged += DurationInputChanged;
            secondsInput.TextChanged += DurationInputChanged;
            absoluteDatePicker.SelectedDateChanged += AbsoluteEditorChanged;
            absoluteDatePicker.LostFocus += AbsoluteEditorChanged;
            absoluteHourInput.TextChanged += AbsoluteEditorChanged;
            absoluteMinuteInput.TextChanged += AbsoluteEditorChanged;
            todayButton.Click += delegate { SelectAbsoluteDay(DateTime.Today); };
            tomorrowButton.Click += delegate { SelectAbsoluteDay(DateTime.Today.AddDays(1)); };
            noteInput.TextChanged += NoteInputChanged;
            noteInput.LostFocus += delegate
            {
                selectedNote = noteInput.Text.Trim();
                SaveState(session == null);
            };
            PreviewKeyDown += OnPreviewKeyDown;
        }

        private void BindPreset(string name, TimeSpan duration)
        {
            Find<Button>(name).Click += delegate
            {
                selectedDuration = duration;
                SetDurationFields(duration);
                UpdateIdleDisplay();
            };
        }

        private void InitializeMiniWindow()
        {
            miniWindow = new MiniWindow();
            miniWindow.ExpandRequested += delegate { ExitMiniMode(); };
            miniWindow.CancelRequested += delegate
            {
                if (session != null) CancelSession();
                else ExitMiniMode();
            };
            miniWindow.AdjustRequested += delegate { AdjustTime(TimeSpan.FromMinutes(5)); };
            miniWindow.PositionChanged += delegate { SaveMiniPosition(); };
            miniWindow.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    if (session != null) CancelSession();
                    else ExitMiniMode();
                    e.Handled = true;
                }
            };
        }

        private void RestoreState()
        {
            AppState state = store.Load();
            if (state.Mode == (int)PowerMode.Shutdown)
                selectedMode = PowerMode.Shutdown;
            if (state.ScheduleKind == (int)ScheduleKind.Absolute)
                scheduleKind = ScheduleKind.Absolute;
            selectedNote = state.Note ?? "";
            if (selectedNote.Length > 80)
                selectedNote = selectedNote.Substring(0, 80);

            if (state.DurationTicks > 0)
            {
                try
                {
                    TimeSpan savedDuration = TimeSpan.FromTicks(state.DurationTicks);
                    if (savedDuration <= CountdownSession.MaximumDuration)
                        selectedDuration = savedDuration;
                }
                catch { }
            }

            SetDurationFields(selectedDuration);
            SetAbsoluteText(string.IsNullOrWhiteSpace(state.AbsoluteText)
                ? DateTimeOffset.Now.AddMinutes(30).ToString("HH:mm")
                : state.AbsoluteText);
            noteInput.Text = selectedNote;
            restoredMini = state.MiniMode;
            hasMiniPosition = state.HasMiniPosition &&
                !double.IsNaN(state.MiniLeft) && !double.IsNaN(state.MiniTop) &&
                !double.IsInfinity(state.MiniLeft) && !double.IsInfinity(state.MiniTop);
            miniLeft = state.MiniLeft;
            miniTop = state.MiniTop;

            if (state.DueUtcTicks <= 0 || state.DurationTicks <= 0)
                return;
            try
            {
                DateTimeOffset due = new DateTimeOffset(state.DueUtcTicks, TimeSpan.Zero);
                TimeSpan duration = TimeSpan.FromTicks(state.DurationTicks);
                CountdownSession restored = CountdownSession.Restore(selectedMode, duration, due);
                if (restored.Remaining(DateTimeOffset.Now) > TimeSpan.FromSeconds(1))
                {
                    session = restored;
                    timer.Start();
                    statusText.Text = "已恢复上次未完成的计时";
                }
                else
                {
                    statusText.Text = "上次计时已过期，未补执行电源操作";
                    SaveState(true);
                }
            }
            catch
            {
                SaveState(true);
            }
        }

        private void ApplyStartupOptions()
        {
            if (startupOptions.HasMode)
                selectedMode = startupOptions.Mode;
            if (startupOptions.HasDuration)
            {
                scheduleKind = ScheduleKind.Duration;
                selectedDuration = startupOptions.Duration;
                SetDurationFields(selectedDuration);
            }
            if (startupOptions.AbsoluteText != null)
            {
                scheduleKind = ScheduleKind.Absolute;
                SetAbsoluteText(startupOptions.AbsoluteText);
            }
            if (startupOptions.Note != null)
            {
                selectedNote = startupOptions.Note;
                noteInput.Text = selectedNote;
            }
        }

        private void StartSession()
        {
            DateTimeOffset now = DateTimeOffset.Now;
            TimeSpan duration;
            if (scheduleKind == ScheduleKind.Duration)
            {
                if (!TryReadDuration(out duration))
                {
                    MessageBox.Show(this, "请输入有效时长：分钟和秒为 0–59，总时长不超过 7 天。",
                        "息潮 · 时间设定", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            else
            {
                DateTimeOffset due;
                string error;
                if (!TryReadAbsolute(out due, out error))
                {
                    MessageBox.Show(this, error, "息潮 · 到点设定",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                duration = due.Subtract(now);
            }

            selectedDuration = duration;
            selectedNote = noteInput.Text.Trim();
            session = new CountdownSession(selectedMode, duration, now);
            commandSent = false;
            warningShown = false;
            lastTraySecond = -1;
            SaveState(false);
            timer.Start();
            UpdateInterface();
        }

        private void CancelSession()
        {
            if (commandSent) return;
            timer.Stop();
            session = null;
            warningShown = false;
            DismissWarning();
            SaveState(true);
            UpdateInterface();
            statusText.Text = "计时已取消 · 一切都还来得及";
        }

        private void SetMode(PowerMode mode)
        {
            if (commandSent) return;
            selectedMode = mode;
            if (session != null)
            {
                session = session.WithMode(mode);
                SaveState(false);
            }
            else SaveState(true);
            UpdateInterface();
        }

        private void SetScheduleKind(ScheduleKind kind)
        {
            if (session != null || commandSent) return;
            scheduleKind = kind;
            if (kind == ScheduleKind.Absolute) RefreshAbsoluteDateLimits();
            SaveState(true);
            UpdateInterface();
        }

        private void AdjustTime(TimeSpan adjustment)
        {
            if (commandSent) return;
            if (session != null)
            {
                session = session.WithAdjustment(adjustment, DateTimeOffset.Now);
                warningShown = warningShown && session.Remaining(DateTimeOffset.Now).TotalSeconds <= 60;
                if (!warningShown) DismissWarning();
                SaveState(false);
                UpdateInterface();
                return;
            }

            if (scheduleKind == ScheduleKind.Absolute)
            {
                DateTimeOffset due;
                string error;
                if (TryReadAbsolute(out due, out error))
                {
                    due = due.Add(adjustment);
                    DateTimeOffset minimum = DateTimeOffset.Now.AddMinutes(1);
                    DateTimeOffset maximum = DateTimeOffset.Now.Add(CountdownSession.MaximumDuration);
                    if (due < minimum) due = minimum;
                    if (due > maximum) due = maximum;
                    SetAbsoluteFields(due);
                }
            }
            else
            {
                long minimum = TimeSpan.FromMinutes(1).Ticks;
                long maximum = CountdownSession.MaximumDuration.Ticks;
                long ticks = Math.Max(minimum, Math.Min(maximum,
                    selectedDuration.Add(adjustment).Ticks));
                selectedDuration = TimeSpan.FromTicks(ticks);
                SetDurationFields(selectedDuration);
            }
            UpdateIdleDisplay();
        }

        private void TideRingMouseWheel(object sender, MouseWheelEventArgs e)
        {
            TimeSpan step = TimeSpan.FromMinutes(Keyboard.IsKeyDown(Key.LeftShift) ||
                Keyboard.IsKeyDown(Key.RightShift) ? 1 : 5);
            AdjustTime(e.Delta > 0 ? step : step.Negate());
            e.Handled = true;
        }

        private void DurationInputChanged(object sender, TextChangedEventArgs e)
        {
            if (inputUpdateInProgress || session != null) return;
            TimeSpan duration;
            if (TryReadDuration(out duration))
            {
                selectedDuration = duration;
                UpdateIdleDisplay();
            }
        }

        private void SetAbsoluteText(string text)
        {
            DateTimeOffset due;
            if (!TimeParser.TryParseAbsolute(text, DateTimeOffset.Now, out due))
                due = DateTimeOffset.Now.AddMinutes(30);
            SetAbsoluteFields(due);
        }

        private void SetAbsoluteFields(DateTimeOffset due)
        {
            inputUpdateInProgress = true;
            RefreshAbsoluteDateLimits();
            DateTime local = due.LocalDateTime;
            absoluteDatePicker.SelectedDate = local.Date;
            absoluteHourInput.Text = local.Hour.ToString("00");
            absoluteMinuteInput.Text = local.Minute.ToString("00");
            absoluteText = local.ToString("yyyy-MM-dd HH:mm");
            inputUpdateInProgress = false;
        }

        private void RefreshAbsoluteDateLimits()
        {
            absoluteDatePicker.DisplayDateStart = DateTime.Today;
            absoluteDatePicker.DisplayDateEnd = DateTime.Today.AddDays(7);
        }

        private void SelectAbsoluteDay(DateTime day)
        {
            RefreshAbsoluteDateLimits();
            absoluteDatePicker.SelectedDate = day;
            AbsoluteEditorChanged(this, new RoutedEventArgs());
        }

        private void AbsoluteEditorChanged(object sender, RoutedEventArgs e)
        {
            if (inputUpdateInProgress || session != null) return;
            DateTimeOffset due;
            string error;
            absoluteText = TryReadAbsolute(out due, out error)
                ? due.LocalDateTime.ToString("yyyy-MM-dd HH:mm") : "";
            UpdateIdleDisplay();
        }

        private bool TryReadAbsolute(out DateTimeOffset due, out string error)
        {
            return AbsoluteSelection.TryCreate(absoluteDatePicker.SelectedDate,
                absoluteHourInput.Text, absoluteMinuteInput.Text,
                DateTimeOffset.Now, out due, out error);
        }

        private void NoteInputChanged(object sender, TextChangedEventArgs e)
        {
            selectedNote = noteInput.Text;
            if (session == null)
                subtitleText.Text = string.IsNullOrWhiteSpace(selectedNote)
                    ? "定下终点，其余交给息潮。" : selectedNote;
        }

        private bool TryReadDuration(out TimeSpan duration)
        {
            duration = TimeSpan.Zero;
            int hours, minutes, seconds;
            if (!int.TryParse(hoursInput.Text, out hours) ||
                !int.TryParse(minutesInput.Text, out minutes) ||
                !int.TryParse(secondsInput.Text, out seconds))
                return false;
            if (hours < 0 || minutes < 0 || minutes > 59 || seconds < 0 || seconds > 59)
                return false;
            try { duration = new TimeSpan(hours, minutes, seconds); }
            catch { return false; }
            return duration > TimeSpan.Zero && duration <= CountdownSession.MaximumDuration;
        }

        private void SetDurationFields(TimeSpan duration)
        {
            inputUpdateInProgress = true;
            hoursInput.Text = ((int)duration.TotalHours).ToString();
            minutesInput.Text = duration.Minutes.ToString("00");
            secondsInput.Text = duration.Seconds.ToString("00");
            inputUpdateInProgress = false;
        }

        private void UpdateInterface()
        {
            UpdateModeVisuals();
            UpdateScheduleVisuals();
            UpdatePinVisual();
            bool running = session != null;
            setupPanel.IsEnabled = !running;
            setupPanel.Opacity = running ? 0.42 : 1;
            adjustButton.Visibility = running && !commandSent ? Visibility.Visible : Visibility.Collapsed;
            hibernateButton.IsEnabled = !commandSent;
            shutdownButton.IsEnabled = !commandSent;
            durationModeButton.IsEnabled = !running && !commandSent;
            absoluteModeButton.IsEnabled = !running && !commandSent;
            actionButton.IsEnabled = !commandSent;
            miniButton.IsEnabled = !commandSent;
            miniMenuItem.Enabled = !commandSent;

            if (running)
            {
                actionButton.Content = commandSent ? "正在请求系统…" : "取消倒计时";
                actionButton.Background = Brush(commandSent ? "#493B3B" : "#FF9A8A");
                actionButton.Foreground = Brush(commandSent ? "#D7C3C3" : "#2A1515");
                UpdateRemaining();
            }
            else
            {
                actionButton.Content = "开始计时    →";
                actionButton.Background = Brush("#79BFFF");
                actionButton.Foreground = Brush("#0B1C2B");
                headlineText.Text = "把时间，交给夜晚。";
                subtitleText.Text = string.IsNullOrWhiteSpace(selectedNote)
                    ? "定下终点，其余交给息潮。" : selectedNote;
                tideRing.Active = false;
                tideRing.Warning = false;
                tideRing.Progress = 1;
                UpdateIdleDisplay();
            }
            Find<Button>("CloseButton").ToolTip = running ? "隐藏到托盘，计时继续" : "退出息潮";
            cancelMenuItem.Enabled = running && !commandSent;
            miniMenuItem.Text = isMiniMode ? "展开完整窗口" : "迷你潮汐";
        }

        private void UpdateIdleDisplay()
        {
            if (session != null) return;
            if (scheduleKind == ScheduleKind.Absolute)
            {
                DateTimeOffset due;
                string error;
                bool valid = TryReadAbsolute(out due, out error);
                timeCaption.Text = "目标时间";
                timeText.Text = valid ? due.ToString("HH:mm") : "--:--";
                timeText.FontSize = 52;
                dueText.Text = valid
                    ? TimeDisplay.FriendlyDue(due) + " " + ActionName(selectedMode)
                    : error;
            }
            else
            {
                timeCaption.Text = "设定时长";
                timeText.Text = TimeDisplay.Remaining(selectedDuration);
                timeText.FontSize = timeText.Text.Length > 5 ? 43 : 52;
                dueText.Text = TimeDisplay.FriendlyDue(DateTimeOffset.Now.Add(selectedDuration)) +
                    " " + ActionName(selectedMode);
            }
            UpdateMini();
        }

        private void UpdateRemaining()
        {
            if (session == null) return;
            DateTimeOffset now = DateTimeOffset.Now;
            TimeSpan remaining = session.Remaining(now);
            timeText.Text = TimeDisplay.Remaining(remaining);
            timeText.FontSize = timeText.Text.Length > 5 ? 43 : 52;
            timeCaption.Text = "后" + ActionName(session.Mode);
            dueText.Text = TimeDisplay.FriendlyDue(session.DueAt) + " " + ActionName(session.Mode);
            tideRing.Active = true;
            tideRing.Progress = session.FractionRemaining(now);
            headlineText.Text = remaining.TotalSeconds <= 60 ? "最后一分钟。" : "潮汐正在退去。";
            subtitleText.Text = !string.IsNullOrWhiteSpace(selectedNote) ? selectedNote :
                session.Mode == PowerMode.Hibernate
                    ? "到点后，让设备也歇一会儿。"
                    : "到点前，请记得保存手头的工作。";
            statusText.Text = powerService.IsDryRun
                ? "演示模式 · 到点不会执行电源操作"
                : "计时中 · 隐藏窗口不会取消";
            if (cancelMenuItem != null) cancelMenuItem.Enabled = !commandSent;
            UpdateTrayText(remaining);
            UpdateMini();
        }

        private void UpdateModeVisuals()
        {
            bool hibernate = selectedMode == PowerMode.Hibernate;
            hibernateButton.Content = hibernate ? "☾   休眠   ✓" : "☾   休眠";
            shutdownButton.Content = !hibernate ? "◉   关机   ✓" : "◉   关机";
            hibernateButton.Background = Brush(hibernate ? "#A6EFCF" : "Transparent");
            hibernateButton.Foreground = Brush(hibernate ? "#10221C" : "#83908F");
            hibernateButton.BorderBrush = Brush(hibernate ? "#A6EFCF" : "Transparent");
            shutdownButton.Background = Brush(!hibernate ? "#FFBD82" : "Transparent");
            shutdownButton.Foreground = Brush(!hibernate ? "#2B211C" : "#83908F");
            shutdownButton.BorderBrush = Brush(!hibernate ? "#FFBD82" : "Transparent");
            modeHint.Text = hibernate ? "保留当前工作，快速唤醒" : "关闭所有程序和 Windows";
        }

        private void UpdateScheduleVisuals()
        {
            bool duration = scheduleKind == ScheduleKind.Duration;
            durationModeButton.Content = duration ? "倒计时   ✓" : "倒计时";
            absoluteModeButton.Content = !duration ? "到几点   ✓" : "到几点";
            durationModeButton.Background = Brush(duration ? "#A9C7E8" : "Transparent");
            durationModeButton.Foreground = Brush(duration ? "#14202B" : "#657470");
            durationModeButton.BorderBrush = Brush(duration ? "#A9C7E8" : "Transparent");
            absoluteModeButton.Background = Brush(!duration ? "#A9C7E8" : "Transparent");
            absoluteModeButton.Foreground = Brush(!duration ? "#14202B" : "#657470");
            absoluteModeButton.BorderBrush = Brush(!duration ? "#A9C7E8" : "Transparent");
            scheduleHint.Text = duration ? "设置一段时间后执行" : "选择具体日期和时刻";
            presetPanel.Visibility = duration ? Visibility.Visible : Visibility.Collapsed;
            durationInputs.Visibility = duration ? Visibility.Visible : Visibility.Collapsed;
            absoluteEditor.Visibility = duration ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdatePinVisual()
        {
            pinButton.Foreground = Brush(isPinned ? "#A6EFCF" : "#82908F");
            pinButton.ToolTip = isPinned ? "取消置顶" : "窗口置顶";
        }

        private void TimerTick(object sender, EventArgs e)
        {
            if (session == null || commandSent) return;
            TimeSpan remaining = session.Remaining(DateTimeOffset.Now);
            if (remaining <= TimeSpan.Zero)
            {
                BeginPowerRequest();
                return;
            }
            if (remaining.TotalSeconds <= 60 && !warningShown)
                ShowFinalWarning();
            UpdateRemaining();
        }

        private void ShowFinalWarning()
        {
            warningShown = true;
            tideRing.Warning = true;
            warningBanner.Visibility = isMiniMode ? Visibility.Collapsed : Visibility.Visible;
            warningText.Text = "即将" + ActionName(session.Mode) + " · 按 Esc 取消";
            Topmost = true;
            if (!IsVisible && !isMiniMode) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            if (isMiniMode && !miniWindow.IsVisible) miniWindow.Show();
            NativeMethods.Flash(isMiniMode ? (Window)miniWindow : this);
            System.Media.SystemSounds.Exclamation.Play();
            string note = string.IsNullOrWhiteSpace(selectedNote) ? "" : "\n" + selectedNote;
            trayIcon.ShowBalloonTip(5000, "息潮 · 最后一分钟",
                "即将" + ActionName(session.Mode) + "。打开息潮或按 Esc 可取消。" + note,
                WF.ToolTipIcon.Warning);
        }

        private void DismissWarning()
        {
            warningBanner.Visibility = Visibility.Collapsed;
            tideRing.Warning = false;
            Topmost = isPinned;
            miniWindow.Topmost = true;
        }

        private void BeginPowerRequest()
        {
            timer.Stop();
            commandSent = true;
            PowerMode requestedMode = session.Mode;
            timeText.Text = "00:00";
            actionButton.Content = "正在请求系统…";
            actionButton.IsEnabled = false;
            adjustButton.Visibility = Visibility.Collapsed;
            hibernateButton.IsEnabled = false;
            shutdownButton.IsEnabled = false;
            durationModeButton.IsEnabled = false;
            absoluteModeButton.IsEnabled = false;
            miniButton.IsEnabled = false;
            cancelMenuItem.Enabled = false;
            statusText.Text = "正在向 Windows 发送" + ActionName(requestedMode) + "请求…";
            SaveState(true);
            UpdateMini();

            powerService.ExecuteAsync(requestedMode, delegate(bool success, string message)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    CompletePowerRequest(success, message, requestedMode);
                }));
            });
        }

        private void CompletePowerRequest(bool success, string message, PowerMode requestedMode)
        {
            session = null;
            commandSent = false;
            warningShown = false;
            DismissWarning();
            SaveState(true);
            UpdateInterface();
            if (success)
            {
                if (powerService.IsDryRun)
                {
                    statusText.Text = "演示完成 · 未执行任何电源操作";
                    if (isMiniMode) ExitMiniMode();
                    else ShowFromTray();
                }
                else statusText.Text = requestedMode == PowerMode.Hibernate
                    ? "欢迎回来 · 休眠请求已完成" : message;
            }
            else
            {
                statusText.Text = ActionName(requestedMode) + "请求未完成";
                ShowFromTray();
                MessageBox.Show(this, message, "息潮 · 无法执行电源操作",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SaveState(bool clearDeadline)
        {
            try
            {
                AppState state = new AppState();
                state.Mode = (int)selectedMode;
                state.ScheduleKind = (int)scheduleKind;
                state.DurationTicks = session != null ? session.Duration.Ticks : selectedDuration.Ticks;
                state.AbsoluteText = absoluteText;
                state.Note = noteInput.Text;
                state.MiniMode = isMiniMode || restoredMini;
                state.MiniLeft = miniLeft;
                state.MiniTop = miniTop;
                state.HasMiniPosition = hasMiniPosition;
                state.DueUtcTicks = !clearDeadline && session != null
                    ? session.DueAt.UtcDateTime.Ticks : 0;
                store.Save(state);
            }
            catch (Exception ex)
            {
                statusText.Text = "状态无法保存：" + ex.Message;
            }
        }

        private void EnterMiniMode()
        {
            if (commandSent) return;
            isMiniMode = true;
            restoredMini = false;
            if (!hasMiniPosition)
            {
                Rect work = SystemParameters.WorkArea;
                miniLeft = work.Right - miniWindow.Width - 20;
                miniTop = work.Bottom - miniWindow.Height - 20;
                hasMiniPosition = true;
            }
            miniWindow.SetPosition(miniLeft, miniTop);
            Hide();
            if (!miniWindow.IsVisible) miniWindow.Show();
            miniWindow.Activate();
            UpdateMini();
            miniMenuItem.Text = "展开完整窗口";
            SaveState(session == null);
        }

        private void ExitMiniMode()
        {
            SaveMiniPosition();
            isMiniMode = false;
            if (miniWindow.IsVisible) miniWindow.Hide();
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            UpdateInterface();
            SaveState(session == null);
        }

        private void SaveMiniPosition()
        {
            if (miniWindow == null) return;
            double left, top;
            MiniPlacement.Clamp(miniWindow.Left, miniWindow.Top,
                miniWindow.Width, miniWindow.Height,
                SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight,
                out left, out top);
            miniLeft = left;
            miniTop = top;
            hasMiniPosition = true;
            SaveState(session == null);
        }

        private void UpdateMini()
        {
            if (!isMiniMode || miniWindow == null) return;
            TimeSpan remaining = selectedDuration;
            double progress = 1;
            PowerMode mode = selectedMode;
            if (session != null)
            {
                DateTimeOffset now = DateTimeOffset.Now;
                remaining = session.Remaining(now);
                progress = session.FractionRemaining(now);
                mode = session.Mode;
            }
            else if (scheduleKind == ScheduleKind.Absolute)
            {
                DateTimeOffset due;
                string error;
                if (TryReadAbsolute(out due, out error))
                    remaining = due.Subtract(DateTimeOffset.Now);
                else remaining = TimeSpan.Zero;
            }
            miniWindow.Update(remaining, mode, progress,
                session != null && warningShown, selectedNote);
        }

        private static string ActionName(PowerMode mode)
        {
            return mode == PowerMode.Hibernate ? "休眠" : "关机";
        }

        private static Brush Brush(string value)
        {
            return (Brush)new BrushConverter().ConvertFromString(value);
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && session != null && !commandSent)
            {
                CancelSession();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (session != null) CancelSession();
                else StartSession();
                e.Handled = true;
            }
        }

        private void InitializeTray()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "DimTide.Icon.ico"))
            {
                if (stream != null) trayDrawingIcon = new System.Drawing.Icon(stream);
            }

            WF.ContextMenuStrip menu = new WF.ContextMenuStrip();
            WF.ToolStripMenuItem open = new WF.ToolStripMenuItem("打开息潮");
            open.Font = new System.Drawing.Font(open.Font, System.Drawing.FontStyle.Bold);
            open.Click += delegate { Dispatcher.BeginInvoke(new Action(ShowFromTray)); };
            miniMenuItem = new WF.ToolStripMenuItem("迷你潮汐");
            miniMenuItem.Click += delegate
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (isMiniMode) ExitMiniMode();
                    else EnterMiniMode();
                }));
            };
            cancelMenuItem = new WF.ToolStripMenuItem("取消倒计时");
            cancelMenuItem.Click += delegate { Dispatcher.BeginInvoke(new Action(CancelSession)); };
            WF.ToolStripMenuItem exit = new WF.ToolStripMenuItem("退出（取消计时）");
            exit.Click += delegate { Dispatcher.BeginInvoke(new Action(ExitFromTray)); };
            menu.Items.Add(open);
            menu.Items.Add(miniMenuItem);
            menu.Items.Add(cancelMenuItem);
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add(exit);

            trayIcon = new WF.NotifyIcon();
            trayIcon.Text = "息潮 · DimTide";
            trayIcon.Icon = trayDrawingIcon != null ? trayDrawingIcon : System.Drawing.SystemIcons.Application;
            trayIcon.ContextMenuStrip = menu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += delegate { Dispatcher.BeginInvoke(new Action(ShowFromTray)); };
        }

        private void UpdateTrayText(TimeSpan remaining)
        {
            int second = (int)Math.Ceiling(remaining.TotalSeconds);
            if (second == lastTraySecond) return;
            lastTraySecond = second;
            string text = "息潮 · " + TimeDisplay.Remaining(remaining) + " 后" + ActionName(session.Mode);
            if (!string.IsNullOrWhiteSpace(selectedNote)) text += " · " + selectedNote;
            trayIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        public void ShowFromTray()
        {
            if (isMiniMode)
            {
                if (!miniWindow.IsVisible) miniWindow.Show();
                miniWindow.SetPosition(miniLeft, miniTop);
                miniWindow.Activate();
                UpdateMini();
                return;
            }
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Focus();
        }

        private void HideToTray()
        {
            if (isMiniMode) miniWindow.Hide();
            else Hide();
            if (!trayHintShown)
            {
                trayHintShown = true;
                trayIcon.ShowBalloonTip(3500, "息潮仍在运行",
                    session != null ? "倒计时会在托盘继续。右键图标可取消或退出。" :
                    "双击图标可重新打开窗口。", WF.ToolTipIcon.Info);
            }
        }

        private void ExitFromTray()
        {
            if (commandSent)
            {
                ShowFromTray();
                MessageBox.Show("电源请求已经发送，无法再取消。", "息潮",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (session != null)
            {
                MessageBoxResult result = MessageBox.Show(
                    "退出将取消当前倒计时。确定退出吗？", "息潮 · 退出",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes) return;
            }
            exiting = true;
            timer.Stop();
            session = null;
            SaveState(true);
            trayIcon.Visible = false;
            miniWindow.CloseForExit();
            Application.Current.Shutdown();
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Minimized)
                HideToTray();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!exiting && (session != null || commandSent))
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            timer.Stop();
            if (miniWindow != null && !exiting) miniWindow.CloseForExit();
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            if (trayDrawingIcon != null) trayDrawingIcon.Dispose();
            base.OnClosed(e);
        }

        private static class NativeMethods
        {
            [StructLayout(LayoutKind.Sequential)]
            private struct FLASHWINFO
            {
                public uint cbSize;
                public IntPtr hwnd;
                public uint dwFlags;
                public uint uCount;
                public uint dwTimeout;
            }

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool FlashWindowEx(ref FLASHWINFO info);

            public static void Flash(Window window)
            {
                System.Windows.Interop.WindowInteropHelper helper =
                    new System.Windows.Interop.WindowInteropHelper(window);
                FLASHWINFO info = new FLASHWINFO();
                info.cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO));
                info.hwnd = helper.Handle;
                info.dwFlags = 3;
                info.uCount = 3;
                info.dwTimeout = 0;
                FlashWindowEx(ref info);
            }
        }
    }
}
