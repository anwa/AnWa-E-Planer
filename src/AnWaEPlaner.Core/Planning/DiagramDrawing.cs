using System.Globalization;
using System.Text;
using System.Xml;

using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>Horizontal alignment of a text at its point.</summary>
public enum TextAnchor
{
    Start,
    Middle,
    End,
}

/// <summary>How an element is shown on screen; print and SVG draw every element black.</summary>
public enum DiagramTone
{
    Normal,

    /// <summary>Selected in the editor.</summary>
    Selected,

    /// <summary>Needs attention, for example a point without cable.</summary>
    Warning,
}

/// <summary>How a closed path is filled: not at all, black, or white so that cables behind it do not show.</summary>
public enum DiagramFill
{
    None,
    Black,
    White,
}

/// <summary>A drawn element of a diagram.</summary>
public abstract record DiagramElement(DiagramTone Tone);

/// <summary>
/// A path in the path syntax that SVG and WPF share (M, L, A, Z with numbers separated by spaces), drawn with a black
/// line and filled as <see cref="Fill"/> says.
/// </summary>
public sealed record DiagramPath(string Data, DiagramFill Fill = DiagramFill.None, double Stroke = 1.5, DiagramTone Tone = DiagramTone.Normal) : DiagramElement(Tone);

/// <summary>A text whose baseline starts, centres or ends at the point.</summary>
public sealed record DiagramText(double X, double Y, string Text, double Size = 12, TextAnchor Anchor = TextAnchor.Start, bool Bold = false, DiagramTone Tone = DiagramTone.Normal) : DiagramElement(Tone);

/// <summary>What the editor shows as selected: a node, a section, and the node a new section starts at.</summary>
public sealed record DiagramSelection(string? NodeId = null, string? SectionId = null, string? ConnectFromId = null);

/// <summary>A node, a section or the label of a section under the mouse.</summary>
public sealed record DiagramHit(string Id, bool IsSection, bool IsLabel = false);

/// <summary>
/// A diagram as size and elements, independent of WPF: the window and the print draw it, <see cref="ToSvg"/> writes it
/// as an SVG file. The unit is the WPF pixel (1/96 inch).
/// </summary>
public sealed class DiagramDrawing
{
    /// <summary>The note every report carries.</summary>
    public const string PlanningAidNote = "AnWa-E-Planer ist eine Planungshilfe und ersetzt nicht die Planung, Installation und Abnahme durch eine Elektrofachkraft.";

    private const double Trunk = WiringLayout.Trunk;
    private const double SymbolSlot = 46;
    private const double MinPointWidth = 120;
    private const double MaxPointWidth = 260;
    private const double BoxRadius = 9;
    private const double DiagonalExit = 24;

    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly List<DiagramElement> _elements = [];
    private readonly List<(string Id, double X, double Y, double W, double H)> _nodeHits = [];
    private readonly List<(string Id, double X1, double Y1, double X2, double Y2)> _sectionHits = [];
    private readonly List<(string Id, double X, double Y, double W, double H)> _labelHits = [];

    private DiagramTone _tone = DiagramTone.Normal;

    private DiagramDrawing()
    {
    }

    public double Width { get; private set; }

    public double Height { get; private set; }

    public IReadOnlyList<DiagramElement> Elements => _elements;

    /// <summary>The width of a point: room for its symbols and, up to a limit, for its texts (about 6 px per character).</summary>
    public static double PointWidth(DiagramPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        int longest = Math.Max(point.Label.Length, point.Detail?.Length ?? 0);
        return Math.Max(Math.Max(point.Symbols.Count * SymbolSlot, MinPointWidth), Math.Min((longest * 6.2) + 12, MaxPointWidth));
    }

    /// <summary>
    /// The legs of a section between two connection points. Aligned points are joined straight. A cable that leaves a
    /// junction box towards a point neither beside nor below or above it leaves the box diagonally, then runs
    /// horizontally and vertically to it, unless <paramref name="straightExit"/> asks for the horizontal exit; other
    /// cables run towards a device first horizontally, towards a box or the feed first vertically.
    /// </summary>
    public static IReadOnlyList<(double X, double Y)> Route((double X, double Y) from, WiringNodeKind fromKind, (double X, double Y) to, WiringNodeKind toKind, bool straightExit = false)
    {
        if (Math.Abs(from.X - to.X) < 0.5 || Math.Abs(from.Y - to.Y) < 0.5)
        {
            return [from, to];
        }

        bool fromBox = fromKind == WiringNodeKind.JunctionBox;
        if ((fromBox || toKind == WiringNodeKind.JunctionBox) && !straightExit)
        {
            ((double X, double Y) box, (double X, double Y) target) = fromBox ? (from, to) : (to, from);
            double dx = Math.Sign(target.X - box.X);
            double dy = Math.Sign(target.Y - box.Y);
            double run = Math.Min(Math.Min(Math.Abs(target.X - box.X), Math.Abs(target.Y - box.Y)), DiagonalExit);
            (double X, double Y) bend = (box.X + (dx * run), box.Y + (dy * run));
            List<(double X, double Y)> legs = [box, bend, (target.X, bend.Y), target];
            for (int i = legs.Count - 1; i > 0; i--)
            {
                if (Math.Abs(legs[i].X - legs[i - 1].X) < 0.5 && Math.Abs(legs[i].Y - legs[i - 1].Y) < 0.5)
                {
                    legs.RemoveAt(i);
                }
            }

            if (!fromBox)
            {
                legs.Reverse();
            }

            return legs;
        }

        (double X, double Y) corner = toKind == WiringNodeKind.Point ? (to.X, from.Y) : (from.X, to.Y);
        return [from, corner, to];
    }

    /// <summary>
    /// Where cables meet a node: the centre of a junction box or the feed; at a device with one round symbol (light,
    /// switch, push-button) the centre of its circle, so that a cable from a switch to the next device starts at the
    /// switch; at other devices the top of the point.
    /// </summary>
    public static (double X, double Y) ConnectionOf(WiringNode node, DiagramPoint? point)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.Kind == WiringNodeKind.Point && point is { Symbols.Count: 1 } && CircleCentre(point.Symbols[0].Symbol) is { } offset)
        {
            return (node.X, node.Y + offset);
        }

        return (node.X, node.Y);
    }

    /// <summary>The distance from the top of a symbol to the centre of its circle; null for symbols without circle.</summary>
    private static double? CircleCentre(DiagramSymbol symbol) => symbol switch
    {
        DiagramSymbol.Light or DiagramSymbol.Pushbutton => 20,
        DiagramSymbol.SwitchOff or DiagramSymbol.SwitchTwoWay or DiagramSymbol.SwitchDoubleTwoWay or DiagramSymbol.SwitchIntermediate
            or DiagramSymbol.SwitchSeries or DiagramSymbol.Dimmer => 24,
        _ => null,
    };

    /// <summary>
    /// Draws the single-line diagram of a circuit: the RCD, the MCB and the cable at the top, below it the wiring the
    /// user planned or, without one, the automatic layout with one junction box per room.
    /// </summary>
    public static DiagramDrawing Of(CircuitDiagram diagram, DateTime date, DiagramSelection? selection = null)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        selection ??= new DiagramSelection();
        var d = new DiagramDrawing();
        CircuitWiring wiring = diagram.Wiring ?? WiringLayout.Default(diagram);
        bool planned = diagram.Wiring is not null;
        Dictionary<string, DiagramPoint> points = diagram.Points.ToDictionary(p => p.Key);

        d.Text(30, 36, $"Übersichtsschaltplan – {diagram.CircuitLabel}", 18, bold: true);
        d.Text(30, 58, $"Projekt {diagram.ProjectName} · {date.ToString("d", s_german)}", 11);
        d.Board(diagram);

        DiagramPoint? PointOf(WiringNode node) => node.PointKey is not null ? points.GetValueOrDefault(node.PointKey) : null;

        // Sections first, so that symbols and boxes, filled white, lie on top of them.
        foreach (WiringSection section in wiring.Sections)
        {
            if (wiring.Find(section.FromId) is { } from && wiring.Find(section.ToId) is { } to)
            {
                d._tone = section.Id == selection.SectionId ? DiagramTone.Selected : DiagramTone.Normal;
                d.Section(section, from, to, PointOf(from), PointOf(to), diagram, planned);
            }
        }

        double right = 1100 - 40;
        double bottom = WiringLayout.FeedY + 40;
        foreach (WiringNode node in wiring.Nodes)
        {
            d._tone = node.Id == selection.NodeId || node.Id == selection.ConnectFromId ? DiagramTone.Selected : DiagramTone.Normal;
            switch (node.Kind)
            {
                case WiringNodeKind.Feed:
                    d.Path($"M {N(node.X - 3)} {N(node.Y)} A 3 3 0 1 0 {N(node.X + 3)} {N(node.Y)} A 3 3 0 1 0 {N(node.X - 3)} {N(node.Y)} Z", DiagramFill.Black);
                    d._nodeHits.Add((node.Id, node.X - 8, node.Y - 8, 16, 16));
                    break;
                case WiringNodeKind.JunctionBox:
                    d.Circle(node.X, node.Y, BoxRadius);
                    if (!string.IsNullOrWhiteSpace(node.Label))
                    {
                        d.Text(node.X - 12, node.Y - 16, node.Label, 12, bold: true);
                    }

                    if (node.HeightCm is { } boxHeight)
                    {
                        d.Text(node.X + 12, node.Y + 20, $"{boxHeight} cm", 9);
                    }

                    d._nodeHits.Add((node.Id, node.X - 12, node.Y - 12, 24, 24));
                    right = Math.Max(right, node.X + 20 + (node.Label.Length * 7));
                    bottom = Math.Max(bottom, node.Y + 30);
                    break;
                case WiringNodeKind.Point when node.PointKey is not null && points.TryGetValue(node.PointKey, out DiagramPoint? point):
                    double width = PointWidth(point);
                    d.Point(point, node.X, node.Y, width);
                    if (node.HeightCm is { } height)
                    {
                        d.Text(node.X, node.Y + 89, $"Höhe {height} cm", 9, TextAnchor.Middle);
                    }

                    if (planned && !wiring.IsConnected(node.Id))
                    {
                        d._tone = DiagramTone.Warning;
                        d.Text(node.X, node.Y + 102, "nicht angeschlossen", 9, TextAnchor.Middle);
                    }

                    d._nodeHits.Add((node.Id, node.X - (width / 2), node.Y - 4, width, 98));
                    right = Math.Max(right, node.X + (width / 2));
                    bottom = Math.Max(bottom, node.Y + 108);
                    break;
            }
        }

        d._tone = DiagramTone.Normal;
        if (!points.Any())
        {
            d.Text(Trunk + 20, 300, "Diesem Stromkreis sind keine Geräte zugeordnet.", 12);
            bottom = Math.Max(bottom, 320);
        }

        d.Width = right + 40;
        double y = bottom + 20;
        d.Line(30, y, d.Width - 30, y, 0.75);
        d.Text(30, y + 20, PlanningAidNote, 10);
        d.Text(30, y + 36, planned
            ? "Abzweigdosen, Leitungen, Aderzahlen und Längen laut Verdrahtung im Projekt."
            : "Geräte laut Zuordnung im Projekt; Abzweigdosen und Verdrahtung sind schematisch, eine Abzweigdose je Raum.", 10);
        d.Height = y + 50;
        return d;
    }

    /// <summary>
    /// The label, node or section at a position: labels first (they are small and can be moved away), then nodes, then
    /// the nearest section within 6 px.
    /// </summary>
    public DiagramHit? HitTest(double x, double y)
    {
        for (int i = _labelHits.Count - 1; i >= 0; i--)
        {
            (string id, double hx, double hy, double w, double h) = _labelHits[i];
            if (x >= hx && x <= hx + w && y >= hy && y <= hy + h)
            {
                return new DiagramHit(id, true, IsLabel: true);
            }
        }

        for (int i = _nodeHits.Count - 1; i >= 0; i--)
        {
            (string id, double hx, double hy, double w, double h) = _nodeHits[i];
            if (x >= hx && x <= hx + w && y >= hy && y <= hy + h)
            {
                return new DiagramHit(id, false);
            }
        }

        (string Id, double Distance) best = (string.Empty, double.MaxValue);
        foreach ((string id, double x1, double y1, double x2, double y2) in _sectionHits)
        {
            double distance = DistanceToSegment(x, y, x1, y1, x2, y2);
            if (distance < best.Distance)
            {
                best = (id, distance);
            }
        }

        return best.Distance <= 6 ? new DiagramHit(best.Id, true) : null;
    }

    /// <summary>The position along a section (0 at its start, 1 at its end) nearest to a point; null for an unknown section.</summary>
    public double? PositionOnSection(string sectionId, double x, double y)
    {
        List<(double X1, double Y1, double X2, double Y2)> segments = [.. _sectionHits.Where(h => h.Id == sectionId).Select(h => (h.X1, h.Y1, h.X2, h.Y2))];
        double total = segments.Sum(g => Length(g.X1, g.Y1, g.X2, g.Y2));
        if (segments.Count == 0 || total <= 0)
        {
            return null;
        }

        (double Distance, double At) best = (double.MaxValue, 0);
        double before = 0;
        foreach ((double x1, double y1, double x2, double y2) in segments)
        {
            double length = Length(x1, y1, x2, y2);
            double t = length == 0 ? 0 : Math.Clamp((((x - x1) * (x2 - x1)) + ((y - y1) * (y2 - y1))) / (length * length), 0, 1);
            double distance = Length(x, y, x1 + (t * (x2 - x1)), y1 + (t * (y2 - y1)));
            if (distance < best.Distance)
            {
                best = (distance, (before + (t * length)) / total);
            }

            before += length;
        }

        return Math.Round(best.At, 3);
    }

    private static double Length(double x1, double y1, double x2, double y2) => Math.Sqrt(((x2 - x1) * (x2 - x1)) + ((y2 - y1) * (y2 - y1)));

    private static double DistanceToSegment(double x, double y, double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1;
        double dy = y2 - y1;
        double length = (dx * dx) + (dy * dy);
        double t = length == 0 ? 0 : Math.Clamp((((x - x1) * dx) + ((y - y1) * dy)) / length, 0, 1);
        double px = x1 + (t * dx) - x;
        double py = y1 + (t * dy) - y;
        return Math.Sqrt((px * px) + (py * py));
    }

    /// <summary>RCD, MCB and the cable of the circuit above the feed.</summary>
    private void Board(CircuitDiagram diagram)
    {
        const double x = Trunk;
        Line(x, 80, x, 105);
        if (diagram.RcdDesignation is null)
        {
            Line(x, 105, x, 150);
            Text(x + 40, 132, "kein FI", 12, bold: true);
        }
        else
        {
            Path($"M {N(x - 25)} 105 L {N(x + 25)} 105 L {N(x + 25)} 145 L {N(x - 25)} 145 Z");
            Text(x, 131, "IΔn", 13, TextAnchor.Middle);
            Line(x, 145, x, 150);
            Text(x + 40, 122, diagram.RcdDesignation, 12, bold: true);
            Text(x + 40, 139, diagram.RcdText ?? "kein FI-Schutzschalter gewählt", 11);
        }

        // MCB: fixed contact with the cross of the breaker, moving contact open.
        Line(x, 150, x, 172);
        Line(x - 5, 167, x + 5, 177);
        Line(x - 5, 177, x + 5, 167);
        Line(x, 210, x - 18, 176);
        Line(x, 210, x, WiringLayout.FeedY);
        Text(x + 40, 187, diagram.McbDesignation, 12, bold: true);
        Text(x + 40, 204, diagram.McbText ?? "kein LS-Schalter gewählt", 11);

        // Cable with its number of conductors.
        Line(x - 9, 239, x + 9, 223);
        if (diagram.Conductors is { } conductors)
        {
            Text(x + 12, 223, conductors.ToString(CultureInfo.InvariantCulture), 12);
        }

        string cable = diagram.CableType ?? "kein Kabel gewählt";
        if (diagram.CableLengthM is { } length)
        {
            cable += $" · {length.ToString("0.#", s_german)} m";
        }

        Text(x + 40, 236, cable, 11);
    }

    /// <summary>
    /// A cable section along its legs; in a planned wiring with the conductor strokes, cable type and length where the
    /// section's <see cref="WiringSection.LabelAt"/> puts them.
    /// </summary>
    private void Section(WiringSection section, WiringNode from, WiringNode to, DiagramPoint? fromPoint, DiagramPoint? toPoint, CircuitDiagram diagram, bool planned)
    {
        List<(double X, double Y)> legs = [.. Route(ConnectionOf(from, fromPoint), from.Kind, ConnectionOf(to, toPoint), to.Kind, section.StraightExit)];
        Trim(legs, 0, from.Kind == WiringNodeKind.JunctionBox);
        Trim(legs, legs.Count - 1, to.Kind == WiringNodeKind.JunctionBox);
        var path = new StringBuilder($"M {N(legs[0].X)} {N(legs[0].Y)}");
        for (int i = 1; i < legs.Count; i++)
        {
            path.Append(CultureInfo.InvariantCulture, $" L {N(legs[i].X)} {N(legs[i].Y)}");
            _sectionHits.Add((section.Id, legs[i - 1].X, legs[i - 1].Y, legs[i].X, legs[i].Y));
        }

        Path(path.ToString());
        if (!planned || legs.Count < 2)
        {
            return;
        }

        // The label sits where the user put it, or in the middle of the longest leg.
        double total = 0;
        int longest = 1;
        for (int i = 1; i < legs.Count; i++)
        {
            total += LegLength(legs, i);
            if (LegLength(legs, i) > LegLength(legs, longest))
            {
                longest = i;
            }
        }

        double at = section.LabelAt ?? ((Enumerable.Range(1, longest - 1).Sum(i => LegLength(legs, i)) + (LegLength(legs, longest) / 2)) / Math.Max(total, 1));
        double remaining = Math.Clamp(at, 0, 1) * total;
        int leg = 1;
        while (leg < legs.Count - 1 && remaining > LegLength(legs, leg))
        {
            remaining -= LegLength(legs, leg);
            leg++;
        }

        (double x1, double y1) = legs[leg - 1];
        (double x2, double y2) = legs[leg];
        double legLength = Math.Max(LegLength(legs, leg), 0.001);
        double ux = (x2 - x1) / legLength;
        double uy = (y2 - y1) / legLength;
        double mx = x1 + (ux * remaining);
        double my = y1 + (uy * remaining);

        // Conductor stroke: oblique to the cable, 45 degrees turned against it.
        double sx = ((ux * 0.7071) + (uy * 0.7071)) * 7;
        double sy = ((uy * 0.7071) - (ux * 0.7071)) * 7;
        Line(mx - sx, my - sy, mx + sx, my + sy);
        int? conductors = section.Conductors ?? CircuitDiagram.ConductorsOf(section.CableType ?? diagram.CableType);
        if (conductors is { } count)
        {
            Text(mx + 7, my - 8, count.ToString(CultureInfo.InvariantCulture), 10);
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(section.CableType))
        {
            parts.Add(section.CableType.Trim());
        }

        if (section.LengthM is { } length)
        {
            parts.Add($"{length.ToString("0.#", s_german)} m");
        }

        double textWidth = 0;
        bool horizontal = Math.Abs(ux) >= Math.Abs(uy);
        if (parts.Count > 0)
        {
            string text = string.Join(" · ", parts);
            textWidth = text.Length * 5.2;
            if (horizontal)
            {
                Text(mx, my + 15, text, 9, TextAnchor.Middle);
            }
            else
            {
                Text(mx + 9, my + 12, text, 9);
            }
        }

        double left = horizontal ? Math.Min(mx - 10, mx - (textWidth / 2)) : mx - 10;
        double width = horizontal ? Math.Max(30, textWidth + 4) : Math.Max(30, textWidth + 20);
        _labelHits.Add((section.Id, left, my - 18, width, 36));
    }

    private static double LegLength(List<(double X, double Y)> legs, int i)
        => Length(legs[i - 1].X, legs[i - 1].Y, legs[i].X, legs[i].Y);

    /// <summary>Lets a line end at the edge of a junction box instead of its centre.</summary>
    private static void Trim(List<(double X, double Y)> legs, int index, bool box)
    {
        if (!box)
        {
            return;
        }

        int other = index == 0 ? 1 : index - 1;
        while (other >= 0 && other < legs.Count && legs[other] == legs[index])
        {
            other += index == 0 ? 1 : -1;
        }

        if (other < 0 || other >= legs.Count)
        {
            return;
        }

        double dx = legs[other].X - legs[index].X;
        double dy = legs[other].Y - legs[index].Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length > BoxRadius)
        {
            legs[index] = (legs[index].X + (dx / length * BoxRadius), legs[index].Y + (dy / length * BoxRadius));
        }
    }

    /// <summary>A point with its symbols hanging from (<paramref name="x"/>, <paramref name="y"/>) and its texts below.</summary>
    private void Point(DiagramPoint point, double x, double y, double width)
    {
        double first = x - ((point.Symbols.Count - 1) * SymbolSlot / 2);
        if (point.Symbols.Count > 1)
        {
            Line(first, y, first + ((point.Symbols.Count - 1) * SymbolSlot), y);
        }

        for (int i = 0; i < point.Symbols.Count; i++)
        {
            Symbol(point.Symbols[i], first + (i * SymbolSlot), y);
        }

        int chars = (int)((width - 12) / 6.2);
        Text(x, y + 60, Shorten(point.Label, chars), 11, TextAnchor.Middle);
        if (point.Detail is { } detail)
        {
            Text(x, y + 75, Shorten(detail, chars + 2), 10, TextAnchor.Middle);
        }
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
                        writer.WriteAttributeString("fill", path.Fill switch { DiagramFill.Black => "black", DiagramFill.White => "white", _ => "none" });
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
                Path($"M {N(cx - 12)} {N(t + 8)} L {N(cx + 12)} {N(t + 8)} L {N(cx + 12)} {N(t + 32)} L {N(cx - 12)} {N(t + 32)} Z", DiagramFill.White);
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
        => _elements.Add(new DiagramPath($"M {N(x1)} {N(y1)} L {N(x2)} {N(y2)}", Stroke: stroke, Tone: _tone));

    /// <summary>A circle filled white, so that cables ending at its centre stop at its edge.</summary>
    private void Circle(double cx, double cy, double r)
        => Path($"M {N(cx - r)} {N(cy)} A {N(r)} {N(r)} 0 1 0 {N(cx + r)} {N(cy)} A {N(r)} {N(r)} 0 1 0 {N(cx - r)} {N(cy)} Z", DiagramFill.White);

    private void Path(string data, DiagramFill fill = DiagramFill.None) => _elements.Add(new DiagramPath(data, fill, Tone: _tone));

    private void Text(double x, double y, string text, double size, TextAnchor anchor = TextAnchor.Start, bool bold = false)
        => _elements.Add(new DiagramText(x, y, text, size, anchor, bold, _tone));

    /// <summary>A string writer that declares UTF-8, so that the XML declaration matches the file.</summary>
    private sealed class StringWriterUtf8(StringBuilder builder) : StringWriter(builder, CultureInfo.InvariantCulture)
    {
        public override Encoding Encoding => new UTF8Encoding(false);
    }
}
