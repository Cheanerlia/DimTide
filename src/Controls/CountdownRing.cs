using System;
using System.Windows;
using System.Windows.Media;

namespace DimTide.Controls
{
    public sealed class CountdownRing : FrameworkElement
    {
        public static readonly DependencyProperty ProgressProperty =
            DependencyProperty.Register("Progress", typeof(double), typeof(CountdownRing),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ActiveProperty =
            DependencyProperty.Register("Active", typeof(bool), typeof(CountdownRing),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty WarningProperty =
            DependencyProperty.Register("Warning", typeof(bool), typeof(CountdownRing),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Progress
        {
            get { return (double)GetValue(ProgressProperty); }
            set { SetValue(ProgressProperty, Math.Max(0, Math.Min(1, value))); }
        }

        public bool Active
        {
            get { return (bool)GetValue(ActiveProperty); }
            set { SetValue(ActiveProperty, value); }
        }

        public bool Warning
        {
            get { return (bool)GetValue(WarningProperty); }
            set { SetValue(WarningProperty, value); }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            double side = Math.Min(ActualWidth, ActualHeight);
            if (side < 20)
                return;

            // The same geometry scales from the full instrument to the mini tide.
            double scale = side < 100 ? 0.35 : 1.0;
            Point center = new Point(ActualWidth / 2, ActualHeight / 2);
            double radius = side / 2 - 27 * scale;
            Color accent = Warning
                ? Color.FromRgb(255, 174, 112)
                : Color.FromRgb(166, 239, 207);
            Color accentEnd = Warning
                ? Color.FromRgb(255, 115, 105)
                : Color.FromRgb(112, 169, 255);

            drawingContext.DrawEllipse(null,
                new Pen(new SolidColorBrush(Color.FromArgb(7, accent.R, accent.G, accent.B)), 28 * scale),
                center, radius, radius);
            drawingContext.DrawEllipse(null,
                new Pen(new SolidColorBrush(Color.FromArgb(10, accent.R, accent.G, accent.B)), 17 * scale),
                center, radius, radius);

            Pen track = new Pen(new SolidColorBrush(Color.FromRgb(30, 42, 48)), 6 * scale);
            track.StartLineCap = PenLineCap.Round;
            track.EndLineCap = PenLineCap.Round;
            drawingContext.DrawEllipse(null, track, center, radius, radius);

            for (int i = 0; i < 60; i++)
            {
                double angle = (i * 6 - 90) * Math.PI / 180;
                bool major = i % 5 == 0;
                double outer = radius + 16 * scale;
                double inner = outer - (major ? 6 : 3) * scale;
                byte alpha = major ? (byte)72 : (byte)35;
                Pen tick = new Pen(new SolidColorBrush(Color.FromArgb(alpha, 179, 208, 208)),
                    (major ? 1.25 : 1) * scale);
                drawingContext.DrawLine(tick,
                    new Point(center.X + Math.Cos(angle) * inner,
                              center.Y + Math.Sin(angle) * inner),
                    new Point(center.X + Math.Cos(angle) * outer,
                              center.Y + Math.Sin(angle) * outer));
            }

            double progress = Math.Max(0, Math.Min(1, Progress));
            if (progress > 0.0001)
            {
                double sweep = Math.Min(359.999, progress * 360);
                double startAngle = -90 * Math.PI / 180;
                double endAngle = (sweep - 90) * Math.PI / 180;
                Point start = OnCircle(center, radius, startAngle);
                Point end = OnCircle(center, radius, endAngle);

                StreamGeometry geometry = new StreamGeometry();
                using (StreamGeometryContext context = geometry.Open())
                {
                    context.BeginFigure(start, false, false);
                    context.ArcTo(end, new Size(radius, radius), 0, sweep > 180,
                        SweepDirection.Clockwise, true, false);
                }
                geometry.Freeze();

                LinearGradientBrush brush = new LinearGradientBrush(accent, accentEnd,
                    new Point(0, 0), new Point(1, 1));
                Pen pen = new Pen(brush, (Active ? 7 : 5) * scale);
                pen.StartLineCap = PenLineCap.Round;
                pen.EndLineCap = PenLineCap.Round;
                drawingContext.DrawGeometry(null, pen, geometry);

                Point tip = OnCircle(center, radius, endAngle);
                drawingContext.DrawEllipse(
                    new SolidColorBrush(Color.FromArgb(35, accent.R, accent.G, accent.B)),
                    null, tip, 10 * scale, 10 * scale);
                drawingContext.DrawEllipse(new SolidColorBrush(accent), null, tip,
                    3.5 * scale, 3.5 * scale);
            }
        }

        private static Point OnCircle(Point center, double radius, double angle)
        {
            return new Point(center.X + Math.Cos(angle) * radius,
                center.Y + Math.Sin(angle) * radius);
        }
    }
}
