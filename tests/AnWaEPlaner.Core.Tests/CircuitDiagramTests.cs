using System.Xml.Linq;

using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Tests;

public sealed class CircuitDiagramTests
{
    private static Project Project()
    {
        var circuit = new Circuit { Id = "c1", Designation = "-2F11", Name = "Küche", RcdId = "fi", BreakerArticleNumber = "04.MBN116", CableType = "NYM-J 3×1,5", CableLengthM = 18.5m };
        return new Project
        {
            Name = "Testhaus",
            Floors = ["Erdgeschoss", "Obergeschoss"],
            Board = new Board
            {
                Rcds = [new RcdSlot { Id = "fi", Name = "-2F10", ArticleNumber = "04.CDA440D" }],
                Circuits = [circuit, new Circuit { Id = "c2", Designation = "-2F12", Name = "Leer" }],
            },
            Rooms =
            [
                new Room
                {
                    Name = "Bad", Floor = "Obergeschoss",
                    Equipment = [new EquipmentItem { Kind = EquipmentKind.LightOutlet, Description = "Spiegel", CircuitId = "c1" }],
                },
                new Room
                {
                    Name = "Küche", Floor = "Erdgeschoss",
                    Combinations =
                    [
                        new Combination
                        {
                            Fields =
                            [
                                new Field { InsertArticleNumber = TestCatalog.Socket, CircuitId = "c1" },
                                new Field { InsertArticleNumber = TestCatalog.Socket, CircuitId = "c1" },
                                new Field { InsertArticleNumber = TestCatalog.TwoWay, CircuitId = "c1" },
                                new Field { InsertArticleNumber = TestCatalog.Socket, CircuitId = "c2" },
                            ],
                        },
                    ],
                    Equipment =
                    [
                        new EquipmentItem { Kind = EquipmentKind.LightOutlet, Quantity = 2, CircuitId = "c1" },
                        new EquipmentItem { Kind = EquipmentKind.FlushBox, Quantity = 3, CircuitId = "c1" },
                    ],
                },
                new Room { Name = "Flur", Floor = "Erdgeschoss" },
            ],
        };
    }

    [Fact]
    public void Diagram_names_rcd_breaker_cable_and_the_devices_per_room_in_floor_order()
    {
        using var catalog = new TestCatalog();
        Project project = Project();

        CircuitDiagram diagram = CircuitDiagram.Build(project, catalog.Store, project.Board.Circuits[0]);

        Assert.Equal("-2F11 Küche", diagram.CircuitLabel);
        Assert.Equal("-2F10", diagram.RcdDesignation);
        Assert.Equal("Hager CDA440D · 40 A · 4-polig · 30 mA Typ A", diagram.RcdText);
        Assert.Equal("B16 · 1-polig · Hager MBN116", diagram.McbText);
        Assert.Equal(3, diagram.Conductors);
        Assert.Equal(["Küche", "Bad"], diagram.Rooms.Select(r => r.Name));
        Assert.Equal(
            [(DiagramSymbol.Socket, "Steckdose", 2m), (DiagramSymbol.Switch, "Schalter", 1m), (DiagramSymbol.Light, "Leuchtenauslass", 2m)],
            diagram.Rooms[0].Items.Select(i => (i.Symbol, i.Label, i.Count)));
        Assert.Equal("20 EUC-914", diagram.Rooms[0].Items[0].Detail);
        Assert.Equal("Spiegel", diagram.Rooms[1].Items[0].Detail);
    }

    [Fact]
    public void Circuit_without_rcd_breaker_cable_or_devices_says_so()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit empty = project.Board.Circuits[1];
        project.Rooms[1].Combinations[0].Fields[3].CircuitId = null;

        CircuitDiagram diagram = CircuitDiagram.Build(project, catalog.Store, empty);
        DiagramDrawing drawing = DiagramDrawing.Of(diagram, new DateTime(2026, 12, 2));

        Assert.Null(diagram.RcdDesignation);
        Assert.Null(diagram.Conductors);
        Assert.Empty(diagram.Rooms);
        string[] texts = [.. drawing.Elements.OfType<DiagramText>().Select(t => t.Text)];
        Assert.Contains("kein FI", texts);
        Assert.Contains("kein LS-Schalter gewählt", texts);
        Assert.Contains("kein Kabel gewählt", texts);
        Assert.Contains("Diesem Stromkreis sind keine Geräte zugeordnet.", texts);
        Assert.Contains(DiagramDrawing.PlanningAidNote, texts);
    }

    [Theory]
    [InlineData("NYM-J 3×1,5", 3)]
    [InlineData("NYM-J 5x2,5", 5)]
    [InlineData("H07V-K 1,5", null)]
    [InlineData(null, null)]
    public void Conductors_come_from_the_cable_type(string? cableType, int? expected)
        => Assert.Equal(expected, CircuitDiagram.ConductorsOf(cableType));

    [Fact]
    public void Svg_holds_every_text_and_path_and_is_valid_xml()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        DiagramDrawing drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, project.Board.Circuits[0]), new DateTime(2026, 12, 2));

        XDocument svg = XDocument.Parse(drawing.ToSvg());

        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Equal(drawing.Elements.OfType<DiagramPath>().Count(), svg.Descendants(ns + "path").Count());
        Assert.Contains(svg.Descendants(ns + "text"), t => t.Value == "Übersichtsschaltplan – -2F11 Küche");
        Assert.Contains(svg.Descendants(ns + "text"), t => t.Value == "NYM-J 3×1,5 · 18,5 m");
        Assert.Contains(svg.Descendants(ns + "text"), t => t.Value == "2× Steckdose");
        Assert.All(svg.Descendants(ns + "path"), p => Assert.DoesNotContain(",", p.Attribute("d")!.Value, StringComparison.Ordinal));
    }
}
