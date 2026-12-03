namespace AnWaEPlaner.Core.Projects;

/// <summary>Kind of a node in the wiring of a circuit.</summary>
public enum WiringNodeKind
{
    /// <summary>Where the cable of the circuit leaves the board; there is exactly one.</summary>
    Feed,

    /// <summary>Junction box (Abzweigdose).</summary>
    JunctionBox,

    /// <summary>An installation point: a switch combination or a piece of further equipment.</summary>
    Point,
}

/// <summary>Where a cable leaves a junction box.</summary>
public enum BoxExit
{
    /// <summary>Straight when aligned, otherwise diagonally towards the other end.</summary>
    Auto,

    /// <summary>Horizontally towards the other end.</summary>
    Horizontal,

    Up,
    Down,
    Left,
    Right,
}

/// <summary>A node of the wiring with its position in the diagram (WPF pixels).</summary>
public sealed class WiringNode
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public WiringNodeKind Kind { get; set; }

    /// <summary>The installation point of a <see cref="WiringNodeKind.Point"/> node (<see cref="PointKey"/>).</summary>
    public string? PointKey { get; set; }

    /// <summary>Name of a junction box, for example the room it is in.</summary>
    public string Label { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    /// <summary>Mounting height in centimetres above the finished floor, entered by the user; null when not stated.</summary>
    public int? HeightCm { get; set; }
}

/// <summary>A cable section between two nodes.</summary>
public sealed class WiringSection
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string FromId { get; set; } = string.Empty;

    public string ToId { get; set; } = string.Empty;

    /// <summary>Cable type of the section; null uses the cable type of the circuit.</summary>
    public string? CableType { get; set; }

    /// <summary>Number of conductors; null takes it from the cable type.</summary>
    public int? Conductors { get; set; }

    /// <summary>Length in metres, entered by the user.</summary>
    public decimal? LengthM { get; set; }

    /// <summary>Where the conductor strokes and the cable text sit along the cable, 0 at the start, 1 at the end; null in the middle of the longest leg.</summary>
    public double? LabelAt { get; set; }

    /// <summary>True lets the cable leave a junction box straight (horizontally first) instead of diagonally; kept from v0.10.1, <see cref="Exit"/> replaces it.</summary>
    public bool StraightExit { get; set; }

    /// <summary>Where the cable leaves a junction box at one of its ends.</summary>
    public BoxExit Exit { get; set; }

    /// <summary>The exit that applies: <see cref="Exit"/>, or horizontal for a section saved with <see cref="StraightExit"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public BoxExit EffectiveExit => Exit == BoxExit.Auto && StraightExit ? BoxExit.Horizontal : Exit;
}

/// <summary>
/// The wiring of a circuit as the user planned it: junction boxes and cable sections between the board, the boxes and
/// the installation points, with the positions of the nodes in the diagram.
/// </summary>
public sealed class CircuitWiring
{
    public List<WiringNode> Nodes { get; set; } = [];

    public List<WiringSection> Sections { get; set; } = [];

    public int JunctionBoxCount => Nodes.Count(n => n.Kind == WiringNodeKind.JunctionBox);

    /// <summary>True when at least one section has a length; the cable lengths of the circuit then come from the sections.</summary>
    public bool HasLengths => Sections.Any(s => s.LengthM is > 0);

    public WiringNode? Find(string? id) => Nodes.FirstOrDefault(n => n.Id == id);

    /// <summary>True when the node has at least one section.</summary>
    public bool IsConnected(string nodeId) => Sections.Any(s => s.FromId == nodeId || s.ToId == nodeId);

    /// <summary>Adds a section between two different nodes that are not connected yet; returns it, or null.</summary>
    public WiringSection? Connect(string fromId, string toId)
    {
        if (fromId == toId || Find(fromId) is null || Find(toId) is null
            || Sections.Any(s => (s.FromId == fromId && s.ToId == toId) || (s.FromId == toId && s.ToId == fromId)))
        {
            return null;
        }

        var section = new WiringSection { FromId = fromId, ToId = toId };
        Sections.Add(section);
        return section;
    }

    /// <summary>Removes a node with its sections. The feed and installation points stay; only their sections go.</summary>
    public void Remove(string nodeId)
    {
        Sections.RemoveAll(s => s.FromId == nodeId || s.ToId == nodeId);
        Nodes.RemoveAll(n => n.Id == nodeId && n.Kind == WiringNodeKind.JunctionBox);
    }

    public CircuitWiring Clone() => new()
    {
        Nodes = [.. Nodes.Select(n => new WiringNode { Id = n.Id, Kind = n.Kind, PointKey = n.PointKey, Label = n.Label, X = n.X, Y = n.Y, HeightCm = n.HeightCm })],
        Sections = [.. Sections.Select(s => new WiringSection
        {
            Id = s.Id, FromId = s.FromId, ToId = s.ToId, CableType = s.CableType, Conductors = s.Conductors, LengthM = s.LengthM, LabelAt = s.LabelAt, StraightExit = s.StraightExit, Exit = s.Exit,
        })],
    };

    /// <summary>Completes a wiring after loading: missing lists are created.</summary>
    public void Normalize()
    {
        Nodes ??= [];
        Sections ??= [];
        Sections.RemoveAll(s => Find(s.FromId) is null || Find(s.ToId) is null);
    }
}

/// <summary>Keys of the installation points that wiring nodes refer to.</summary>
public static class PointKey
{
    public static string Of(Combination combination) => $"c:{combination.Id}";

    /// <summary>The key of one piece of an equipment item; an item of three light outlets has three points.</summary>
    public static string Of(EquipmentItem item, int piece) => $"e:{item.Id}:{piece}";
}
