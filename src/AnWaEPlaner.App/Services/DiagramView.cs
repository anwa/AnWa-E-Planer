using System.Globalization;
using System.Windows;
using System.Windows.Media;

using AnWaEPlaner.Core.Planning;

namespace AnWaEPlaner.Services;

/// <summary>
/// Draws a <see cref="DiagramDrawing"/> black on a white sheet, in light and dark mode alike, so that the window shows
/// what the print and the SVG file show.
/// </summary>
public sealed class DiagramView : FrameworkElement
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");
    private static readonly FontFamily s_font = new("Segoe UI");

    private DiagramDrawing? _drawing;

    public DiagramDrawing? Drawing
    {
        get => _drawing;
        set
        {
            _drawing = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize) => _drawing is null ? default : new Size(_drawing.Width, _drawing.Height);

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (_drawing is null)
        {
            return;
        }

        drawingContext.DrawRectangle(Brushes.White, null, new Rect(0, 0, _drawing.Width, _drawing.Height));
        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach (DiagramElement element in _drawing.Elements)
        {
            switch (element)
            {
                case DiagramPath path:
                    var pen = new Pen(Brushes.Black, path.Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                    pen.Freeze();
                    drawingContext.DrawGeometry(path.Filled ? Brushes.Black : null, pen, Geometry.Parse(path.Data));
                    break;
                case DiagramText text:
                    var typeface = new Typeface(s_font, FontStyles.Normal, text.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
                    var formatted = new FormattedText(text.Text, s_german, FlowDirection.LeftToRight, typeface, text.Size, Brushes.Black, pixelsPerDip);
                    double x = text.Anchor switch
                    {
                        TextAnchor.Middle => text.X - (formatted.WidthIncludingTrailingWhitespace / 2),
                        TextAnchor.End => text.X - formatted.WidthIncludingTrailingWhitespace,
                        _ => text.X,
                    };
                    drawingContext.DrawText(formatted, new Point(x, text.Y - formatted.Baseline));
                    break;
            }
        }
    }
}
