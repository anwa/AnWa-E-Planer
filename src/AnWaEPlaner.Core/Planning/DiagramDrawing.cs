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
    private const double FirstDevice = Trunk + 160;
    private const double DeviceSpacing = 130;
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
        int widest = diagram.Rooms.Select(r => r.Items.Count).DefaultIfEmpty(0).Max();
        d.Width = Math.Max(1100, FirstDevice + (Math.Max(widest, 1) * DeviceSpacing));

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

    private void Room(DiagramRoom room, double y)
    {
        const double x = Trunk;
        const double box = x + 80;
        Line(x, y, box - 10, y);
        Circle(box, y, 10);
        Text(box - 12, y - 18, string.IsNullOrWhiteSpace(room.Floor) ? room.Name : $"{room.Name} · {room.Floor}", 12, bold: true);
        double last = FirstDevice + ((room.Items.Count - 1) * DeviceSpacing);
        Line(box + 10, y, last, y);
        for (int i = 0; i < room.Items.Count; i++)
        {
            DiagramItem item = room.Items[i];
            double cx = FirstDevice + (i * DeviceSpacing);
            double cy = y + 48;
            double top = Symbol(item.Symbol, cx, cy);
            Line(cx, y, cx, top);
            string count = item.Count == 1 ? string.Empty : $"{item.Count.ToString("0.##", s_german)}× ";
            Text(cx, cy + 36, count + item.Label, 11, TextAnchor.Middle);
            if (item.Detail is { } detail)
            {
                Text(cx, cy + 51, Shorten(detail, 22), 10, TextAnchor.Middle);
            }
        }
    }

    /// <summary>Draws a symbol around its centre and returns the y of its top, where the supply line ends.</summary>
    private double Symbol(DiagramSymbol symbol, double cx, double cy)
    {
        switch (symbol)
        {
            case DiagramSymbol.Light:
                Circle(cx, cy, 14);
                Line(cx - 9.9, cy - 9.9, cx + 9.9, cy + 9.9);
                Line(cx - 9.9, cy + 9.9, cx + 9.9, cy - 9.9);
                return cy - 14;
            case DiagramSymbol.Switch:
                Circle(cx, cy, 9);
                Path($"M {N(cx + 6.4)} {N(cy - 6.4)} L {N(cx + 17)} {N(cy - 17)} L {N(cx + 23)} {N(cy - 11)}");
                return cy - 9;
            case DiagramSymbol.Socket:
                // Socket outlet with protective contact: a cup with the earthing bar above it.
                Path($"M {N(cx - 14)} {N(cy)} A 14 14 0 0 0 {N(cx + 14)} {N(cy)} Z");
                Line(cx - 10, cy - 6, cx + 10, cy - 6);
                Line(cx, cy - 14, cx, cy);
                return cy - 14;
            default:
                string text = symbol switch
                {
                    DiagramSymbol.Data => "LAN",
                    DiagramSymbol.Tv => "TV",
                    DiagramSymbol.Telephone => "Tel",
                    _ => "?",
                };
                Path($"M {N(cx - 17)} {N(cy - 11)} L {N(cx + 17)} {N(cy - 11)} L {N(cx + 17)} {N(cy + 11)} L {N(cx - 17)} {N(cy + 11)} Z");
                Text(cx, cy + 4, text, 10, TextAnchor.Middle);
                return cy - 11;
        }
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
