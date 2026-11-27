using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using Control = System.Windows.Controls.Control;
using Color = System.Windows.Media.Color;

namespace FocusTimer.App.Controls;

public sealed class DayRibbon : Control
{
    public static readonly DependencyProperty SegmentsProperty =
        DependencyProperty.Register(nameof(Segments), typeof(IList<Models.RibbonSegment>), typeof(DayRibbon),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MarkersProperty =
        DependencyProperty.Register(nameof(Markers), typeof(IList<double>), typeof(DayRibbon),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList<Models.RibbonSegment>? Segments
    {
        get => (IList<Models.RibbonSegment>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    public IList<double>? Markers
    {
        get => (IList<double>?)GetValue(MarkersProperty);
        set => SetValue(MarkersProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        base.OnRender(context);
        var width = ActualWidth;
        var top = 18.0;
        var height = 26.0;
        var background = new SolidColorBrush(Color.FromArgb(255, 28, 31, 35));
        context.DrawRectangle(background, null, new Rect(0, top, width, height));

        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(255, 51, 56, 63)), 1);
        for (var i = 1; i < 6; i++)
        {
            var x = width * i / 6.0;
            context.DrawLine(gridPen, new Point(x, top), new Point(x, top + height));
        }

        if (Segments is not null)
        {
            foreach (var segment in Segments)
            {
                var x = Math.Max(0, segment.Start * width);
                var w = Math.Max(1, segment.Width * width);
                context.DrawRectangle(segment.Color, null, new Rect(x, top, w, height));
            }
        }

        if (Markers is not null)
        {
            var markerPen = new Pen(new SolidColorBrush(Color.FromArgb(255, 196, 80, 60)), 2);
            foreach (var marker in Markers)
            {
                if (marker < 0 || marker > 1) continue;
                var x = marker * width;
                context.DrawLine(markerPen, new Point(x, top - 8), new Point(x, top + height + 8));
            }
        }

        context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(255, 51, 56, 63)), 1),
            new Rect(0, top, width, height));
    }
}
