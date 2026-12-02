using System.Globalization;
using System.Text;
using System.Xml;

namespace AnWaEPlaner.Core.Planning;

/// <summary>Horizontal alignment of a text at its point.</summary>
public enum TextAnchor
{
    Start,
    Middle,
    End,
}

/// <summary>A drawn element of a diagram.</summary>
public abstract record DiagramElement;

/// <summary>
/// A path in the path syntax that SVG and WPF share (M, L, A, Z with numbers separated by spaces), drawn with a black
/// line; <see cref="Filled"/> paths are also filled.
/// </summary>
public sealed record DiagramPath(string Data, bool Filled = false, double Stroke = 1.5) : DiagramElement;

/// <summary>A text whose baseline starts, centres or ends at the point.</summary>
public sealed record DiagramText(double X, double Y, string Text, double Size = 12, TextAnchor Anchor = TextAnchor.Start, bool Bold = false) : DiagramElement;

/// <summary>
/// A diagram as size and elements, independent of WPF: the window and the print draw it, <see cref="ToSvg"/> writes it
/// as an SVG file. The unit is the WPF pixel (1/96 inch).
/// </summary>
public sealed class DiagramDrawing
{
    /// <summary>The note every report carries.</summary>
    public const string PlanningAidNote = "AnWa-E-Planer ist eine Planungshilfe und ersetzt nicht die Planung, Installation und Abnahme durch eine Elektrofachkraft.";

    private const double Trunk = 90;
    private const double FirstPoint = Trunk + 110;
    private const double SymbolSlot = 46;
    private const double MinPointWidth = 120;
    private const double PointGap = 14;
    private const double MaxPointWidth = 260;
    private const double RoomSpacing = 145;

    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly List<DiagramElement> _elements = [];

    private DiagramDrawing()
    {
    }

    public double Width { get; private set; }

    public double Height { get; private set; }

    public IReadOnlyList<DiagramElement> Elements => _elements;

    /// <summary>
    /// Lays out the single-line diagram of a circuit: from the RCD through the MCB and the cable down a trunk line;
    /// every room is a junction box on the trunk with its devices side by side.
    /// </summary>
    public static DiagramDrawing Of(CircuitDiagram diagram, DateTime date)
    {
        var d = new DiagramDrawing();
        double widest = diagram.Rooms.Select(r => r.Points.Sum(p => PointWidth(p) + PointGap)).DefaultIfEmpty(0).Max();
        d.Width = Math.Max(1100, FirstPoint + widest + 30);

        d.Text(30, 36, $"Übersichtsschaltplan – {diagram.CircuitLabel}", 18, bold: true);
        d.Text(30, 58, $"Projekt {diagram.ProjectName} · {date.ToString("d", s_german)}", 11);

        // Supply and RCD.
        const double x = Trunk;
        d.Line(x, 80, x, 105);
        if (diagram.RcdDesignation is null)
        {
            d.Line(x, 105, x, 150);
            d.Text(x + 40, 132, "kein FI", 12, bold: true);
        }
        else
        {
            d.Path($"M {N(x - 25)} 105 L {N(x + 25)} 105 L {N(x + 25)} 145 L {N(x - 25)} 145 Z");
            d.Text(x, 131, "IΔn", 13, TextAnchor.Middle);
            d.Line(x, 145, x, 150);
            d.Text(x + 40, 122, diagram.RcdDesignation, 12, bold: true);
            d.Text(x + 40, 139, diagram.RcdText ?? "kein FI-Schutzschalter gewählt", 11);
        }

        // MCB: fixed contact with the cross of the breaker, moving contact open.
        d.Line(x, 150, x, 172);
        d.Line(x - 5, 167, x + 5, 177);
        d.Line(x - 5, 177, x + 5, 167);
        d.Line(x, 210, x - 18, 176);
        d.Line(x, 210, x, 250);
        d.Text(x + 40, 187, diagram.McbDesignation, 12, bold: true);
        d.Text(x + 40, 204, diagram.McbText ?? "kein LS-Schalter gewählt", 11);

        // Cable with its number of conductors.
        d.Line(x - 9, 239, x + 9, 223);
        if (diagram.Conductors is { } conductors)
        {
            d.Text(x + 12, 223, conductors.ToString(CultureInfo.InvariantCulture), 12);
        }

        string cable = diagram.CableType ?? "kein Kabel gewählt";
        if (diagram.CableLengthM is { } length)
        {
            cable += $" · {length.ToString("0.#", s_german)} m";
        }

        d.Text(x + 40, 236, cable, 11);

        double y = 300;
        if (diagram.Rooms.Count == 0)
        {
            d.Text(x + 20, y, "Diesem Stromkreis sind keine Geräte zugeordnet.", 12);
            y += 40;
        }
        else
        {
            double lastRoom = 300 + ((diagram.Rooms.Count - 1) * RoomSpacing);
            d.Line(x, 250, x, lastRoom);
            foreach (DiagramRoom room in diagram.Rooms)
            {
                d.Room(room, y);
                y += RoomSpacing;
            }

            y = lastRoom + 115;
        }

        d.Line(30, y, d.Width - 30, y, 0.75);
        d.Text(30, y + 20, PlanningAidNote, 10);
        d.Text(30, y + 36, "Geräte laut Zuordnung im Projekt; Abzweigdosen und Verdrahtung sind schematisch, eine Abzweigdose je Raum.", 10);
        d.Height = y + 50;
        return d;
    }

    /// <summary>The drawing as an SVG document.</summary>
    public string ToSvg()
    {
        var builder = new StringBuilder();
        var settings = new XmlWriterSettings { Indent = true, OmitXmlDeclaration = false, Encoding = new UTF8Encoding(false) };
        using (var writer = XmlWriter.Create(new StringWriterUtf8(builder), settings))
        {
            const string ns = "http://www.w3.org/2000/svg";
            writer.WriteStartElement("svg", ns);
            writer.WriteAttributeString("width", N(Width));
            writer.WriteAttributeString("height", N(Height));
            writer.WriteAttributeString("viewBox", $"0 0 {N(Width)} {N(Height)}");
            writer.WriteStartElement("rect", ns);
            writer.WriteAttributeString("width", "100%");
            writer.WriteAttributeString("height", "100%");
            writer.WriteAttributeString("fill", "white");
            writer.WriteEndElement();
            foreach (DiagramElement element in _elements)
            {
                switch (element)
                {
                    case DiagramPath path:
                        writer.WriteStartElement("path", ns);
                        writer.WriteAttributeString("d", path.Data);
                        writer.WriteAttributeString("fill", path.Filled ? "black" : "none");
                        writer.WriteAttributeString("stroke", "black");
                        writer.WriteAttributeString("stroke-width", N(path.Stroke));
                        writer.WriteAttributeString("stroke-linecap", "round");
                        writer.WriteEndElement();
                        break;
                    case DiagramText text:
                        writer.WriteStartElement("text", ns);
                        writer.WriteAttributeString("x", N(text.X));
                        writer.WriteAttributeString("y", N(text.Y));
                        writer.WriteAttributeString("font-family", "Segoe UI, Arial, sans-serif");
                        writer.WriteAttributeString("font-size", N(text.Size));
                        if (text.Bold)
                        {
                            writer.WriteAttributeString("font-weight", "bold");
                        }

                        if (text.Anchor != TextAnchor.Start)
                        {
                            writer.WriteAttributeString("text-anchor", text.Anchor == TextAnchor.Middle ? "middle" : "end");
                        }

                        writer.WriteString(text.Text);
                        writer.WriteEndElement();
                        break;
                }
            }

            writer.WriteEndElement();
        }

        return builder.ToString();
    }

    /// <summary>A number in the invariant form of path data, with at most two decimals.</summary>
    public static string N(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>The width of a point: room for its symbols and, up to a limit, for its texts (about 6 px per character).</summary>
    private static double PointWidth(DiagramPoint point)
    {
        int longest = Math.Max(point.Label.Length, point.Detail?.Length ?? 0);
        return Math.Max(Math.Max(point.Symbols.Count * SymbolSlot, MinPointWidth), Math.Min((longest * 6.2) + 12, MaxPointWidth));
    }

    private void Room(DiagramRoom room, double y)
    {
        const double x = Trunk;
        const double box = x + 60;
        Line(x, y, box - 9, y);
        Circle(box, y, 9);
        Text(box - 12, y - 18, string.IsNullOrWhiteSpace(room.Floor) ? room.Name : $"{room.Name} · {room.Floor}", 12, bold: true);

        double left = FirstPoint;
        double lastCentre = box;
        foreach (DiagramPoint point in room.Points)
        {
            double width = PointWidth(point);
            double centre = left + (width / 2);
            double bar = y + 22;

            // One supply line per point; the symbols of a combination hang side by side from a short bar.
            Line(centre, y, centre, bar);
            double first = centre - ((point.Symbols.Count - 1) * SymbolSlot / 2);
            if (point.Symbols.Count > 1)
            {
                Line(first, bar, first + ((point.Symbols.Count - 1) * SymbolSlot), bar);
            }

            for (int i = 0; i < point.Symbols.Count; i++)
            {
                Symbol(point.Symbols[i], first + (i * SymbolSlot), bar);
            }

            int chars = (int)((width - 12) / 6.2);
            Text(centre, y + 82, Shorten(point.Label, chars), 11, TextAnchor.Middle);
            if (point.Detail is { } detail)
            {
                Text(centre, y + 97, Shorten(detail, chars + 2), 10, TextAnchor.Middle);
            }

            lastCentre = centre;
            left += width + PointGap;
        }

        Line(box + 9, y, lastCentre, y);
    }

    /// <summary>
    /// Draws a symbol after the symbols of installation plans, hanging from its supply line at (<paramref name="cx"/>,
    /// <paramref name="top"/>) downwards.
    /// </summary>
    private void Symbol(DiagramSymbolSpec spec, double cx, double top)
    {
        double t = top;
        switch (spec.Symbol)
        {
            case DiagramSymbol.Socket:
                // Socket outlet with protective contact: the arc below the bar of the protective contact.
                Line(cx, t, cx, t + 12);
                Line(cx - 13, t + 12, cx + 13, t + 12);
                Path($"M {N(cx - 13)} {N(t + 27)} A 13 13 0 0 1 {N(cx + 13)} {N(t + 27)}");
                Multiple(spec.Multiple, cx, t + 22);
                break;
            case DiagramSymbol.Data:
                Line(cx, t, cx, t + 12);
                Path($"M {N(cx - 12)} {N(t + 27)} L {N(cx - 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 27)}");
                Multiple(spec.Multiple, cx, t + 22);
                break;
            case DiagramSymbol.Antenna:
                Line(cx, t, cx, t + 12);
                Path($"M {N(cx - 12)} {N(t + 27)} L {N(cx - 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 27)}");
                Path($"M {N(cx - 7)} {N(t + 27)} L {N(cx - 7)} {N(t + 17)} L {N(cx + 7)} {N(t + 17)} L {N(cx + 7)} {N(t + 27)}");
                Multiple(spec.Multiple, cx, t + 22);
                break;
            case DiagramSymbol.Telephone:
                Line(cx, t, cx, t + 12);
                Path($"M {N(cx - 12)} {N(t + 27)} L {N(cx - 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 12)} L {N(cx + 12)} {N(t + 27)}");
                Text(cx, t + 25, "TP", 8, TextAnchor.Middle);
                Multiple(spec.Multiple, cx, t + 22);
                break;
            case DiagramSymbol.Light:
                Line(cx, t, cx, t + 8);
                Circle(cx, t + 20, 12);
                Line(cx - 8.5, t + 11.5, cx + 8.5, t + 28.5);
                Line(cx - 8.5, t + 28.5, cx + 8.5, t + 11.5);
                break;
            case DiagramSymbol.Pushbutton:
                Line(cx, t, cx, t + 10);
                Circle(cx, t + 20, 10);
                Circle(cx, t + 20, 6);
                break;
            case DiagramSymbol.Appliance:
                Line(cx, t, cx, t + 8);
                Path($"M {N(cx - 12)} {N(t + 8)} L {N(cx + 12)} {N(t + 8)} L {N(cx + 12)} {N(t + 32)} L {N(cx - 12)} {N(t + 32)} Z");
                Text(cx, t + 26, "E", 15, TextAnchor.Middle, bold: true);
                break;
            default:
                Switch(spec.Symbol, cx, t);
                break;
        }
    }

    /// <summary>Switches: a small circle with the levers of the kind (one for off, two opposite for two-way, four for intermediate).</summary>
    private void Switch(DiagramSymbol symbol, double cx, double t)
    {
        const double r = 6;
        double cy = t + 24;
        Line(cx, t, cx, cy - r);
        Circle(cx, cy, r);

        // A lever leaves the circle at an angle (counter-clockwise from the right) and ends in a short hook that bends
        // back towards the horizontal, as in the symbols of installation plans.
        void Lever(double degrees)
        {
            double dx = Math.Cos(degrees * Math.PI / 180);
            double dy = -Math.Sin(degrees * Math.PI / 180);
            double sx = cx + (dx * r);
            double sy = cy + (dy * r);
            double ex = sx + (dx * 13);
            double ey = sy + (dy * 13);
            Path($"M {N(sx)} {N(sy)} L {N(ex)} {N(ey)} L {N(ex + (Math.Sign(dx) * 3.5))} {N(ey - (Math.Sign(dy) * 3.5))}");
        }

        switch (symbol)
        {
            case DiagramSymbol.SwitchTwoWay:
                Lever(45);
                Lever(225);
                break;
            case DiagramSymbol.SwitchDoubleTwoWay:
                Lever(25);
                Lever(65);
                Lever(205);
                Lever(245);
                break;
            case DiagramSymbol.SwitchIntermediate:
                Lever(45);
                Lever(135);
                Lever(225);
                Lever(315);
                break;
            case DiagramSymbol.SwitchSeries:
                Lever(25);
                Lever(65);
                break;
            case DiagramSymbol.Dimmer:
                Lever(45);
                Path($"M {N(cx + 6)} {N(cy - 13)} L {N(cx + 16)} {N(cy - 9)} L {N(cx + 16)} {N(cy - 17)} Z");
                break;
            default:
                Lever(45);
                break;
        }
    }

    /// <summary>Several outlets in one symbol: a stroke through the right side and their number (/2, /4).</summary>
    private void Multiple(int count, double cx, double y)
    {
        if (count <= 1)
        {
            return;
        }

        Line(cx + 6, y + 6, cx + 18, y - 6);
        Text(cx + 19, y - 4, count.ToString(CultureInfo.InvariantCulture), 11);
    }

    private static string Shorten(string text, int length) => text.Length <= length ? text : string.Concat(text.AsSpan(0, length - 1), "…");

    private void Line(double x1, double y1, double x2, double y2, double stroke = 1.5)
        => _elements.Add(new DiagramPath($"M {N(x1)} {N(y1)} L {N(x2)} {N(y2)}", Stroke: stroke));

    private void Circle(double cx, double cy, double r)
        => Path($"M {N(cx - r)} {N(cy)} A {N(r)} {N(r)} 0 1 0 {N(cx + r)} {N(cy)} A {N(r)} {N(r)} 0 1 0 {N(cx - r)} {N(cy)} Z");

    private void Path(string data) => _elements.Add(new DiagramPath(data));

    private void Text(double x, double y, string text, double size, TextAnchor anchor = TextAnchor.Start, bool bold = false)
        => _elements.Add(new DiagramText(x, y, text, size, anchor, bold));

    /// <summary>A string writer that declares UTF-8, so that the XML declaration matches the file.</summary>
    private sealed class StringWriterUtf8(StringBuilder builder) : StringWriter(builder, CultureInfo.InvariantCulture)
    {
        public override Encoding Encoding => new UTF8Encoding(false);
    }
}
