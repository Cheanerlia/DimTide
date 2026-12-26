using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using DimTide.Controls;

namespace DimTide
{
    public sealed class MiniWindow : Window
    {
        private readonly TextBlock timeText;
        private readonly TextBlock actionText;
        private readonly TextBlock noteText;
        private readonly CountdownRing ring;
        private readonly Border warningBorder;
        private bool allowClose;

        public event EventHandler ExpandRequested;
        public event EventHandler CancelRequested;
        public event EventHandler AdjustRequested;
        public event EventHandler PositionChanged;

        public MiniWindow()
        {
            Width = 244;
            Height = 76;
            Title = "息潮 · 迷你潮汐";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            AutomationProperties.SetAutomationId(this, "MiniWindow");

            Border outer = new Border();
            outer.Background = Brush("#F50C1117");
            outer.BorderBrush = Brush("#35A6EFCF");
            outer.BorderThickness = new Thickness(1);
            outer.CornerRadius = new CornerRadius(20);
            outer.Margin = new Thickness(1);
            outer.Effect = new DropShadowEffect { BlurRadius = 22, Opacity = 0.45, ShadowDepth = 0 };
            outer.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            outer.MouseLeftButtonUp += delegate { SnapToWorkArea(); };

            Grid root = new Grid();
            root.Margin = new Thickness(9, 7, 7, 7);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            outer.Child = root;

            ring = new CountdownRing();
            ring.Width = 52;
            ring.Height = 52;
            ring.VerticalAlignment = VerticalAlignment.Center;
            root.Children.Add(ring);

            StackPanel textPanel = new StackPanel();
            textPanel.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(textPanel, 1);
            root.Children.Add(textPanel);

            timeText = new TextBlock();
            timeText.FontFamily = new FontFamily("Bahnschrift, Consolas");
            timeText.FontSize = 24;
            timeText.FontWeight = FontWeights.Light;
            timeText.Foreground = Brush("#EDF6F2");
            AutomationProperties.SetAutomationId(timeText, "MiniTimeText");
            textPanel.Children.Add(timeText);

            actionText = new TextBlock();
            actionText.FontSize = 10;
            actionText.Foreground = Brush("#91A49E");
            textPanel.Children.Add(actionText);

            noteText = new TextBlock();
            noteText.FontSize = 9;
            noteText.Foreground = Brush("#657470");
            noteText.TextTrimming = TextTrimming.CharacterEllipsis;
            noteText.MaxWidth = 105;
            textPanel.Children.Add(noteText);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(buttons, 2);
            root.Children.Add(buttons);
            buttons.Children.Add(CreateButton("＋5", "MiniAdjustButton", "顺延 5 分钟", delegate
            {
                if (AdjustRequested != null) AdjustRequested(this, EventArgs.Empty);
            }));
            buttons.Children.Add(CreateButton("↗", "MiniExpandButton", "展开完整窗口", delegate
            {
                if (ExpandRequested != null) ExpandRequested(this, EventArgs.Empty);
            }));
            buttons.Children.Add(CreateButton("×", "MiniCancelButton", "取消倒计时；未开始计时则展开", delegate
            {
                if (CancelRequested != null) CancelRequested(this, EventArgs.Empty);
            }));

            warningBorder = new Border();
            warningBorder.Height = 3;
            warningBorder.Width = 42;
            warningBorder.CornerRadius = new CornerRadius(2);
            warningBorder.Background = Brush("#FFAE70");
            warningBorder.HorizontalAlignment = HorizontalAlignment.Center;
            warningBorder.VerticalAlignment = VerticalAlignment.Bottom;
            warningBorder.Margin = new Thickness(0, 0, 0, 5);
            warningBorder.Visibility = Visibility.Collapsed;
            Grid.SetColumnSpan(warningBorder, 3);
            root.Children.Add(warningBorder);

            Content = outer;
            LocationChanged += delegate { ClampToVirtualScreen(); };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!allowClose)
                {
                    e.Cancel = true;
                    if (ExpandRequested != null) ExpandRequested(this, EventArgs.Empty);
                }
            };
        }

        public void Update(TimeSpan remaining, PowerMode mode, double progress,
            bool warning, string note)
        {
            timeText.Text = TimeDisplay.Remaining(remaining);
            timeText.FontSize = timeText.Text.Length > 5 ? 20 : 24;
            actionText.Text = "后" + (mode == PowerMode.Hibernate ? "休眠" : "关机");
            noteText.Text = note ?? "";
            noteText.ToolTip = string.IsNullOrWhiteSpace(note) ? null : note;
            ring.Progress = progress;
            ring.Active = true;
            ring.Warning = warning;
            warningBorder.Visibility = warning ? Visibility.Visible : Visibility.Collapsed;
            timeText.Foreground = Brush(warning ? "#FFD2A0" : "#EDF6F2");
        }

        public void SetPosition(double left, double top)
        {
            Left = left;
            Top = top;
            ClampToVirtualScreen();
        }

        public void CloseForExit()
        {
            allowClose = true;
            Close();
        }

        private Button CreateButton(string text, string id, string tooltip, Action action)
        {
            Button button = new Button();
            button.Content = text;
            button.Width = text == "＋5" ? 35 : 25;
            button.Height = 32;
            button.Margin = new Thickness(2, 0, 0, 0);
            button.FontSize = text == "＋5" ? 10 : 14;
            button.Foreground = Brush("#91A49E");
            button.Background = Brushes.Transparent;
            button.BorderThickness = new Thickness(0);
            button.Cursor = Cursors.Hand;
            button.ToolTip = tooltip;
            AutomationProperties.SetAutomationId(button, id);
            button.Click += delegate { action(); };
            return button;
        }

        private void ClampToVirtualScreen()
        {
            double left, top;
            MiniPlacement.Clamp(Left, Top, Width, Height,
                SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight,
                out left, out top);
            if (Math.Abs(left - Left) > 0.5) Left = left;
            if (Math.Abs(top - Top) > 0.5) Top = top;
        }

        private void SnapToWorkArea()
        {
            ClampToVirtualScreen();
            if (PositionChanged != null) PositionChanged(this, EventArgs.Empty);
        }

        private static Brush Brush(string value)
        {
            return (Brush)new BrushConverter().ConvertFromString(value);
        }
    }
}
