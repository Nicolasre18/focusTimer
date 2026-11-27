using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using Control = System.Windows.Controls.Control;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using FlowDirection = System.Windows.FlowDirection;

namespace FocusTimer.App.Controls;

/// <summary>
/// Seven-day comparison drawn directly with WPF primitives: focus in amber,
/// distracting time in alert red, over a calibrated grid.
/// </summary>
public sealed class TrendChart : Control
{
    public static readonly DependencyProperty DaysProperty =
        DependencyProperty.Register(nameof(Days), typeof(IList<Models.TrendDay>), typeof(TrendChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList<Models.TrendDay>? Days
    {
        get => (IList<Models.TrendDay>?)GetValue(DaysProperty);
        set => SetValue(DaysProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        base.OnRender(context);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 20 || height < 20)
        {
            return;
        }

        var top = 16.0;
        var bottom = height - 22.0;
        var plotHeight = bottom - top;
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(255, 51, 56, 63)), 1);

        for (var i = 0; i <= 4; i++)
        {
            var y = top + plotHeight * i / 4.0;
            context.DrawLine(gridPen, new Point(0, y), new Point(width, y));
        }

        var days = Days;
        if (days is null || days.Count == 0)
        {
            return;
        }

        var max = Math.Max(60.0, days.Max(d => Math.Max(d.FocusMinutes, d.DistractingMinutes)));
        var slot = width / days.Count;
        var barWidth = Math.Max(6, Math.Min(22, slot * 0.26));

        for (var i = 0; i < days.Count; i++)
        {
            var day = days[i];
            var center = slot * (i + 0.5);
            DrawBar(context, center - barWidth - 2, bottom, barWidth, plotHeight * day.FocusMinutes / max,
                new SolidColorBrush(Color.FromArgb(255, 227, 163, 60)));
            DrawBar(context, center + 2, bottom, barWidth, plotHeight * day.DistractingMinutes / max,
                new SolidColorBrush(Color.FromArgb(255, 196, 80, 60)));

            var label = new FormattedText(day.Label, CultureInfo.GetCultureInfo("es-ES"), FlowDirection.LeftToRight,
                new Typeface("Bahnschrift"), 10,
                new SolidColorBrush(Color.FromArgb(255, 155, 150, 140)), 1.0);
            context.DrawText(label, new Point(center - label.Width / 2, height - 17));
        }
    }

    private static void DrawBar(DrawingContext context, double x, double bottom, double width, double height, Brush brush)
    {
        if (height < 0.5)
        {
            return;
        }
        context.DrawRectangle(brush, null, new Rect(x, bottom - height, width, height));
    }
}
