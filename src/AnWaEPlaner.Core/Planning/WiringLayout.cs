using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Planning;

/// <summary>
/// Positions of the wiring nodes: the automatic layout (one junction box per room, its points side by side) and the
/// completion of a planned wiring with the points of the circuit it does not hold yet.
/// </summary>
public static class WiringLayout
{
    /// <summary>X of the line from the board down to the feed.</summary>
    public const double Trunk = 90;

    /// <summary>Y of the feed, where the cable of the circuit leaves the board.</summary>
    public const double FeedY = 250;

    /// <summary>Grid the editor places nodes on.</summary>
    public const double Grid = 10;

    private const double BoxX = Trunk + 60;
    private const double FirstPointX = Trunk + 110;
    private const double FirstRoomY = 300;
    private const double RoomSpacing = 150;
    private const double PointDrop = 22;
    private const double PointGap = 14;

    public static double Snap(double value) => Math.Round(value / Grid) * Grid;

    /// <summary>
    /// The automatic wiring: the feed, a chain of junction boxes, one per room in the order of the rooms, and every point
    /// of the room connected to the box of its room.
    /// </summary>
    public static CircuitWiring Default(CircuitDiagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        var wiring = new CircuitWiring();
        var feed = new WiringNode { Kind = WiringNodeKind.Feed, X = Trunk, Y = FeedY };
        wiring.Nodes.Add(feed);
        WiringNode previous = feed;
        double y = FirstRoomY;
        foreach (DiagramRoom room in diagram.Rooms)
        {
            var box = new WiringNode
            {
                Kind = WiringNodeKind.JunctionBox,
                Label = string.IsNullOrWhiteSpace(room.Floor) ? room.Name : $"{room.Name} · {room.Floor}",
                X = BoxX,
                Y = y,
            };
            wiring.Nodes.Add(box);
            wiring.Connect(previous.Id, box.Id);
            previous = box;

            double left = FirstPointX;
            foreach (DiagramPoint point in room.Points)
            {
                double width = DiagramDrawing.PointWidth(point);
                var node = new WiringNode { Kind = WiringNodeKind.Point, PointKey = point.Key, X = left + (width / 2), Y = y + PointDrop };
                wiring.Nodes.Add(node);
                wiring.Connect(box.Id, node.Id);
                left += width + PointGap;
            }

            y += RoomSpacing;
        }

        return wiring;
    }

    /// <summary>
    /// A copy of a planned wiring that fits the circuit: points that left the circuit are removed with their sections,
    /// points that joined it are added, unconnected, in a row below the wiring, and a missing feed is added.
    /// </summary>
    public static CircuitWiring Sync(CircuitWiring wiring, CircuitDiagram diagram)
    {
        ArgumentNullException.ThrowIfNull(wiring);
        ArgumentNullException.ThrowIfNull(diagram);
        CircuitWiring result = wiring.Clone();
        HashSet<string> keys = [.. diagram.Points.Select(p => p.Key)];
        foreach (WiringNode gone in result.Nodes.Where(n => n.Kind == WiringNodeKind.Point && (n.PointKey is null || !keys.Contains(n.PointKey))).ToList())
        {
            result.Sections.RemoveAll(s => s.FromId == gone.Id || s.ToId == gone.Id);
            result.Nodes.Remove(gone);
        }

        // One feed only; a second one (from a damaged file) is dropped with its sections.
        foreach (WiringNode extra in result.Nodes.Where(n => n.Kind == WiringNodeKind.Feed).Skip(1).ToList())
        {
            result.Sections.RemoveAll(s => s.FromId == extra.Id || s.ToId == extra.Id);
            result.Nodes.Remove(extra);
        }

        if (!result.Nodes.Any(n => n.Kind == WiringNodeKind.Feed))
        {
            result.Nodes.Insert(0, new WiringNode { Kind = WiringNodeKind.Feed, X = Trunk, Y = FeedY });
        }

        HashSet<string> placed = [.. result.Nodes.Where(n => n.PointKey is not null).Select(n => n.PointKey!)];
        List<DiagramPoint> missing = [.. diagram.Points.Where(p => !placed.Contains(p.Key))];
        if (missing.Count > 0)
        {
            double y = Snap(result.Nodes.Max(n => n.Y) + 130);
            double left = FirstPointX;
            foreach (DiagramPoint point in missing)
            {
                double width = DiagramDrawing.PointWidth(point);
                result.Nodes.Add(new WiringNode { Kind = WiringNodeKind.Point, PointKey = point.Key, X = left + (width / 2), Y = y });
                left += width + PointGap;
            }
        }

        return result;
    }
}
