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
    private static readonly Brush s_selected = Frozen(Color.FromRgb(0x1E, 0x6F, 0xD9));
    private static readonly Brush s_warning = Frozen(Color.FromRgb(0xC6, 0x28, 0x28));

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

    private static Brush BrushOf(DiagramTone tone) => tone switch
    {
        DiagramTone.Selected => s_selected,
        DiagramTone.Warning => s_warning,
        _ => Brushes.Black,
    };

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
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
                    Brush stroke = BrushOf(path.Tone);
                    var pen = new Pen(stroke, path.Tone == DiagramTone.Selected ? path.Stroke + 1 : path.Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                    pen.Freeze();
                    Brush? fill = path.Fill switch
                    {
                        DiagramFill.Black => stroke,
                        DiagramFill.White => Brushes.White,
                        _ => null,
                    };
                    drawingContext.DrawGeometry(fill, pen, Geometry.Parse(path.Data));
                    break;
                case DiagramText text:
                    var typeface = new Typeface(s_font, FontStyles.Normal, text.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
                    var formatted = new FormattedText(text.Text, s_german, FlowDirection.LeftToRight, typeface, text.Size, BrushOf(text.Tone), pixelsPerDip);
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
