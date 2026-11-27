using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Control = System.Windows.Controls.Control;
using Color = System.Windows.Media.Color;
using FlowDirection = System.Windows.FlowDirection;

namespace FocusTimer.App.Controls;

public sealed class FocusDial : Control
{
    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(FocusDial),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty RemainingTextProperty =
        DependencyProperty.Register(nameof(RemainingText), typeof(string), typeof(FocusDial),
            new FrameworkPropertyMetadata("25:00", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(FocusDial),
            new FrameworkPropertyMetadata("ENFOQUE", FrameworkPropertyMetadataOptions.AffectsRender));

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public string RemainingText
    {
        get => (string)GetValue(RemainingTextProperty);
        set => SetValue(RemainingTextProperty, value);
    }

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        base.OnRender(context);
        var cx = ActualWidth / 2;
        var cy = ActualHeight / 2;
        var radius = Math.Max(20, Math.Min(cx, cy) - 14);

        context.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(255, 51, 56, 63)), 1), new Point(cx, cy), radius, radius);

        for (var i = 0; i < 60; i++)
        {
            var angle = i * 6.0 - 90.0;
            var major = i % 5 == 0;
            var inner = radius - (major ? 12 : 6);
            var p1 = Polar(cx, cy, inner, angle);
            var p2 = Polar(cx, cy, radius - 2, angle);
            var pen = new Pen(new SolidColorBrush(major ? Color.FromArgb(255, 155, 150, 140) : Color.FromArgb(255, 70, 75, 82)), major ? 1.4 : 0.8);
            context.DrawLine(pen, p1, p2);
        }

        var sweep = Math.Max(0.001, Math.Min(0.999, Progress));
        var start = Polar(cx, cy, radius - 4, -90);
        var end = Polar(cx, cy, radius - 4, -90 + sweep * 360);
        var figure = new PathFigure { StartPoint = start };
        figure.Segments.Add(new ArcSegment(end, new Size(radius - 4, radius - 4), 0, sweep > 0.5, SweepDirection.Clockwise, true));
        var geometry = new PathGeometry([figure]);
        context.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(255, 227, 163, 60)), 3), geometry);

        context.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(255, 196, 107, 69)), 1), new Point(cx, cy), radius - 24, radius - 24);

        DrawCentered(context, RemainingText, new Typeface("Bahnschrift"), 46, new SolidColorBrush(Color.FromArgb(255, 237, 233, 225)),
            new Point(cx, cy - 8));
        DrawCentered(context, Caption, new Typeface("Bahnschrift"), 13, new SolidColorBrush(Color.FromArgb(255, 155, 150, 140)),
            new Point(cx, cy + 38));
    }

    private static void DrawCentered(DrawingContext context, string text, Typeface typeface, double size, Brush brush, Point center)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            typeface, size, brush, 1.0);
        context.DrawText(formatted, new Point(center.X - formatted.Width / 2, center.Y - formatted.Height / 2));
    }

    private static Point Polar(double cx, double cy, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180.0;
        return new Point(cx + radius * Math.Cos(radians), cy + radius * Math.Sin(radians));
    }
}
